using System.Data;
using System.Data.Common;
using PolicyAdmin.Repository.Interfaces;
using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;
using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Services;

internal sealed class RateDraftService(IProductVersionRepository products, IRateRepository rates,
    IRateImportService validator, RateImportLimits limits) : IRateDraftService
{
    private const string Permission = "rates.manage";

    public async Task<AccessResult<RateVersionSummary[]>> FetchRateVersionsAsync(AccessActor actor,
        CancellationToken token)
    {
        if (!CanManageRates(actor))
            return new(AccessOutcome.Forbidden);

        try
        {
            return new(AccessOutcome.Allowed, await rates.FetchRateVersionsAsync(token));
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    public async Task<AccessResult<RateImportResult>> ImportRatesAsync(AccessActor actor, RateUpload upload,
        bool saveDraft, CancellationToken token)
    {
        if (!CanManageRates(actor))
            return new(AccessOutcome.Forbidden);

        RateFileFormat? format = upload.Extension.ToLowerInvariant() switch
        {
            ".csv" => RateFileFormat.Csv,
            ".xlsx" => RateFileFormat.Xlsx,
            _ => null
        };
        if (format is null || upload.Content.Length == 0 || upload.EffectiveFrom == default ||
            upload.EffectiveTo == DateOnly.MaxValue || upload.EffectiveFrom == DateOnly.MaxValue)
            return new(AccessOutcome.Invalid);
        if (upload.Content.Length > limits.MaxFileBytes ||
            (format == RateFileFormat.Xlsx && upload.Content.Length > limits.MaxExcelFileBytes))
            return ValidationError("FileTooLarge");

        try
        {
            return await ValidateAndImportAsync(actor, upload, format.Value, saveDraft, token);
        }
        catch (Exception error) when (error is DbException or TimeoutException or DataException)
        {
            return new(AccessOutcome.Unavailable);
        }
    }

    private async Task<AccessResult<RateImportResult>> ValidateAndImportAsync(AccessActor actor, RateUpload upload,
        RateFileFormat format, bool saveDraft, CancellationToken token)
    {
        var versions = await products.FetchProductVersionsAsync(token);
        var product = versions.SingleOrDefault(p => p.ProductVersionId == upload.ProductVersionId);
        if (product is null)
            return ValidationError("UnknownProductVersion");

        if (upload.EffectiveFrom < product.EffectiveFrom ||
            (product.EffectiveTo is { } end && (upload.EffectiveTo is null || upload.EffectiveTo > end)))
            return ValidationError("OutsideProductDates");

        var grid = ProductRateGrid.CreateRateGrid(product, limits.RowLimit(format), token);
        if (grid is null)
            return ValidationError("GridTooLarge");

        var version = new RateVersion(product.ProductVersionId, Guid.NewGuid(), upload.EffectiveFrom, upload.EffectiveTo);
        var preview = validator.PreviewRateImport(upload.Content, format, version, grid, token);
        if (!saveDraft || preview.Errors.Count > 0)
            return new(AccessOutcome.Allowed, new(null, preview.AnnualRates.Count, preview.Errors));

        var draft = BuildDraft(preview);
        var saved = await rates.SaveRateDraftAsync(draft,
            snapshot => AccessPolicy.AuthorizedActor(snapshot, actor.Subject, Permission)?.Username, token);
        if (!saved)
            return new(AccessOutcome.Forbidden);

        return new(AccessOutcome.Allowed, new(version.RateVersionId, draft.Entries.Length, []));
    }

    private static AccessResult<RateImportResult> ValidationError(string code) =>
        new(AccessOutcome.Allowed, new(null, 0, [new(code)]));

    private static bool CanManageRates(AccessActor actor) =>
        actor.Profile.BrokerageId is null && actor.Profile.Permissions.Contains(Permission) &&
        AccessPolicy.ConsistentScope(actor.Profile.Roles, null);

    private static RateDraft BuildDraft(RatePreview preview)
    {
        var version = preview.Version;
        var summary = new RateVersionSummary(version.RateVersionId, version.ProductVersionId, version.EffectiveFrom,
            version.EffectiveTo, "Draft", preview.AnnualRates.Count);
        var rows = preview.AnnualRates.Select(pair => new RateEntry(pair.Key.FirstLife.Age,
            pair.Key.FirstLife.Smoker, pair.Key.SecondLife?.Age, pair.Key.SecondLife?.Smoker, pair.Key.TermYears,
            pair.Key.BenefitCode, pair.Key.CoverBand, pair.Value)).ToArray();
        return new(summary, rows);
    }
}
