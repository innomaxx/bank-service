
namespace MaxInno.BankService.Application.DTOs;

public class CsvTransactionRow
{
    public string? CustomerId { get; set; }

    public string? TransactionDate { get; set; }

    public string? Amount { get; set; }

    public string? Currency { get; set; }

    public string? SourceChannel { get; set; }

    public string? ExternalId { get; set; }

    public int RowNumber { get; set; }

    public string? ParseError { get; set; }
}
