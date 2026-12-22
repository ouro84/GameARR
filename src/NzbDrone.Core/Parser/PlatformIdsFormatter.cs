using System.Collections.Generic;
using System.Linq;

namespace NzbDrone.Core.Parser
{
    public static class PlatformIdsFormatter
    {
        public static string Format(IEnumerable<int> platformIds, string numberFormat = "0")
        {
            var distinctPlatformIds = platformIds.Distinct().Order().ToList();

            if (distinctPlatformIds.Count == 1)
            {
                return $"Port {distinctPlatformIds[0].ToString(numberFormat)}";
            }

            if (distinctPlatformIds.Last() - distinctPlatformIds.First() + 1 == distinctPlatformIds.Count)
            {
                return $"Ports {distinctPlatformIds.First().ToString(numberFormat)}-{distinctPlatformIds.Last().ToString(numberFormat)}";
            }

            return $"Ports {string.Join(", ", distinctPlatformIds.Select(p => p.ToString(numberFormat)))}";
        }
    }
}
