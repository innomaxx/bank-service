
namespace MaxInno.BankService.Application.DTOs;

public class BatchIngestionResult
{
    public int TotalRows { get; set; }

    public int Accepted { get; set; }

    public int Rejected { get; set; }

    public List<RowError> Errors { get; init; } = [];
}

public class RowError
{
    public int Row { get; init; }

    public string? Field { get; init; }

    public string Message { get; init; } = null!;
}
