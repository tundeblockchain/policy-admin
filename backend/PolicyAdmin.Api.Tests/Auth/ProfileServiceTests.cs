using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Auth;

public sealed class ProfileServiceTests
{
    [Fact]
    public async Task BrokerReadOnlyRestrictsOverlappingGrants()
    {
        var repository = new Mock<IProfileRepository>(MockBehavior.Strict);
        repository.Setup(repo => repo.FindAsync("broker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile("Broker", ["Broker", "Broker Read-Only"],
                ["customers.fetch", "customers.edit", "users.fetch", "roles.edit", "policies.issue"], "A"));

        var result = await new ProfileService(repository.Object).ResolveAsync("broker", CancellationToken.None);

        Assert.NotNull(result.Profile);
        Assert.Equal(["customers.fetch"], result.Profile.Permissions);
    }

    [Theory]
    [InlineData(" ", "Staff", "dashboard.view")]
    [InlineData("Sam Example", " ", "dashboard.view")]
    [InlineData("Sam Example", "Staff", " ")]
    public async Task InvalidProfileDataDeniesAccessWithoutReportingAnOutage(
        string displayName, string role, string permission)
    {
        var repository = new Mock<IProfileRepository>(MockBehavior.Strict);
        repository.Setup(repo => repo.FindAsync("staff", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccessProfile(displayName, [role], [permission], null));

        var result = await new ProfileService(repository.Object).ResolveAsync("staff", CancellationToken.None);

        Assert.Null(result.Profile);
        Assert.False(result.Unavailable);
    }

    [Fact]
    public async Task RepositoryTimeoutIsReportedAsAnOutage()
    {
        var repository = new Mock<IProfileRepository>(MockBehavior.Strict);
        repository.Setup(repo => repo.FindAsync("staff", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());

        var result = await new ProfileService(repository.Object).ResolveAsync("staff", CancellationToken.None);

        Assert.Null(result.Profile);
        Assert.True(result.Unavailable);
    }

    [Fact]
    public async Task CallerCancellationReachesTheRepositoryAndPropagates()
    {
        using var request = new CancellationTokenSource();
        var repository = new Mock<IProfileRepository>(MockBehavior.Strict);
        repository.Setup(repo => repo.FindAsync("staff", It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) =>
            {
                request.Cancel();
                return Task.FromCanceled<AccessProfile?>(token);
            });

        var service = new ProfileService(repository.Object);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ResolveAsync("staff", request.Token));
    }
}
