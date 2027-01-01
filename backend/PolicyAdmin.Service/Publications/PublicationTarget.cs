using PolicyAdmin.Repository.Models;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Publications;

internal sealed record PublicationTarget(ProductVersion Product, RateVersionSummary? Rate)
{
    public string Kind => Rate is null ? "Product" : "Rate";
    public Guid VersionId => Rate?.RateVersionId ?? Product.ProductVersionId;
    public DateOnly Start => Rate?.EffectiveFrom ?? Product.EffectiveFrom;
    public DateOnly? End => Rate is null ? Product.EffectiveTo : Rate.EffectiveTo;
    public string Status => Rate?.Status ?? Product.Status;
    public string Transaction => Rate is null
        ? nameof(ApprovalTransaction.ProductPublication) : nameof(ApprovalTransaction.RateChange);
    public string Description => $"{Kind} {VersionId:D}";

    public static string? Permission(string kind) => kind switch
    {
        "Product" => AccessPolicy.ProductsManage,
        "Rate" => AccessPolicy.RatesManage,
        _ => null
    };

    public static PublicationTarget? FindVersion(PublicationState state, string kind, Guid versionId)
    {
        var rate = kind == "Rate" ? state.Rates.SingleOrDefault(item => item.RateVersionId == versionId) : null;
        if (kind == "Rate" && rate is null)
            return null;

        var product = state.Products.SingleOrDefault(p => p.ProductVersionId == (rate?.ProductVersionId ?? versionId));
        return product is null ? null : new(product, rate);
    }

    public static PublicationTarget FromRow(PublicationState state, PublicationRow row)
    {
        var target = FindVersion(state, row.RateVersionId is null ? "Product" : "Rate",
            row.RateVersionId ?? row.ProductVersionId);
        if (target is null || target.Product.ProductVersionId != row.ProductVersionId)
            throw new System.Data.DataException("Missing publication subject");

        return target;
    }

    public ApprovalRow ForReview(PublicationRow row) =>
        new(row.Id, Transaction, Description, null, row.Status, row.MakerUid, row.Maker,
            row.Checker, row.Revision, row.Reason, row.ChangedBy, row.DateModified);

    public PublicationDecision Apply(ApprovalDecision decision, PublicationState state)
    {
        if (decision.Write is not { } write)
            return new(decision.Outcome);

        var publish = write.Status == "Approved";
        FormulaPublicationRow? previous = null;
        var closures = publish ? PublicationTimeline.PlanClosures(state, this, out previous) : [];
        if (closures is null)
            return new(AccessOutcome.Conflict);

        return new(AccessOutcome.Allowed, new(write.Id, Product.ProductVersionId, Rate?.RateVersionId,
            publish ? "Published" : write.Status, write.Revision, write.ActorUid, write.ActorName, write.Reason,
            write.CheckerName, write.CheckerUid, End), closures)
        {
            // Product closure is always first, followed by any rate closure.
            FormulaClosure = FormulaTimeline.Close(previous, Start, write, productClosureId: closures.FirstOrDefault()?.Id)
        };
    }
}
