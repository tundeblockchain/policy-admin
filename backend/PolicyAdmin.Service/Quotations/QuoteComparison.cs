namespace PolicyAdmin.Service.Quotations;

internal static class QuoteComparison
{
    internal const int MinimumScenarios = 2;
    internal const int MaximumScenarios = 4;

    // The caller supplies only saved revisions visible to this actor. Treat missing and
    // inaccessible references identically and never return a partial comparison.
    internal static string[]? SelectReferences(
        IReadOnlyList<string?>? requested, IEnumerable<string> visibleReferences)
    {
        if (requested is null || requested.Count is < MinimumScenarios or > MaximumScenarios)
            return null;

        var visible = visibleReferences.ToHashSet(StringComparer.Ordinal);
        var ordered = new string[requested.Count];
        for (var index = 0; index < requested.Count; index++)
        {
            var reference = requested[index];
            // Consume each match once in a local copy so repeated selections fail.
            if (string.IsNullOrWhiteSpace(reference) || !visible.Remove(reference))
                return null;

            ordered[index] = reference;
        }

        return ordered;
    }
}
