using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests.Customers;

public sealed class CustomerAccessTests
{
    private static AccessActor Staff(params string[] grants) =>
        new("staff", new AccessProfile("Taylor", ["Staff"], grants, null));

    private static readonly AddressRequest Request = new(
        new PostalAddress("1 Example Way", null, "Town", null, "ZZ1 1ZZ", "UK"), new DateOnly(2026, 1, 2));

    [Theory]
    [InlineData("customers.fetch")]
    [InlineData("customers.edit")]
    public async Task ChangingAddressRequiresReadAndWrite(string grant)
    {
        var repository = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var service = new CustomerService(repository.Object, new CustomerRegistrationService(), new());
        var result = await service.ChangeAddressAsync(Staff(grant), "CUS-000001", Request, CancellationToken.None);
        Assert.Equal(AccessOutcome.Forbidden, result);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("customers.fetch")]
    [InlineData("customers.edit")]
    public async Task LosingEitherPermissionBeforeTheWriteDeniesAnOtherwiseValidChange(string remaining)
    {
        var snapshot = new AccessSnapshot(
            [new ManagedUser("staff", "staff@example.test", "Taylor", ["Staff"], null, true, 1)],
            [new ManagedRole("Staff", [remaining], 2)]);
        var repository = new Mock<ICustomerRepository>(MockBehavior.Strict);
        repository.Setup(r => r.ChangeAddressAsync(It.IsAny<Func<AccessSnapshot, string?>>(), "CUS-000001",
                It.IsAny<Func<CustomerAddress[], string, AddressAmendment?>>(), CancellationToken.None))
            .Returns((Func<AccessSnapshot, string?> authorize, string reference,
                Func<CustomerAddress[], string, AddressAmendment?> amend, CancellationToken token) =>
                Task.FromResult(authorize(snapshot) is null ? AccessOutcome.Forbidden : AccessOutcome.Allowed));
        var service = new CustomerService(repository.Object, new CustomerRegistrationService(), new());
        var result = await service.ChangeAddressAsync(Staff("customers.fetch", "customers.edit"), "CUS-000001",
            Request, CancellationToken.None);
        Assert.Equal(AccessOutcome.Forbidden, result);
        repository.VerifyAll();
    }

    [Fact]
    public async Task EditOnlyGrantCannotSearchOrFetchByReference()
    {
        var repository = new Mock<ICustomerRepository>(MockBehavior.Strict);
        var service = new CustomerService(repository.Object, new CustomerRegistrationService(), new());
        var actor = Staff("customers.edit");
        var search = await service.SearchAsync(actor, null, CancellationToken.None);
        var direct = await service.FetchAsync(actor, "CUS-000001", CancellationToken.None);
        Assert.Equal(AccessOutcome.Forbidden, search.Outcome);
        Assert.Equal(AccessOutcome.Forbidden, direct.Outcome);
        repository.VerifyNoOtherCalls();
    }
}
