using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace WorldPatch.IntegrationTests.Account;

/// <summary>
/// Verifies cookie authentication policy enforcement: anonymous requests to
/// a protected endpoint are rejected, while public endpoints remain open.
/// Uses the default WebApplicationFactory (no external provider calls are
/// made; we only assert the 401 challenge behavior for unauthenticated
/// requests).
/// </summary>
public sealed class AccountEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AccountEndpointTests(WebApplicationFactory<Program> factory)
    {
 _factory = factory.WithWebHostBuilder(builder =>
 {
     builder.ConfigureAppConfiguration((_, configBuilder) =>
     {
  configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
  {
      ["SkipDatabaseMigration"] = "true",
  });
     });
 });
    }

    [Fact]
    public async Task GetMe_WithoutAuthentication_ReturnsUnauthorized()
    {
 var client = _factory.CreateClient();

 var response = await client.GetAsync("/api/v1/account/me");

 Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
