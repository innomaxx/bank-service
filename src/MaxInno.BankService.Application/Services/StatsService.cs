
using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Application.Services;

public class StatsService(
    ITransactionRepository repository) : IStatsService
{
    public Task<StatsSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return repository.GetSummaryAsync(cancellationToken);
    }
}
