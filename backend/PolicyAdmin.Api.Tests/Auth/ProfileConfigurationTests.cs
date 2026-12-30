using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PolicyAdmin.Repository;
using Xunit;

namespace PolicyAdmin.Api.Tests.Auth;

public class ProfileConfigurationTests
{
    [Theory]
    [InlineData("")]
    [InlineData("private-invalid-setting")]
    public async Task UnusableDatabaseConfigurationReturnsGenericFailure(string setting)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("Firebase:ProjectId", ProfileHost.Demo);
            builder.UseSetting("FIREBASE_AUTH_EMULATOR_HOST", "127.0.0.1:9099");
            builder.UseSetting(ConnectionStringNames.PolicyAdminKey, setting);
        });
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = ProfileHost.Token();
        using var response = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.DoesNotContain("private-invalid-setting", await response.Content.ReadAsStringAsync());
    }
}
