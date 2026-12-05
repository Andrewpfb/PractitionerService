using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PractitionerService.Application.Interfaces;

namespace PractitionerService.Infrastructure.Caching;

public class RedisCacheService(IOptions<CacheSettings> _cacheOptions, IDistributedCache _distributedCache, ILogger<RedisCacheService> _logger) : ICacheService
{
    private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(_cacheOptions.Value.ExpirationMinutes);
    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var json = await _distributedCache.GetStringAsync(key, ct);
            if (string.IsNullOrWhiteSpace(json))
            {
                _logger.LogInformation("Cache MISS for key {CacheKey}", key);
                return default;
            }

            _logger.LogInformation("Cache HIT for key {CacheKey}", key);
            return JsonSerializer.Deserialize<T>(json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to read key {CacheKey} from Redis. Falling back to DB.", key);
            return default;
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct)
    {
        try
        {
            await _distributedCache.RemoveAsync(key, ct);
            _logger.LogInformation("Cache removed for key {CacheKey}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to invalidate key {CacheKey} in Redis.", key);
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken ct = default)
    {
        try
        {
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration ?? _defaultExpiration
            };

            var json = JsonSerializer.Serialize(value);
            await _distributedCache.SetStringAsync(key, json, options, ct);
            _logger.LogInformation("Cache set for key {CacheKey}", key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to write key {CacheKey} to Redis.", key);
        }
    }
}