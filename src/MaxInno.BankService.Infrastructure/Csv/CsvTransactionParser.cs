
using System.Globalization;

using CsvHelper;
using CsvHelper.Configuration;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Infrastructure.Csv;

public class CsvTransactionParser : ICsvTransactionParser
{
    public IEnumerable<CsvTransactionRow> Parse(Stream stream)
    {
        var reader = new StreamReader(stream, leaveOpen: true);
        var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
        });
        csv.Context.RegisterClassMap<CsvTransactionRowMap>();

        bool hasHeader;
        try
        {
            hasHeader = csv.Read();
        }
        catch
        {
            yield break;
        }

        if (!hasHeader) yield break;

        try
        {
            csv.ReadHeader();
        }
        catch
        {
            yield break;
        }

        var rowNumber = 1;
        while (true)
        {
            rowNumber++;
            bool hasRow;
            string? readError = null;
            try
            {
                hasRow = csv.Read();
            }
            catch (Exception ex)
            {
                hasRow = false;
                readError = ex.Message;
            }

            if (readError is not null)
            {
                yield return new CsvTransactionRow { RowNumber = rowNumber, ParseError = readError };
                continue;
            }

            if (!hasRow)
            {
                break;
            }

            CsvTransactionRow row;
            string? parseError = null;
            try
            {
                row = csv.GetRecord<CsvTransactionRow>()!;
            }
            catch (Exception ex)
            {
                row = new CsvTransactionRow();
                parseError = ex.Message;
            }
            
            row.RowNumber = rowNumber;
            row.ParseError = parseError;
            
            yield return row;
        }
    }
}
