
using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;

namespace MaxInno.BankService.Application.Mapping;

public interface ITransactionMapper
{
    TransactionDto Map(Transaction source);
}
