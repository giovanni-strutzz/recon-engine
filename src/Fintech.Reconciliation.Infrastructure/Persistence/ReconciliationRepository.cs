using Fintech.Reconciliation.Domain.Entities;
using Fintech.Reconciliation.Domain.Repositories;
using MongoDB.Driver;

namespace Fintech.Reconciliation.Infrastructure.Persistence;

public class ReconciliationRepository : IReconciliationRepository
{
    private readonly IMongoCollection<ReconciliationBatch> _collection;

    public ReconciliationRepository(IMongoClient client)
    {
        var database = client.GetDatabase("reconciliation");
        _collection = database.GetCollection<ReconciliationBatch>("reconciliation_batches");
    }

    public async Task SaveBatchAsync(ReconciliationBatch batch)
    {
        await _collection.InsertOneAsync(batch);
    }

    public async Task UpdateStatusAsync(Guid batchId, BatchStatus status)
    {
       var filter = Builders<ReconciliationBatch>.Filter.Eq(batch => batch.Id, batchId);
       var update = Builders<ReconciliationBatch>.Update.Set(batch => batch.Status, status);
       
       await _collection.UpdateOneAsync(filter, update);
    }
}