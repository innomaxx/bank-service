
namespace MaxInno.BankService.Application.Exceptions;

public class DuplicateTransactionException()
    : Exception("A transaction with the same identifiers already exists.");
