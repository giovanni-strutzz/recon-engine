using Fintech.Reconciliation.Application.Interfaces;
using StackExchange.Redis;

namespace Fintech.Reconciliation.Infrastructure.Cache;

public class CacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;

    public CacheService(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task<bool> TryAcquireLockAsync(string key, TimeSpan expiration)
    {
        var database = _redis.GetDatabase();
        
        return await database.StringSetAsync($"lock:{key}", "locked", expiration, When.NotExists);
    }

}