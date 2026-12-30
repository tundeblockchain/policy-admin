using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PolicyAdmin.Repository;
using PolicyAdmin.Repository.Interfaces;

namespace PolicyAdmin.AcceptanceTests;

internal static class RepositoryChecks
{
    public static async Task VerifyProfiles(string login)
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { [ConnectionStringNames.PolicyAdminKey] = login }).Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddRepositories();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var profiles = scope.ServiceProvider.GetRequiredService<IProfileRepository>();
        Assert.Null(await profiles.FindAsync("unmapped", CancellationToken.None));
        var staff = await profiles.FindAsync("pas-staff", CancellationToken.None);
        Assert.NotNull(staff);
        Assert.Contains("internal.view", staff.Permissions);
    }
}
