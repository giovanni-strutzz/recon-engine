namespace Fintech.Reconciliation.Domain.Entities;

public class ReconciliationBatch
{
    public Guid Id { get; private set; }
    public string FileName { get; private set; }
    public DateTime ProcessedAt { get; private set; }
    public BatchStatus Status { get; private set; }
    public List<Divergence> Divergences { get; private set; }

    public ReconciliationBatch(string fileName)
    {
        Id = Guid.NewGuid();
        FileName = fileName;
        Status = BatchStatus.Pending;
        Divergences = new();
    }

    public void MarkAsCompleted() => Status = BatchStatus.Completed;
    public void AddDivergence(string reason, decimal amount) => Divergences.Add(new Divergence(reason, amount));
}

public enum BatchStatus { Pending, Processing, Completed, Failed }
public record Divergence(string Reason, decimal Amount);