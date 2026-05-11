
namespace MaxInno.BankService.Application.DTOs;

public class PagedResult<T>
{
    public IReadOnlyList<T> Data { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }
}
