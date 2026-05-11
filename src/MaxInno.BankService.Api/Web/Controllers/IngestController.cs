
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Api.Web.Controllers;

[ApiController]
[Route("ingest")]
public class IngestController(
    IBatchIngestionService batchService,
    ITransactionService transactionService,
    IValidator<CreateTransactionCommand> validator) : ControllerBase
{
    [HttpPost("batch")]
    [RequestSizeLimit(500_000_000)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> IngestBatch(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length is 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = 400,
                Title = "Bad Request",
                Detail = "No file provided or file is empty."
            });
        }

        await using Stream stream = file.OpenReadStream();
        BatchIngestionResult result = await batchService.IngestAsync(stream, cancellationToken);
        return Ok(result);
    }

    [HttpPost("transaction")]
    public async Task<IActionResult> IngestTransaction(
        [FromBody] CreateTransactionCommand command,
        CancellationToken cancellationToken)
    {
        ValidationResult validation = await validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            foreach (ValidationFailure error in validation.Errors)
            {
                ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
            }
            return ValidationProblem(ModelState);
        }

        TransactionDto dto = await transactionService.CreateAsync(command, cancellationToken);
        return CreatedAtAction(nameof(IngestTransaction), new { id = dto.Id }, dto);
    }
}
