using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Test.Profiles.Preferences
{
    public static class PreferenceProfileTestHelpers
    {
        // The languages are enough to rank two releases. French is the best, English and Spanish follow, German is refused.
        public static Platform GetPlatform(int id = 1)
        {
            return new Platform
            {
                Id = id,
                Key = "ps2",
                Name = "PlayStation 2",
                PreferenceProfile = new PreferenceProfile
                {
                    Languages =
                    [
                        new() { Value = Language.French, Allowed = true },
                        new() { Value = Language.English, Allowed = true },
                        new() { Value = Language.Spanish, Allowed = true },
                        new() { Value = Language.German, Allowed = false }
                    ],
                    UpgradeAllowed = true
                }
            };
        }

        public static ReleaseCriteria GetCriteria(params Language[] languages)
        {
            return new ReleaseCriteria { Languages = languages.ToList() };
        }
    }
}
