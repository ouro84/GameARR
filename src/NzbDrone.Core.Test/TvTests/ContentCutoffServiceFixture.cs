using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class ContentCutoffServiceFixture : CoreTest<ContentCutoffService>
    {
        private List<int> _contentFileIds;

        [SetUp]
        public void Setup()
        {
            _contentFileIds = null;

            Mocker.SetConstant<IUpgradableSpecification>(Mocker.Resolve<UpgradableSpecification>());

            var noUpgrade = PreferenceProfileTestHelpers.GetPlatform(2);
            noUpgrade.PreferenceProfile.UpgradeAllowed = false;

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.All())
                  .Returns(new List<Platform> { PreferenceProfileTestHelpers.GetPlatform(1), noUpgrade });

            Mocker.GetMock<IContentRepository>()
                  .Setup(s => s.ContentsWhereCutoffUnmet(It.IsAny<PagingSpec<Content>>(), It.IsAny<List<int>>(), null, null))
                  .Callback<PagingSpec<Content>, List<int>, HashSet<int>, List<int>>((_, ids, _, _) => _contentFileIds = ids)
                  .Returns<PagingSpec<Content>, List<int>, HashSet<int>, List<int>>((spec, _, _, _) => spec);
        }

        private void GivenFiles(params (int Id, int PlatformId, ReleaseCriteria Criteria)[] files)
        {
            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetCriteriaOfFiles())
                  .Returns(files.Select(f => new ContentFile { Id = f.Id, PlatformId = f.PlatformId, Criteria = f.Criteria }).ToList());
        }

        [Test]
        public void should_list_the_files_that_are_not_the_best_of_the_profile_of_their_platform()
        {
            GivenFiles((1, 1, PreferenceProfileTestHelpers.GetCriteria(Language.French)),
                       (2, 1, PreferenceProfileTestHelpers.GetCriteria(Language.English)),
                       (3, 1, PreferenceProfileTestHelpers.GetCriteria()),
                       (4, 2, PreferenceProfileTestHelpers.GetCriteria(Language.English)));

            Subject.ContentsWhereCutoffUnmet(new PagingSpec<Content>());

            _contentFileIds.Should().Equal(2, 3);
        }

        [Test]
        public void should_list_nothing_when_every_file_is_the_best()
        {
            GivenFiles((1, 1, PreferenceProfileTestHelpers.GetCriteria(Language.French)));

            Subject.ContentsWhereCutoffUnmet(new PagingSpec<Content>()).Records.Should().BeEmpty();

            _contentFileIds.Should().BeNull();
        }
    }
}
