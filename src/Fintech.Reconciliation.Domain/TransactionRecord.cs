namespace Fintech.Reconciliation.Domain;

public record TransactionRecord(
    string TransactionId,
    decimal Amount,
    DateTime TransactionDate,
    string Description);