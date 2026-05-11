
using Riok.Mapperly.Abstractions;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;

namespace MaxInno.BankService.Application.Mapping;

[Mapper]
public partial class TransactionMapper : ITransactionMapper
{
    public partial TransactionDto Map(Transaction source);
}
