using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.Porkbun.Client.Tests;

public sealed class ClientIsolationTests
{
    [Test]
    public async Task Clients_are_reused_only_within_the_same_provider(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Porkbun:ApiKey"] = "example";
        config["Porkbun:SecretApiKey"] = "example";

        await using var first = new PorkbunClientUtil(cache, config);
        await using var second = new PorkbunClientUtil(cache, config);
        var client = await first.Get(cancellationToken: cancellationToken);
        if (client != await first.Get(cancellationToken: cancellationToken) || client == await second.Get(cancellationToken: cancellationToken))
            throw new InvalidOperationException("Unexpected cache sharing.");
    }
}
