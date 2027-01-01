using PolicyAdmin.Service.Quotations;
using Xunit;

namespace PolicyAdmin.Api.Tests.Quotations;

public sealed class QuoteComparisonTests
{
    private static readonly string[] Visible =
        ["QUO-000001", "QUO-000002", "QUO-000003", "QUO-000004", "QUO-000005"];

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void PreservesRequestedColumnOrderWithoutMutatingInputs(int count)
    {
        var available = Visible.ToHashSet(StringComparer.Ordinal);
        var requested = Visible.Reverse().Take(count).ToArray();
        var expected = requested.ToArray();

        var result = QuoteComparison.SelectReferences(requested, available);

        Assert.Equal(expected, result);
        Assert.NotSame(requested, result);
        Assert.Equal(expected, requested);
        Assert.True(available.SetEquals(Visible));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(5)]
    public void RejectsInvalidScenarioCounts(int count) =>
        Assert.Null(QuoteComparison.SelectReferences(Visible[..count], Visible));

    [Fact]
    public void RejectsMissingSelection() =>
        Assert.Null(QuoteComparison.SelectReferences(null, Visible));

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("QUO-000001")]
    [InlineData("quo-000002")]
    [InlineData("QUO-999999")]
    public void RejectsEntireComparisonForInvalidDuplicateOrUnavailableReference(string? reference) =>
        Assert.Null(QuoteComparison.SelectReferences([Visible[0], reference], Visible));
}
