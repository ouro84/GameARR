using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Profiles.Preferences;

// The only place that weighs release criteria against a Preference Profile.
// The greater of two criteria is the one the profile prefers.
public class ReleaseCriteriaComparer : IComparer<ReleaseCriteria>
{
    private const int MultiLanguageRank = 1;

    private readonly List<Language> _languages;
    private readonly List<Region> _regions;
    private readonly List<string> _formats;
    private readonly bool _preferVerifiedDump;

    public ReleaseCriteriaComparer(PreferenceProfile profile)
    {
        _languages = GetAllowed(profile.Languages);
        _regions = GetAllowed(profile.Regions);
        _formats = GetAllowed(profile.Formats);
        _preferVerifiedDump = profile.PreferVerifiedDump;
    }

    // Unknown criteria (null) come below any known criteria
    public int Compare(ReleaseCriteria x, ReleaseCriteria y)
    {
        if (x == null || y == null)
        {
            return (x != null).CompareTo(y != null);
        }

        return GetRanks(x).Zip(GetRanks(y), (rankX, rankY) => rankY.CompareTo(rankX)).FirstOrDefault(c => c != 0);
    }

    // No other release can be better
    public bool IsBest(ReleaseCriteria criteria)
    {
        return criteria != null && GetRanks(criteria).All(r => r == 0);
    }

    // Good enough to stop looking for a replacement: the first language, or MULTI, and nothing that the profile refuses.
    // The other criteria only choose between the releases of a first download.
    public bool MeetsCutoff(ReleaseCriteria criteria)
    {
        return criteria != null &&
               GetLanguageRank(criteria) <= MultiLanguageRank &&
               GetUnwantedRegions(criteria).Count == 0 &&
               GetUnwantedFormats(criteria).Count == 0;
    }

    // The values that refuse a release: empty as soon as one named value is allowed
    public List<Language> GetUnwantedLanguages(ReleaseCriteria criteria)
    {
        return criteria.IsMultiLanguage ? [] : GetUnwanted(_languages, criteria.Languages);
    }

    public List<Region> GetUnwantedRegions(ReleaseCriteria criteria)
    {
        return GetUnwanted(_regions, GetKnownRegions(criteria));
    }

    public List<string> GetUnwantedFormats(ReleaseCriteria criteria)
    {
        return GetUnwanted(_formats, criteria.Formats);
    }

    // One rank per criterion, by order of importance. Zero is the best rank.
    private IEnumerable<int> GetRanks(ReleaseCriteria criteria)
    {
        yield return GetLanguageRank(criteria);
        yield return GetRank(_regions, GetKnownRegions(criteria));
        yield return GetRank(_formats, criteria.Formats);
        yield return _preferVerifiedDump && !criteria.IsVerifiedDump ? 1 : 0;
    }

    // MULTI comes between the first language of the profile and the second one
    private int GetLanguageRank(ReleaseCriteria criteria)
    {
        var rank = GetRank(_languages, criteria.Languages);

        if (rank >= MultiLanguageRank)
        {
            rank++;
        }

        return criteria.IsMultiLanguage && rank > MultiLanguageRank ? MultiLanguageRank : rank;
    }

    // The best allowed value, then no value at all, then only unwanted values
    private static int GetRank<T>(List<T> allowed, List<T> named)
    {
        return named.Select(v => allowed.IndexOf(v))
            .Where(i => i >= 0)
            .DefaultIfEmpty(named.Any() ? allowed.Count + 1 : allowed.Count)
            .Min();
    }

    private static List<T> GetUnwanted<T>(List<T> allowed, List<T> named)
    {
        return named.Any(allowed.Contains) ? [] : named;
    }

    // A region that the parser could not tell counts as no region
    private static List<Region> GetKnownRegions(ReleaseCriteria criteria)
    {
        return criteria.Regions.Where(r => r != Region.Unknown).ToList();
    }

    private static List<T> GetAllowed<T>(List<PreferenceItem<T>> items)
    {
        return items.Where(i => i.Allowed).Select(i => i.Value).ToList();
    }
}
