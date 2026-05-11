
namespace MaxInno.BankService.Application.DTOs;

public class TransactionQueryParams
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    public string? Currency { get; set; }

    public string? SourceChannel { get; set; }
}
