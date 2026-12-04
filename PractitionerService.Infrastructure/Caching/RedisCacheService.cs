using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using PractitionerService.Application.Interfaces;

namespace PractitionerService.Infrastructure.Caching;

public class RedisCacheService(IDistributedCache _distributedCache) : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var json = await _distributedCache.GetStringAsync(key, ct);
        return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json);
    }

    public async Task RemoveAsync(string key, CancellationToken ct)
    {
        await _distributedCache.RemoveAsync(key, ct);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default)
    {
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(5)
        };

        var json = JsonSerializer.Serialize(value);
        await _distributedCache.SetStringAsync(key, json, options, ct);
    }
}