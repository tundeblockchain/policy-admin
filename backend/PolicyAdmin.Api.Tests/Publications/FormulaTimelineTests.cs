using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Publications;
using Xunit;

namespace PolicyAdmin.Api.Tests.Publications;

public sealed class FormulaTimelineTests
{
    private static readonly Guid Product = Guid.Parse("00000000-0000-4000-8000-000000000001");
    private static readonly Guid OtherProduct = Guid.Parse("00000000-0000-4000-8000-000000000002");
    private static readonly DateOnly Start = new(2030, 1, 1);
    private static readonly DateOnly Cutover = new(2030, 7, 1);
    private static readonly FormulaVersion Initial = new(Guid.Parse("00000000-0000-4000-8000-000000000003"),
        Product, 0m, 0m, "AwayFromZero", [], "tester", DateTime.UnixEpoch);
    private static readonly FormulaVersion Successor = Initial with
    {
        FormulaVersionId = Guid.Parse("00000000-0000-4000-8000-000000000004")
    };

    [Fact]
    public void SwitchesExactlyOnSuccessorStartRegardlessOfListOrder()
    {
        FormulaPeriod[] periods =
        [
            new(Successor, Cutover, null, "Published"),
            new(Initial, Start, Cutover, "Published")
        ];
        Assert.Null(FormulaTimeline.SelectFormulaPeriod(periods, Product, Start.AddDays(-1)));
        Assert.Same(periods[1], FormulaTimeline.SelectFormulaPeriod(periods, Product, Start));
        Assert.Same(periods[1], FormulaTimeline.SelectFormulaPeriod(periods, Product, Cutover.AddDays(-1)));
        Assert.Same(periods[0], FormulaTimeline.SelectFormulaPeriod(periods, Product, Cutover));
        Assert.Same(periods[0], FormulaTimeline.SelectFormulaPeriod(periods, Product, Cutover.AddDays(1)));
    }

    [Fact]
    public void BlocksMissingAndOverlappingPeriods()
    {
        FormulaPeriod first = new(Initial, Start, Cutover, "Published");
        FormulaPeriod second = new(Successor, Cutover, null, "Published");
        Assert.Null(FormulaTimeline.SelectFormulaPeriod([], Product, Start));
        Assert.Null(FormulaTimeline.SelectFormulaPeriod([first], Product, Cutover));
        var overlap = first with { EffectiveTo = null };
        Assert.Null(FormulaTimeline.SelectFormulaPeriod([overlap, second], Product, Cutover));
        Assert.Null(FormulaTimeline.SelectFormulaPeriod([second, overlap], Product, Cutover));
    }

    [Theory]
    [InlineData("Draft")]
    [InlineData("Pending")]
    [InlineData("Rejected")]
    public void IgnoresUnpublishedFormulasAndOtherProductVersions(string status)
    {
        FormulaPeriod other = new(Initial with { ProductVersionId = OtherProduct }, Start, null, "Published");
        FormulaPeriod unpublished = new(Initial, Start, null, status);
        FormulaPeriod current = new(Successor, Cutover, null, "Published");
        Assert.Null(FormulaTimeline.SelectFormulaPeriod([other, unpublished], Product, Cutover));
        Assert.Same(current, FormulaTimeline.SelectFormulaPeriod([other, unpublished, current], Product, Cutover));
    }
}
