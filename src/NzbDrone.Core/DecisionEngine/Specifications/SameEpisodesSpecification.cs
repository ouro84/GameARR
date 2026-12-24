using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameEpisodesSpecification
    {
        private readonly IContentService _episodeService;

        public SameEpisodesSpecification(IContentService episodeService)
        {
            _episodeService = episodeService;
        }

        public bool IsSatisfiedBy(List<Content> episodes)
        {
            var episodeIds = episodes.SelectList(e => e.Id);
            var contentFileIds = episodes.Where(c => c.ContentFileId != 0).Select(c => c.ContentFileId).Distinct();

            foreach (var contentFileId in contentFileIds)
            {
                var episodesInFile = _episodeService.GetContentsByFileId(contentFileId);

                if (episodesInFile.Select(e => e.Id).Except(episodeIds).Any())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
