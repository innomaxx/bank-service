
using CsvHelper.Configuration;

using MaxInno.BankService.Application.DTOs;

namespace MaxInno.BankService.Infrastructure.Csv;

public sealed class CsvTransactionRowMap : ClassMap<CsvTransactionRow>
{
    public CsvTransactionRowMap()
    {
        Map(row => row.CustomerId).Name("customer_id");
        Map(row => row.TransactionDate).Name("transaction_date");
        Map(row => row.Amount).Name("amount");
        Map(row => row.Currency).Name("currency");
        Map(row => row.SourceChannel).Name("source_channel");
        Map(row => row.ExternalId).Name("external_id").Optional();
        Map(row => row.RowNumber).Ignore();
        Map(row => row.ParseError).Ignore();
    }
}
