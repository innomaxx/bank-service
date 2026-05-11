
namespace MaxInno.BankService.Application.DTOs;

public class StatsSummaryDto
{
    public long TotalTransactions { get; init; }

    public long UniqueCustomers { get; init; }

    public IReadOnlyList<CurrencyVolume> VolumesByCurrency { get; init; } = [];

    public IReadOnlyList<ChannelCount> CountsByChannel { get; init; } = [];

    public IReadOnlyList<DailyTrend> DailyTrend { get; init; } = [];
}

public class CurrencyVolume
{
    public string Currency { get; init; } = null!;

    public decimal TotalAmount { get; init; }

    public long Count { get; init; }
}

public class ChannelCount
{
    public string SourceChannel { get; init; } = null!;

    public long Count { get; init; }
}

public class DailyTrend
{
    public DateOnly Date { get; init; }

    public long Count { get; init; }

    public decimal TotalAmount { get; init; }
}
