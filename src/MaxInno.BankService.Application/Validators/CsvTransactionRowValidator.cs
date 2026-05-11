
using System.Globalization;

using FluentValidation;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Application.Validators;

public class CsvTransactionRowValidator : AbstractValidator<CsvTransactionRow>
{
    public CsvTransactionRowValidator(IDateTimeProvider dateTime)
    {
        RuleFor(row => row.CustomerId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(value => Guid.TryParse(value, out _))
            .WithMessage("CustomerId must be a valid GUID.");

        RuleFor(row => row.TransactionDate)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(value => DateTimeOffset.TryParse(value, null, DateTimeStyles.RoundtripKind, out _))
            .WithMessage("TransactionDate must be a valid ISO 8601 date.")
            .Must(value => DateTimeOffset.TryParse(value, null, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)
                           && parsed <= dateTime.UtcNow.AddYears(1))
            .WithMessage("TransactionDate cannot be more than 1 year in the future.");

        RuleFor(row => row.Amount)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(value => decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsed) && parsed > 0)
            .WithMessage("Amount must be a positive number.");

        RuleFor(row => row.Currency)
            .NotEmpty()
            .Matches(@"^[A-Z]{3}$")
            .WithMessage("Currency must be a 3-letter uppercase ISO 4217 code (e.g. USD).");

        RuleFor(row => row.SourceChannel).NotEmpty();

        When(row => row.ExternalId is not null, () =>
            RuleFor(row => row.ExternalId).MaximumLength(100));
    }
}
