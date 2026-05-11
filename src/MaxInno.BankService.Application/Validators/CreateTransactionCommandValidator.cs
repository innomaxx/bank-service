
using FluentValidation;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Application.Validators;

public class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator(IDateTimeProvider dateTime)
    {
        RuleFor(command => command.CustomerId)
            .NotEmpty();

        RuleFor(command => command.TransactionDate)
            .LessThanOrEqualTo(_ => dateTime.UtcNow.AddYears(1))
            .WithMessage("TransactionDate cannot be more than 1 year in the future.");

        RuleFor(command => command.Amount).GreaterThan(0);

        RuleFor(command => command.Currency)
            .NotEmpty()
            .Matches(@"^[A-Z]{3}$")
            .WithMessage("Currency must be a 3-letter uppercase ISO 4217 code (e.g. USD).");

        RuleFor(command => command.SourceChannel)
            .NotEmpty();

        When(command => command.ExternalId is not null, () =>
        {
            RuleFor(command => command.ExternalId)
                .MaximumLength(100);
        });
    }
}
