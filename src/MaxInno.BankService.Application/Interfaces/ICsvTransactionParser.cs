
using MaxInno.BankService.Application.DTOs;

namespace MaxInno.BankService.Application.Interfaces;

public interface ICsvTransactionParser
{
    IEnumerable<CsvTransactionRow> Parse(Stream stream);
}
