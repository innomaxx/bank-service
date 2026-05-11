
using FluentAssertions;
using Moq;
using Xunit;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;
using MaxInno.BankService.Application.Validators;

namespace MaxInno.BankService.Tests.Validators;

public class CreateTransactionCommandValidatorTests
{
    private readonly CreateTransactionCommandValidator _sut;
    private static readonly DateTimeOffset Now = new(2026, 5, 11, 0, 0, 0, TimeSpan.Zero);

    public CreateTransactionCommandValidatorTests()
    {
        var dateTime = new Mock<IDateTimeProvider>();
        dateTime.Setup(dateTimeProvider => dateTimeProvider.UtcNow).Returns(Now);
        _sut = new CreateTransactionCommandValidator(dateTime.Object);
    }

    [Fact]
    public async Task Valid_command_passes()
    {
        var result = await _sut.ValidateAsync(ValidCommand());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Empty_CustomerId_fails()
    {
        var command = ValidCommand();
        command.CustomerId = Guid.Empty;
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.CustomerId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Non_positive_Amount_fails(decimal amount)
    {
        var command = ValidCommand();
        command.Amount = amount;
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.Amount));
    }

    [Theory]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("usd")]
    [InlineData("")]
    public async Task Invalid_Currency_fails(string currency)
    {
        var command = ValidCommand();
        command.Currency = currency;
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.Currency));
    }

    [Fact]
    public async Task Future_date_beyond_one_year_fails()
    {
        var command = ValidCommand();
        command.TransactionDate = Now.AddYears(1).AddDays(1);
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.TransactionDate));
    }

    [Fact]
    public async Task Future_date_within_one_year_passes()
    {
        var command = ValidCommand();
        command.TransactionDate = Now.AddDays(364);
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Empty_SourceChannel_fails()
    {
        var command = ValidCommand();
        command.SourceChannel = "";
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.SourceChannel));
    }

    [Fact]
    public async Task ExternalId_exceeding_100_chars_fails()
    {
        var command = ValidCommand();
        command.ExternalId = new string('x', 101);
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.PropertyName == nameof(CreateTransactionCommand.ExternalId));
    }

    [Fact]
    public async Task Null_ExternalId_passes()
    {
        var command = ValidCommand();
        command.ExternalId = null;
        var result = await _sut.ValidateAsync(command);
        result.IsValid.Should().BeTrue();
    }

    private static CreateTransactionCommand ValidCommand() => new()
    {
        CustomerId = new Guid("11111111-1111-1111-1111-111111111111"),
        TransactionDate = Now.AddDays(-1),
        Amount = 100.50m,
        Currency = "USD",
        SourceChannel = "web"
    };
}
