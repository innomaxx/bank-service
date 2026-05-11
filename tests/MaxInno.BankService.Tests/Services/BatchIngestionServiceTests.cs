
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using Moq;
using Xunit;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Services;

namespace MaxInno.BankService.Tests.Services;

public class BatchIngestionServiceTests
{
    private readonly Mock<ICsvTransactionParser> _parserMock = new();
    private readonly Mock<IValidator<CsvTransactionRow>> _validatorMock = new();
    private readonly Mock<ITransactionRepository> _repoMock = new();
    private readonly Mock<IDateTimeProvider> _dateTimeMock = new();
    private static readonly DateTimeOffset Now = new(2026, 5, 11, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid CustomerId = new("11111111-1111-1111-1111-111111111111");
    private static readonly string CustomerIdStr = CustomerId.ToString();
    private readonly BatchIngestionService _sut;

    public BatchIngestionServiceTests()
    {
        _dateTimeMock.Setup(dateTime => dateTime.UtcNow).Returns(Now);
        _sut = new BatchIngestionService(
            _parserMock.Object, _validatorMock.Object, _repoMock.Object, _dateTimeMock.Object);
    }

    [Fact]
    public async Task Empty_csv_returns_zero_counts()
    {
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([]);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.TotalRows.Should().Be(0);
        result.Accepted.Should().Be(0);
        result.Rejected.Should().Be(0);
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task Valid_row_is_accepted()
    {
        CsvTransactionRow row = ValidRow(2, "ext-1");
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row]);
        SetupValidation(valid: true);
        _repoMock.Setup(repository => repository.ExistsAsync(CustomerId, row.ExternalId!, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.TotalRows.Should().Be(1);
        result.Accepted.Should().Be(1);
        result.Rejected.Should().Be(0);
    }

    [Fact]
    public async Task Invalid_row_is_rejected_with_error_detail()
    {
        CsvTransactionRow row = ValidRow(2);
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row]);
        var failures = new List<ValidationFailure>
        {
            new(nameof(CsvTransactionRow.Amount), "Amount must be a positive number.")
        };
        _validatorMock
            .Setup(validator => validator.ValidateAsync(It.IsAny<CsvTransactionRow>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ValidationResult(failures));

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.Rejected.Should().Be(1);
        result.Accepted.Should().Be(0);
        result.Errors.Should().ContainSingle(error =>
            error.Row == 2 &&
            error.Field == nameof(CsvTransactionRow.Amount) &&
            error.Message == "Amount must be a positive number.");
    }

    [Fact]
    public async Task Parse_error_row_is_rejected()
    {
        var row = new CsvTransactionRow { RowNumber = 2, ParseError = "Malformed CSV row" };
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row]);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.TotalRows.Should().Be(1);
        result.Rejected.Should().Be(1);
        result.Errors.Should().ContainSingle(error => error.Row == 2 && error.Message == "Malformed CSV row");
    }

    [Fact]
    public async Task Db_duplicate_by_ExternalId_is_rejected()
    {
        CsvTransactionRow row = ValidRow(2, "ext-exists");
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row]);
        SetupValidation(valid: true);
        _repoMock.Setup(repository => repository.ExistsAsync(CustomerId, row.ExternalId!, It.IsAny<CancellationToken>()))
                 .ReturnsAsync(true);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.Rejected.Should().Be(1);
        result.Errors.Should().ContainSingle(error => error.Row == 2 && error.Message.Contains("Duplicate"));
    }

    [Fact]
    public async Task In_batch_duplicate_by_ExternalId_is_rejected()
    {
        CsvTransactionRow row1 = ValidRow(2, "same-ext");
        CsvTransactionRow row2 = ValidRow(3, "same-ext");
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row1, row2]);
        SetupValidation(valid: true);
        _repoMock.Setup(repository => repository.ExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.Accepted.Should().Be(1);
        result.Rejected.Should().Be(1);
    }

    [Fact]
    public async Task In_batch_duplicate_by_content_is_rejected()
    {
        CsvTransactionRow row1 = ValidRow(2, externalId: null);
        CsvTransactionRow row2 = ValidRow(3, externalId: null);
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns([row1, row2]);
        SetupValidation(valid: true);
        _repoMock.Setup(repository => repository.ExistsAsync(
                It.IsAny<Guid>(), It.IsAny<DateTimeOffset>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);

        BatchIngestionResult result = await _sut.IngestAsync(Stream.Null);

        result.Accepted.Should().Be(1);
        result.Rejected.Should().Be(1);
    }

    [Fact]
    public async Task Flushes_batch_every_1000_rows()
    {
        List<CsvTransactionRow> rows = Enumerable.Range(1, 1001).Select(i => ValidRow(i + 1, $"ext-{i}")).ToList();
        _parserMock.Setup(parser => parser.Parse(It.IsAny<Stream>())).Returns(rows);
        SetupValidation(valid: true);
        _repoMock.Setup(repository => repository.ExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync(false);

        await _sut.IngestAsync(Stream.Null);

        _repoMock.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private void SetupValidation(bool valid)
    {
        ValidationResult vr = valid ? new ValidationResult() : new ValidationResult(new[] { new ValidationFailure("x", "err") });
        _validatorMock
            .Setup(validator => validator.ValidateAsync(It.IsAny<CsvTransactionRow>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(vr);
    }

    private static CsvTransactionRow ValidRow(int rowNumber, string? externalId = "ext-default") => new()
    {
        CustomerId = CustomerIdStr,
        TransactionDate = "2026-05-10T12:00:00+00:00",
        Amount = "100.50",
        Currency = "USD",
        SourceChannel = "web",
        ExternalId = externalId,
        RowNumber = rowNumber
    };
}
