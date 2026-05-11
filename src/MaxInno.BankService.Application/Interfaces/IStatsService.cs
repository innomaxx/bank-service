
using MaxInno.BankService.Application.DTOs;

namespace MaxInno.BankService.Application.Interfaces;

public interface IStatsService
{
    Task<StatsSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
