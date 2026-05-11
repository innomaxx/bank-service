
using FluentAssertions;
using Moq;
using Xunit;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Validators;

namespace MaxInno.BankService.Tests.Validators;

public class CsvTransactionRowValidatorTests
{
    private readonly CsvTransactionRowValidator _sut;
    private static readonly DateTimeOffset Now = new(2026, 5, 11, 0, 0, 0, TimeSpan.Zero);
    private const string ValidCustomerId = "11111111-1111-1111-1111-111111111111";

    public CsvTransactionRowValidatorTests()
    {
        var dateTime = new Mock<IDateTimeProvider>();
        dateTime.Setup(dateTimeProvider => dateTimeProvider.UtcNow).Returns(Now);
        _sut = new CsvTransactionRowValidator(dateTime.Object);
    }

    [Fact]
    public async Task Valid_row_passes()
    {
        var result = await _sut.ValidateAsync(ValidRow());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Empty_CustomerId_fails()
    {
        var row = ValidRow();
        row.CustomerId = "";
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.CustomerId));
    }

    [Fact]
    public async Task Non_Guid_CustomerId_fails()
    {
        var row = ValidRow();
        row.CustomerId = "not-a-guid";
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.CustomerId));
    }

    [Theory]
    [InlineData("not-a-date")]
    [InlineData("")]
    public async Task Invalid_TransactionDate_format_fails(string date)
    {
        var row = ValidRow();
        row.TransactionDate = date;
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.TransactionDate));
    }

    [Fact]
    public async Task TransactionDate_beyond_one_year_future_fails()
    {
        var row = ValidRow();
        row.TransactionDate = Now.AddYears(1).AddDays(1).ToString("O");
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.TransactionDate));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-100")]
    [InlineData("abc")]
    [InlineData("")]
    public async Task Invalid_Amount_fails(string amount)
    {
        var row = ValidRow();
        row.Amount = amount;
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.Amount));
    }

    [Theory]
    [InlineData("US")]
    [InlineData("usd")]
    [InlineData("")]
    public async Task Invalid_Currency_fails(string currency)
    {
        var row = ValidRow();
        row.Currency = currency;
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.Currency));
    }

    [Fact]
    public async Task Empty_SourceChannel_fails()
    {
        var row = ValidRow();
        row.SourceChannel = "";
        var result = await _sut.ValidateAsync(row);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CsvTransactionRow.SourceChannel));
    }

    private static CsvTransactionRow ValidRow() => new()
    {
        CustomerId = ValidCustomerId,
        TransactionDate = "2026-05-10T12:00:00+00:00",
        Amount = "100.50",
        Currency = "USD",
        SourceChannel = "web",
        RowNumber = 2
    };
}
