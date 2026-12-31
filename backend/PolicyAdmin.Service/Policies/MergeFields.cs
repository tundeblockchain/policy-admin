using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Policies;

internal static class MergeFields
{
    public const string Duplicate = "duplicate", Survivor = "survivor";

    internal static Dictionary<string, string> Choices(MergeRow row) =>
        row.SelectedFields.ToDictionary(field => field, field => row.DuplicateFields.Contains(field) ? Duplicate : Survivor);

    internal static bool Valid(string[] fields, Dictionary<string, string> choices) =>
        fields.Length == choices.Count && fields.All(field =>
            choices.TryGetValue(field, out var source) && source is Survivor or Duplicate);

    internal static string[] Differences(CustomerRecord survivor, CustomerRecord duplicate)
    {
        var fields = new List<string>();
        void Compare<T>(string field, T left, T right)
        {
            if (!EqualityComparer<T>.Default.Equals(left, right))
                fields.Add(field);
        }

        var (a, work, contact) = survivor.Details;
        var (b, otherWork, otherContact) = duplicate.Details;
        Compare("personal.title", a.Title, b.Title);
        Compare("personal.givenNames", a.GivenNames, b.GivenNames);
        Compare("personal.surname", a.Surname, b.Surname);
        Compare("personal.dateOfBirth", a.DateOfBirth, b.DateOfBirth);
        Compare("personal.nationality", a.Nationality, b.Nationality);
        Compare("personal.countryOfBirth", a.CountryOfBirth, b.CountryOfBirth);
        Compare("personal.countryOfResidence", a.CountryOfResidence, b.CountryOfResidence);
        Compare("employment.occupation", work.Occupation, otherWork.Occupation);
        Compare("employment.status", work.Status, otherWork.Status);
        Compare("employment.employer", work.Employer, otherWork.Employer);
        Compare("contact.email", contact.Email, otherContact.Email);
        Compare("contact.mobile", contact.Mobile, otherContact.Mobile);
        Compare("contact.telephone", contact.Telephone, otherContact.Telephone);
        Compare("contact.preferredMethod", contact.PreferredMethod, otherContact.PreferredMethod);
        Compare("contact.marketingEmail", contact.MarketingEmail, otherContact.MarketingEmail);
        Compare("contact.marketingSms", contact.MarketingSms, otherContact.MarketingSms);
        Compare("contact.marketingPhone", contact.MarketingPhone, otherContact.MarketingPhone);
        Compare("contact.marketingPost", contact.MarketingPost, otherContact.MarketingPost);

        foreach (var use in Enum.GetValues<AddressUse>())
        {
            if (!Timeline(survivor, use).SequenceEqual(Timeline(duplicate, use)))
                fields.Add($"addresses.{use}");
        }
        return fields.ToArray();
    }

    private static IEnumerable<CustomerAddress> Timeline(CustomerRecord record, AddressUse use) =>
        record.Addresses.Where(row => row.Use == use).OrderBy(row => row.EffectiveFrom)
            .Select(row => row with { CustomerReference = string.Empty });
}
