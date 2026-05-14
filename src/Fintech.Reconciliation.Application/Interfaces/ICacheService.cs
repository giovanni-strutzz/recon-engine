namespace Fintech.Reconciliation.Application.Interfaces;

public interface ICacheService
{
    Task<bool> TryAcquireLockAsync(string key, TimeSpan expiration);
}