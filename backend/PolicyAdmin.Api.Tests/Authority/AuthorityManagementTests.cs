using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Authority;

public sealed class AuthorityManagementTests
{
    [Fact]
    public async Task DisabledDemoAllowsDirectoryWithoutQueryingDemoTables()
    {
        var repository = new Mock<IAuthorityRepository>(MockBehavior.Strict);
        var service = new AuthorityService(repository.Object, new DemoApprovals());
        var profile = new AccessProfile("Admin", ["System Administrator"], ["users.fetch", "users.edit"], null);
        var actor = new AccessActor("admin", profile);
        var result = await service.ListAsync(actor, CancellationToken.None);
        Assert.Equal(AccessOutcome.Allowed, result.Outcome);
        Assert.Empty(result.Data!);
        var limit = new AuthorityLimit("staff", 1, 1, 0);
        Assert.Equal(AccessOutcome.Forbidden, await service.SaveAsync(actor, limit, CancellationToken.None));
        repository.VerifyNoOtherCalls();
    }
}
