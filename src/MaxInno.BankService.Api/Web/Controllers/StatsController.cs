
using Microsoft.AspNetCore.Mvc;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Api.Web.Controllers;

[ApiController]
[Route("stats")]
public class StatsController(
    IStatsService statsService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        StatsSummaryDto result = await statsService.GetSummaryAsync(cancellationToken);
        return Ok(result);
    }
}
