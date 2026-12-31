using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.Tv
{
    public interface IContentCutoffService
    {
        PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, HashSet<int> gameTags = null, List<int> quality = null);
    }

    public class ContentCutoffService : IContentCutoffService
    {
        private readonly IContentRepository _contentRepository;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly IPlatformService _platformService;
        private readonly IUpgradableSpecification _upgradableSpecification;

        public ContentCutoffService(IContentRepository contentRepository,
                                    IMediaFileRepository mediaFileRepository,
                                    IPlatformService platformService,
                                    IUpgradableSpecification upgradableSpecification)
        {
            _contentRepository = contentRepository;
            _mediaFileRepository = mediaFileRepository;
            _platformService = platformService;
            _upgradableSpecification = upgradableSpecification;
        }

        public PagingSpec<Content> ContentsWhereCutoffUnmet(PagingSpec<Content> pagingSpec, HashSet<int> gameTags = null, List<int> quality = null)
        {
            var profiles = _platformService.All().ToDictionary(p => p.Id, p => p.PreferenceProfile);

            // The profile decides in code, SQL cannot rank the criteria
            var contentFileIds = _mediaFileRepository.GetCriteriaOfFiles()
                .Where(f => profiles.TryGetValue(f.PlatformId, out var profile) && _upgradableSpecification.CutoffNotMet(profile, f.Criteria))
                .Select(f => f.Id)
                .ToList();

            if (contentFileIds.Empty())
            {
                pagingSpec.Records = new List<Content>();

                return pagingSpec;
            }

            return _contentRepository.ContentsWhereCutoffUnmet(pagingSpec, contentFileIds, gameTags, quality);
        }
    }
}
