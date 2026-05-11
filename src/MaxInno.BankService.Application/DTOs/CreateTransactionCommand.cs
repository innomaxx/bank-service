
namespace MaxInno.BankService.Application.DTOs;

public class CreateTransactionCommand
{
    public Guid CustomerId { get; set; }

    public DateTimeOffset TransactionDate { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = null!;

    public string SourceChannel { get; set; } = null!;

    public string? ExternalId { get; set; }
}
