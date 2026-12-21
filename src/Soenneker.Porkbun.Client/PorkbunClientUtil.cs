using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Porkbun.Client.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Porkbun.Client;

/// <inheritdoc cref="IPorkbunClientUtil" />
public sealed class PorkbunClientUtil : IPorkbunClientUtil
{
    private static readonly Uri _defaultAddress = new("https://api.porkbun.com/api/json/v3/");
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _configuration;
    private static readonly string _prefix = nameof(PorkbunClientUtil) + ":" + System.Security.Cryptography.RandomNumberGenerator.GetHexString(16, lowercase: true);
    private static long _nextId;
    private readonly string _cacheKey = string.Create(_prefix.Length + 16, Interlocked.Increment(ref _nextId), static (buffer, id) =>
    {
        _prefix.AsSpan().CopyTo(buffer);
        id.TryFormat(buffer[_prefix.Length..], out _, "x16");
    });

    public PorkbunClientUtil(IHttpClientCache httpClientCache, IConfiguration configuration)
    {
        _httpClientCache = httpClientCache;
        _configuration = configuration;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_cacheKey, _configuration, static configuration => new HttpClientOptions
        {
            BaseAddress = configuration["Porkbun:ClientBaseUrl"] is { } url ? new Uri(url) : _defaultAddress,
            DefaultRequestHeaders = new Dictionary<string, string>
            {
                ["X-API-Key"] = configuration.GetStringStrict("Porkbun:ApiKey"),
                ["X-Secret-API-Key"] = configuration.GetStringStrict("Porkbun:SecretApiKey")
            }
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_cacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_cacheKey);
    }
}
