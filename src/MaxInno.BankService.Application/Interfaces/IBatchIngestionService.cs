
using MaxInno.BankService.Application.DTOs;

namespace MaxInno.BankService.Application.Interfaces;

public interface IBatchIngestionService
{
    Task<BatchIngestionResult> IngestAsync(Stream csvStream, CancellationToken cancellationToken = default);
}
