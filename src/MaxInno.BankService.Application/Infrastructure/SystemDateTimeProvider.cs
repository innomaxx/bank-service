
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Application.Infrastructure;

public class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
