
using FluentAssertions;
using Moq;
using Xunit;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;
using MaxInno.BankService.Application.Exceptions;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Mapping;
using MaxInno.BankService.Application.Services;

namespace MaxInno.BankService.Tests.Services;

public class TransactionServiceTests
{
    private readonly Mock<ITransactionRepository> _repoMock = new();
    private readonly Mock<IDateTimeProvider> _dateTimeMock = new();
    private static readonly DateTimeOffset Now = new(2026, 5, 11, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid CustomerId = new("11111111-1111-1111-1111-111111111111");
    private readonly TransactionService _sut;

    public TransactionServiceTests()
    {
        _dateTimeMock.Setup(dateTime => dateTime.UtcNow).Returns(Now);
        _sut = new TransactionService(_repoMock.Object, _dateTimeMock.Object, new TransactionMapper());
    }

    [Fact]
    public async Task CreateAsync_valid_command_returns_dto()
    {
        var command = ValidCommand();
        _repoMock.Setup(repository => repository.ExistsAsync(command.CustomerId, command.TransactionDate, command.Amount, command.Currency, default))
                 .ReturnsAsync(false);

        TransactionDto result = await _sut.CreateAsync(command);

        result.CustomerId.Should().Be(command.CustomerId);
        result.Amount.Should().Be(command.Amount);
        result.Currency.Should().Be(command.Currency);
        result.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateAsync_sets_CreatedAt_from_provider()
    {
        var command = ValidCommand();
        _repoMock.Setup(repository => repository.ExistsAsync(command.CustomerId, command.TransactionDate, command.Amount, command.Currency, default))
                 .ReturnsAsync(false);

        TransactionDto result = await _sut.CreateAsync(command);

        result.CreatedAt.Should().Be(Now);
    }

    [Fact]
    public async Task CreateAsync_duplicate_by_ExternalId_throws()
    {
        var command = ValidCommand();
        command.ExternalId = "ext-001";
        _repoMock.Setup(repository => repository.ExistsAsync(command.CustomerId, command.ExternalId, default))
                 .ReturnsAsync(true);

        var act = () => _sut.CreateAsync(command);

        await act.Should().ThrowAsync<DuplicateTransactionException>();
        _repoMock.Verify(repository => repository.AddAsync(It.IsAny<Transaction>(), default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_duplicate_by_content_throws()
    {
        var command = ValidCommand();
        _repoMock.Setup(repository => repository.ExistsAsync(command.CustomerId, command.TransactionDate, command.Amount, command.Currency, default))
                 .ReturnsAsync(true);

        var act = () => _sut.CreateAsync(command);

        await act.Should().ThrowAsync<DuplicateTransactionException>();
    }

    [Fact]
    public async Task CreateAsync_persists_transaction()
    {
        var command = ValidCommand();
        _repoMock.Setup(repository => repository.ExistsAsync(command.CustomerId, command.TransactionDate, command.Amount, command.Currency, default))
                 .ReturnsAsync(false);

        await _sut.CreateAsync(command);

        _repoMock.Verify(repository => repository.AddAsync(It.Is<Transaction>(transaction =>
            transaction.CustomerId == command.CustomerId &&
            transaction.Amount == command.Amount &&
            transaction.Currency == command.Currency), default), Times.Once);
        _repoMock.Verify(repository => repository.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task GetByCustomerAsync_returns_paged_result()
    {
        var query = new TransactionQueryParams { Page = 1, PageSize = 10 };
        var transactions = new List<Transaction>
        {
            new() { Id = Guid.NewGuid(), CustomerId = CustomerId, Amount = 100m, Currency = "USD",
                    SourceChannel = "web", TransactionDate = Now, CreatedAt = Now }
        };
        _repoMock.Setup(repository => repository.QueryAsync(CustomerId, query, default))
                 .ReturnsAsync(((IReadOnlyList<Transaction>)transactions, 1));

        PagedResult<TransactionDto> result = await _sut.GetByCustomerAsync(CustomerId, query);

        result.Data.Should().HaveCount(1);
        result.TotalCount.Should().Be(1);
        result.Page.Should().Be(1);
    }

    [Fact]
    public async Task GetByCustomerAsync_clamps_PageSize_to_100()
    {
        var query = new TransactionQueryParams { Page = 1, PageSize = 500 };
        _repoMock.Setup(repository => repository.QueryAsync(It.IsAny<Guid>(), It.IsAny<TransactionQueryParams>(), default))
                 .ReturnsAsync(((IReadOnlyList<Transaction>)[], 0));

        await _sut.GetByCustomerAsync(CustomerId, query);

        _repoMock.Verify(repository => repository.QueryAsync(
            It.IsAny<Guid>(),
            It.Is<TransactionQueryParams>(queryParams => queryParams.PageSize == 100),
            default), Times.Once);
    }

    private static CreateTransactionCommand ValidCommand() => new()
    {
        CustomerId = CustomerId,
        TransactionDate = Now.AddDays(-1),
        Amount = 250m,
        Currency = "USD",
        SourceChannel = "web"
    };
}
