using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class SameContentsSpecification
    {
        private readonly IContentService _contentService;

        public SameContentsSpecification(IContentService contentService)
        {
            _contentService = contentService;
        }

        public bool IsSatisfiedBy(List<Content> contents)
        {
            var contentIds = contents.SelectList(e => e.Id);
            var contentFileIds = contents.Where(c => c.ContentFileId != 0).Select(c => c.ContentFileId).Distinct();

            foreach (var contentFileId in contentFileIds)
            {
                var contentsInFile = _contentService.GetContentsByFileId(contentFileId);

                if (contentsInFile.Select(e => e.Id).Except(contentIds).Any())
                {
                    return false;
                }
            }

            return true;
        }
    }
}
