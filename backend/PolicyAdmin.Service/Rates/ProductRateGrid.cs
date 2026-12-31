using PolicyAdmin.Repository.Models;

namespace PolicyAdmin.Service.Rates;

internal static class ProductRateGrid
{
    internal static RateGrid? CreateRateGrid(ProductVersion product, int maxRows, CancellationToken token)
    {
        HashSet<RateKey> keys = [];
        List<string> benefits = ["Life"];
        if (product.AllowAccelerated)
            benefits.Add("CriticalIllnessAccelerated");
        if (product.AllowAdditional)
            benefits.Add("CriticalIllnessAdditional");

        var lastTerm = Math.Min(product.MaximumTermYears, (long)product.MaximumExpiryAge - product.MinimumEntryAge);
        if (product.CoverBands.Length == 0 || (!product.AllowSingle && !product.AllowJointFirstDeath) ||
            lastTerm - product.MinimumTermYears + 1 > maxRows)
            return null;

        // Count both smoking statuses and unordered pairs with repetition before allocating any lives.
        const int smokingStatuses = 2;
        long remaining = maxRows;
        for (long term = product.MinimumTermYears; term <= lastTerm; term++)
        {
            token.ThrowIfCancellationRequested();
            var ageLimit = Math.Min(product.MaximumEntryAge, product.MaximumExpiryAge - term);
            var lives = (ageLimit - product.MinimumEntryAge + 1) * smokingStatuses;
            if (lives <= 0 || lives > remaining)
                return null;
            var combinations = (product.AllowSingle ? lives : 0) +
                (product.AllowJointFirstDeath ? lives * (lives + 1) / 2 : 0);
            if (combinations > remaining / benefits.Count / product.CoverBands.Length)
                return null;
            remaining -= combinations * benefits.Count * product.CoverBands.Length;
        }

        for (long term = product.MinimumTermYears; term <= lastTerm; term++)
        {
            var maximumAge = Math.Min(product.MaximumEntryAge, product.MaximumExpiryAge - term);
            var lives = EligibleLives(product.MinimumEntryAge, maximumAge).ToArray();
            foreach (var benefit in benefits)
            foreach (var band in product.CoverBands)
            for (var first = 0; first < lives.Length; first++)
            {
                token.ThrowIfCancellationRequested();
                if (product.AllowSingle)
                    keys.Add(new(lives[first], null, (int)term, benefit, band));
                if (keys.Count > maxRows)
                    return null;

                if (!product.AllowJointFirstDeath)
                    continue;

                for (var second = first; second < lives.Length; second++)
                {
                    keys.Add(new(lives[first], lives[second], (int)term, benefit, band));
                    if (keys.Count > maxRows)
                        return null;
                }
            }
        }
        return new(product.ProductVersionId, keys, new HashSet<Guid>(), product.RatePrecision, product.AllowZeroRates);
    }

    private static IEnumerable<RateLife> EligibleLives(int minimumAge, long maximumAge)
    {
        for (long age = minimumAge; age <= maximumAge; age++)
        {
            yield return new((int)age, false);
            yield return new((int)age, true);
        }
    }
}
