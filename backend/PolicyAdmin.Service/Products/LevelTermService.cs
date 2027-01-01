using PolicyAdmin.Service.Interfaces;
using PolicyAdmin.Service.Policies;

namespace PolicyAdmin.Service.Products;

public sealed class LevelTermService : ILevelTermService
{
    // The caller supplies the server-held snapshot and determines quote validity.
    public LevelTermVersion? SelectProductVersion(IEnumerable<LevelTermVersion> versions,
        DateOnly proposedStartDate, VersionUse use, LevelTermVersion? retainedVersion = null)
    {
        if (use is VersionUse.IssuedPolicy or VersionUse.UnchangedValidQuote)
            return retainedVersion;
        if (use != VersionUse.NewOrRecalculated)
            return null;

        LevelTermVersion? selected = null;
        foreach (var version in versions)
        {
            if (!version.IsPublished || version.EffectiveFrom > proposedStartDate ||
                version.EffectiveTo <= proposedStartDate)
                continue;
            if (selected != null || version.ProductVersionId == Guid.Empty || !version.Configuration.IsValid())
                return null;
            selected = version;
        }
        return selected;
    }

    public (EligibilityFailure? Failure, LevelTermBenefits? Benefits) EvaluateEligibility(
        LevelTermConfiguration configuration, LevelTermRequest request)
    {
        if (!configuration.IsValid())
            return (EligibilityFailure.Configuration, null);

        var allowed = request.Basis switch
        {
            CoverBasis.Single => configuration.AllowSingle && request.SecondBirthDate == null,
            CoverBasis.JointFirstDeath => configuration.AllowJointFirstDeath && request.SecondBirthDate != null,
            _ => false
        };
        if (!allowed)
            return (EligibilityFailure.Lives, null);
        if (request.TermYears < configuration.MinimumTermYears || request.TermYears > configuration.MaximumTermYears)
            return (EligibilityFailure.Term, null);

        var failure = CheckLife(request.FirstBirthDate, request, configuration, first: true);
        if (failure == null && request.SecondBirthDate is DateOnly secondBirthDate)
            failure = CheckLife(secondBirthDate, request, configuration, first: false);
        if (failure != null)
            return (failure, null);

        if (!GbpPrecision.IsRepresentable(request.LifeCoverGbp))
            return (EligibilityFailure.Precision, null);
        if (request.LifeCoverGbp < configuration.MinimumCoverGbp || request.LifeCoverGbp > configuration.MaximumCoverGbp)
            return (EligibilityFailure.Cover, null);

        var supported = request.CriticalIllness switch
        {
            null => true,
            BenefitCode.CriticalIllnessAccelerated => configuration.AllowAccelerated,
            BenefitCode.CriticalIllnessAdditional => configuration.AllowAdditional,
            _ => false
        };
        if (!supported || (request.CriticalIllness is null) != (request.CriticalIllnessGbp is null))
            return (EligibilityFailure.CriticalIllness, null);
        if (request.CriticalIllnessGbp is decimal amount && !GbpPrecision.IsRepresentable(amount))
            return (EligibilityFailure.Precision, null);
        if (request.CriticalIllnessGbp is decimal cover &&
            (configuration.MinimumCriticalIllnessGbp is not decimal minimum ||
             configuration.MaximumCriticalIllnessGbp is not decimal maximum || cover < minimum || cover > maximum))
            return (EligibilityFailure.CriticalIllness, null);

        return (null, new LevelTermBenefits(request.Basis, request.CriticalIllness));
    }

    internal static int AgeAtLastBirthday(DateOnly birthDate, DateOnly start)
    {
        var age = start.Year - birthDate.Year;
        if (birthDate.AddYears(age) > start)
            age--;
        return age;
    }

    private static EligibilityFailure? CheckLife(DateOnly birthDate, LevelTermRequest request,
        LevelTermConfiguration configuration, bool first)
    {
        var age = AgeAtLastBirthday(birthDate, request.ProposedStartDate);
        if (age < configuration.MinimumEntryAge || age > configuration.MaximumEntryAge)
            return first ? EligibilityFailure.FirstEntryAge : EligibilityFailure.SecondEntryAge;
        if (request.TermYears > configuration.MaximumExpiryAge - age)
            return first ? EligibilityFailure.FirstExpiryAge : EligibilityFailure.SecondExpiryAge;
        return null;
    }
}
