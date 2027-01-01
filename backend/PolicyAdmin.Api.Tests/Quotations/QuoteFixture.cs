using Moq;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Products;
using PolicyAdmin.Service.Quotations;
using static PolicyAdmin.Api.Tests.Publications.PublicationExamples;

namespace PolicyAdmin.Api.Tests.Quotations;

internal sealed class QuoteFixture
{
    internal const string Customer = "CUS-000001", Other = "CUS-000002";
    internal const string Calculate = "quotes.calculate", Breakdown = "quotes.breakdown";
    internal static readonly QuoteRequest Quick = new("Quick", Start, new(false, Start.AddYears(-35)),
        20, "Monthly", 250_000m);
    internal static readonly QuoteRequest Full = Quick with
    {
        Kind = "Full", FirstLife = new(false, CustomerReference: Customer)
    };
    internal static readonly DateTime Modified = DateTime.UnixEpoch;
    internal readonly Mock<IQuoteRepository> Repository = new(MockBehavior.Strict);
    internal readonly Mock<IQuoteTransaction> Transaction = new(MockBehavior.Strict);
    internal AccessActor Actor { get; }
    internal PublicationState Snapshot { get; set; }
    internal QuoteRow? Saved { get; private set; }
    internal CoverRow[] Covers { get; private set; } = [];
    internal BreakdownRow[] Lines { get; private set; } = [];

    internal QuoteFixture(string? brokerage = null, string[]? grants = null)
    {
        var permissions = grants ?? [Calculate, Breakdown, "customers.fetch"];
        var role = brokerage is null ? "Staff" : "Broker";
        Actor = new(Maker, new("Maker", [role], permissions, brokerage));
        var maker = new ManagedUser(Maker, "staff@example.test", "Maker", [role], brokerage, true, 1);
        var formula = new FormulaVersion(Guid.NewGuid(), Product.ProductVersionId, 0m, 0m, "AwayFromZero",
            [new("Life", 1m, 0m, 0m, 0m, 0m), new("CriticalIllnessAccelerated", 1m, 0m, 0m, 0m, 0m)],
            maker.Username, Modified);
        var publication = new FormulaPublicationRow(Guid.NewGuid(), Product.ProductVersionId, formula.FormulaVersionId,
            Start, null, "Published", Maker, maker.Username, "Checker", null, maker.Username, "Checker", Modified, Revision);
        Snapshot = State() with
        {
            Access = new([maker], [new(role, permissions, 1)]),
            Products = [Product with { Status = "Published", CoverBands = ["A", "B"], BandUpperLimitsGbp = [50_000m] }],
            Rates = [Rate with { Status = "Published" }],
            Formulas = [formula],
            FormulaRows = [publication]
        };
        Repository.Setup(r => r.ExecuteQuoteAsync(
            It.IsAny<Func<PublicationState, IQuoteTransaction, Task<QuoteResult>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<PublicationState, IQuoteTransaction, Task<QuoteResult>> run, CancellationToken _) =>
                run(Snapshot, Transaction.Object));
        Transaction.Setup(t => t.AllocateQuotationNumberAsync()).ReturnsAsync(1L);
        Transaction.Setup(t => t.SaveRevisionAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<QuoteRelation>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        Transaction.Setup(t => t.SaveQuoteAsync(It.IsAny<QuoteRow>(), It.IsAny<CoverRow[]>(), It.IsAny<BreakdownRow[]>()))
            .Callback<QuoteRow, CoverRow[], BreakdownRow[]>((row, covers, lines) => (Saved, Covers, Lines) = (row, covers, lines))
            .Returns(Task.CompletedTask);
    }

    internal Task<QuoteResult> Price(QuoteRequest request) =>
        new QuoteService(Repository.Object, new LevelTermService()).CalculateQuoteAsync(Actor, request, default);

    internal void AllowCustomer(CustomerFilter filter, string reference, int age)
    {
        PersonalDetails personal = new("Mr", "Sample", "Example", Start.AddYears(-age), "GB", "GB", "GB");
        IndividualDetails details = new(personal, new(null, "Other", null), new(null, null, null, null, null, null, null, null));
        Transaction.Setup(t => t.FetchCustomerAsync(filter, reference))
            .ReturnsAsync(new CustomerRecord(reference, details, new("Simulated", "Simulated"), []));
    }

    internal void ReturnRates(params decimal?[] values) =>
        Transaction.Setup(t => t.FetchRatesAsync(Rate.RateVersionId, It.IsAny<SimulationKey[]>()))
            .ReturnsAsync(values.Select(value => new SimulationRate(value)).ToArray());
}
