
using Microsoft.AspNetCore.Mvc;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Api.Web.Controllers;

[ApiController]
[Route("customers")]
public class CustomersController(
    ITransactionService transactionService) : ControllerBase
{
    [HttpGet("{id:guid}/transactions")]
    public async Task<IActionResult> GetTransactions(Guid id, [FromQuery] TransactionQueryParams query, CancellationToken cancellationToken)
    {
        PagedResult<TransactionDto> result = await transactionService.GetByCustomerAsync(id, query, cancellationToken);
        return Ok(result);
    }
}
