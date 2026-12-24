using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ContentImport.Manual
{
    [TestFixture]
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private Game _game;
        private string _path;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(s => s.Path = @"C:\TV\Game Title".AsOsAgnostic())
                .With(s => s.OriginalLanguage = Language.English)
                .Build();

            _path = @"C:\Downloads\Game.Title.S01-S03\Game.Title.E05.mkv".AsOsAgnostic();

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.GetGame(_game.Id))
                  .Returns(_game);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Content> { new Content { Id = 1, PlatformId = 2, ContentNumber = 5 } });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalContent, DownloadClientItem>((l, d) => l);
        }

        private void GivenRejections(params ImportRejection[] rejections)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalContent>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalContent, DownloadClientItem>((l, d) => new ImportDecision(l, rejections));
        }

        private ManualImportItem Reprocess()
        {
            return Subject.ReprocessItem(_path, null, _game.Id, 2, new List<int> { 1 }, null, new QualityModel(), null, 0, ReleaseType.MultiPort);
        }

        [Test]
        public void should_drop_multi_port_rejection_when_contents_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiPort, "Unable to determine season"));

            Reprocess().Rejections.Should().BeEmpty();
        }

        [Test]
        public void should_keep_other_rejections_when_contents_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiPort, "Unable to determine season"),
                            new ImportRejection(ImportRejectionReason.Sample, "Sample"));

            Reprocess().Rejections.Select(r => r.Reason).Should().Equal(ImportRejectionReason.Sample);
        }
    }
}
