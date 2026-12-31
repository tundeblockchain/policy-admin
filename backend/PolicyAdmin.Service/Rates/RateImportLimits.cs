using Microsoft.Extensions.Configuration;

namespace PolicyAdmin.Service.Rates;

// Technical limits protect the worker from oversized uploads, inflated workbooks and combinatorial grids.
internal sealed record RateImportLimits
{
    private const int BytesPerMiB = 1024 * 1024;
    internal int MaxFileBytes { get; init; } = 64 * BytesPerMiB;
    internal int MaxWorkbookBytes { get; init; } = 32 * BytesPerMiB;
    internal int MaxRows { get; init; } = 500_000;
    internal int MaxExcelRows { get; init; } = 50_000;
    internal int MaxExcelFileBytes { get; init; } = 5 * BytesPerMiB;
    internal int RowLimit(RateFileFormat format) =>
        format == RateFileFormat.Xlsx ? Math.Min(MaxExcelRows, MaxRows) : MaxRows;
    internal int MaxErrors { get; init; } = 100;

    internal static RateImportLimits ReadConfiguration(IConfiguration configuration)
    {
        var defaults = new RateImportLimits();
        int ReadLimit(string key, int fallback)
        {
            if (configuration[$"RateImports:{key}"] is not { } value)
                return fallback;
            if (int.TryParse(value, out var limit) && limit > 0)
                return limit;
            throw new InvalidOperationException($"RateImports:{key} must be a positive integer.");
        }
        return new()
        {
            MaxFileBytes = ReadLimit(nameof(MaxFileBytes), defaults.MaxFileBytes),
            MaxWorkbookBytes = ReadLimit(nameof(MaxWorkbookBytes), defaults.MaxWorkbookBytes),
            MaxRows = ReadLimit(nameof(MaxRows), defaults.MaxRows),
            MaxExcelRows = ReadLimit(nameof(MaxExcelRows), defaults.MaxExcelRows),
            MaxExcelFileBytes = ReadLimit(nameof(MaxExcelFileBytes), defaults.MaxExcelFileBytes),
            MaxErrors = ReadLimit(nameof(MaxErrors), defaults.MaxErrors)
        };
    }
}
