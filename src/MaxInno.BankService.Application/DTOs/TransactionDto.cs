
namespace MaxInno.BankService.Application.DTOs;

public class TransactionDto
{
    public Guid Id { get; init; }

    public Guid CustomerId { get; init; }

    public DateTimeOffset TransactionDate { get; init; }

    public decimal Amount { get; init; }

    public string Currency { get; init; } = null!;

    public string SourceChannel { get; init; } = null!;

    public string? ExternalId { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
