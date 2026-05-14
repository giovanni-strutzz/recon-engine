using Fintech.Reconciliation.Domain.Entities;

namespace Fintech.Reconciliation.Domain.Repositories;

public interface IReconciliationRepository
{
    Task SaveBatchAsync(ReconciliationBatch batch);
    Task UpdateStatusAsync(Guid batchId, BatchStatus status);
}