
using System.Globalization;

using FluentValidation;
using FluentValidation.Results;

using MaxInno.BankService.Application.DTOs;
using MaxInno.BankService.Application.Entities;
using MaxInno.BankService.Application.Interfaces;

namespace MaxInno.BankService.Application.Services;

public class BatchIngestionService(
    ICsvTransactionParser parser,
    IValidator<CsvTransactionRow> validator,
    ITransactionRepository repository,
    IDateTimeProvider dateTime) : IBatchIngestionService
{
    private const int BatchSize = 1000;

    public async Task<BatchIngestionResult> IngestAsync(Stream csvStream, CancellationToken cancellationToken = default)
    {
        var result = new BatchIngestionResult();
        var batch = new List<Transaction>(BatchSize);
        var seenExternalIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenContentKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (CsvTransactionRow row in parser.Parse(csvStream))
        {
            result.TotalRows++;

            if (row.ParseError is not null)
            {
                result.Rejected++;
                result.Errors.Add(new RowError { Row = row.RowNumber, Message = row.ParseError });
                continue;
            }

            ValidationResult validation = await validator.ValidateAsync(row, cancellationToken);

            if (!validation.IsValid)
            {
                result.Rejected++;

                foreach (ValidationFailure error in validation.Errors)
                {
                    result.Errors.Add(new RowError
                    {
                        Row = row.RowNumber,
                        Field = error.PropertyName,
                        Message = error.ErrorMessage
                    });
                }

                continue;
            }

            Guid customerId = Guid.Parse(row.CustomerId!);
            DateTimeOffset transactionDate = DateTimeOffset.Parse(row.TransactionDate!, null, DateTimeStyles.RoundtripKind);
            decimal amount = decimal.Parse(row.Amount!, NumberStyles.Any, CultureInfo.InvariantCulture);
            string currency = row.Currency!;
            string? externalId = row.ExternalId;

            if (externalId is not null)
            {
                var key = $"{customerId}:{externalId}";

                if (!seenExternalIds.Add(key) || await repository.ExistsAsync(customerId, externalId, cancellationToken))
                {
                    result.Rejected++;
                    result.Errors.Add(new RowError
                    {
                        Row = row.RowNumber,
                        Message = "Duplicate transaction."
                    });

                    continue;
                }
            }
            else
            {
                var key = $"{customerId}:{transactionDate:O}:{amount}:{currency}";

                if (!seenContentKeys.Add(key) || await repository.ExistsAsync(customerId, transactionDate, amount, currency, cancellationToken))
                {
                    result.Rejected++;

                    result.Errors.Add(new RowError
                    {
                        Row = row.RowNumber,
                        Message = "Duplicate transaction."
                    });

                    continue;
                }
            }

            batch.Add(new Transaction
            {
                Id = Guid.NewGuid(),
                CustomerId = customerId,
                TransactionDate = transactionDate,
                Amount = amount,
                Currency = currency,
                SourceChannel = row.SourceChannel!,
                ExternalId = externalId,
                CreatedAt = dateTime.UtcNow
            });

            result.Accepted++;

            // ReSharper disable once InvertIf
            if (batch.Count >= BatchSize)
            {
                await repository.AddRangeAsync(batch, cancellationToken);
                await repository.SaveChangesAsync(cancellationToken);
                batch.Clear();
            }
        }

        // ReSharper disable once InvertIf
        if (batch.Count > 0)
        {
            await repository.AddRangeAsync(batch, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return result;
    }
}
