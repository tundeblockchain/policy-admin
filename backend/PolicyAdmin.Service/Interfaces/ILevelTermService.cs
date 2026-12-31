using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Interfaces;

public interface ILevelTermService
{
    LevelTermVersion? SelectProductVersion(IEnumerable<LevelTermVersion> versions,
        DateOnly proposedStartDate, VersionUse use, LevelTermVersion? retainedVersion = null);

    (EligibilityFailure? Failure, LevelTermBenefits? Benefits) EvaluateEligibility(
        LevelTermConfiguration configuration, LevelTermRequest request);
}
