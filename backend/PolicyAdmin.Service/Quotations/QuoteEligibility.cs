using System.Globalization;
using PolicyAdmin.Service.Products;

namespace PolicyAdmin.Service.Quotations;

internal static class QuoteEligibility
{
    // Use the pricing snapshot for both quick and linked quotes. Never return a customer's birth date.
    internal static string? Describe(EligibilityFailure failure, LevelTermConfiguration limits, LevelTermRequest lives)
    {
        var second = failure is EligibilityFailure.SecondEntryAge or EligibilityFailure.SecondExpiryAge;
        var person = second ? "second" : "first";
        var birth = second ? lives.SecondBirthDate!.Value : lives.FirstBirthDate;
        if (failure is EligibilityFailure.FirstEntryAge or EligibilityFailure.SecondEntryAge &&
            birth >= lives.ProposedStartDate)
            return $"The {person} life’s date of birth must be before the proposed start date.";

        var age = LevelTermService.AgeAtLastBirthday(birth, lives.ProposedStartDate);
        var entry = limits.MinimumEntryAge == limits.MaximumEntryAge
            ? $"This product requires an entry age of {limits.MinimumEntryAge}."
            : $"This product accepts entry ages {limits.MinimumEntryAge}–{limits.MaximumEntryAge} inclusive.";
        var term = limits.MinimumTermYears == limits.MaximumTermYears
            ? $"This product requires a {limits.MinimumTermYears}-year term."
            : $"Choose a term of {limits.MinimumTermYears}–{limits.MaximumTermYears} years.";

        return failure switch
        {
            EligibilityFailure.FirstEntryAge or EligibilityFailure.SecondEntryAge =>
                $"The {person} life is aged {age} on the proposed start date. {entry}",
            EligibilityFailure.FirstExpiryAge or EligibilityFailure.SecondExpiryAge =>
                $"The {person} life would be aged {age + (long)lives.TermYears} at expiry. " +
                $"The maximum expiry age is {limits.MaximumExpiryAge}.",
            EligibilityFailure.Term => $"You entered a {lives.TermYears}-year term. {term}",
            EligibilityFailure.Cover => Cover("life", limits.MinimumCoverGbp, limits.MaximumCoverGbp),
            EligibilityFailure.CriticalIllness when lives.CriticalIllness is BenefitCode.CriticalIllnessAccelerated
                && !limits.AllowAccelerated => "Accelerated critical illness cover is unavailable for this product.",
            EligibilityFailure.CriticalIllness when lives.CriticalIllness is BenefitCode.CriticalIllnessAdditional
                && !limits.AllowAdditional => "Additional critical illness cover is unavailable for this product.",
            EligibilityFailure.CriticalIllness when lives.CriticalIllness is not null &&
                limits.MinimumCriticalIllnessGbp is decimal min && limits.MaximumCriticalIllnessGbp is decimal max =>
                Cover("critical illness", min, max),
            _ => null
        };
    }

    private static string Cover(string type, decimal min, decimal max)
    {
        var uk = CultureInfo.GetCultureInfo("en-GB");
        string Pounds(decimal amount) => amount.ToString("£#,##0.##", uk);
        return min == max ? $"This product requires {Pounds(min)} of {type} cover."
            : $"Choose {type} cover between {Pounds(min)} and {Pounds(max)}.";
    }
}
