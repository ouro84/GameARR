using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetContentsFixture : TestBase<ParsingService>
    {
        private Game _game;
        private List<Content> _contents;
        private ParsedContentInfo _parsedContentInfo;
        private SingleEpisodeSearchCriteria _singleContentSearchCriteria;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>.CreateNew()
                .With(s => s.Title = "30 Stone")
                .With(s => s.CleanTitle = "stone")
                .Build();

            _contents = Builder<Content>.CreateListOfSize(1)
                                        .All()
                                        .Build()
                                        .ToList();

            _parsedContentInfo = new ParsedContentInfo
            {
                GameTitle = _game.Title,
                PlatformIds = [1],
                ContentNumbers = [1],
                Languages = [Language.English]
            };

            _singleContentSearchCriteria = new SingleEpisodeSearchCriteria
            {
                Series = _game,
                EpisodeNumber = _contents.First().ContentNumber,
                SeasonNumber = _contents.First().PlatformId,
                Episodes = _contents
            };

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Game> { _game });

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(It.IsAny<int>()))
                  .Returns(new List<Content>());
        }

        private void GivenFullPort()
        {
            _parsedContentInfo.FullPort = true;
            _parsedContentInfo.ContentNumbers = Array.Empty<int>();
        }

        private void GivenGameContents(params List<Content>[] contents)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentByGame(_game.Id))
                  .Returns(contents.SelectMany(e => e).ToList());
        }

        private List<Content> GivenPortContents(int platformId, int count)
        {
            return Builder<Content>.CreateListOfSize(count)
                                   .All()
                                   .With(e => e.PlatformId = platformId)
                                   .TheFirst(count)
                                   .With((e, i) => e.Id = (platformId * 100) + i)
                                   .Build()
                                   .ToList();
        }

        [Test]
        public void should_find_content()
        {
            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_match_content_with_search_criteria()
        {
            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId, _singleContentSearchCriteria);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_fallback_to_findContent_when_search_criteria_match_fails()
        {
            _contents.First().ContentNumber = 10;

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId, _singleContentSearchCriteria);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Once());
        }

        [Test]
        public void should_not_use_tvdb_port_when_not_a_scene_source()
        {
            const int tvdbPlatformId = 5;

            Subject.GetContents(_parsedContentInfo, _game, false, null);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(_game.Id, tvdbPlatformId, _parsedContentInfo.ContentNumbers.First()), Times.Never());

            Mocker.GetMock<IContentService>()
                .Verify(v => v.FindContent(_game.Id, _parsedContentInfo.PlatformIds.First(), _parsedContentInfo.ContentNumbers.First()), Times.Once());
        }

        [Test]
        public void should_lookup_full_port_by_platform_id()
        {
            GivenFullPort();

            Mocker.GetMock<IContentService>()
                .Setup(s => s.GetContentsByPort(_game.Id, _parsedContentInfo.PlatformIds.First()))
                .Returns(_contents);

            Subject.GetContents(_parsedContentInfo, _game, true, null);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()), Times.Once);
        }

        [Test]
        public void should_lookup_every_port_in_a_multi_port_pack()
        {
            GivenFullPort();
            _parsedContentInfo.PlatformIds = [1, 2, 3];

            GivenGameContents(GivenPortContents(1, 2), GivenPortContents(2, 3), GivenPortContents(3, 1), GivenPortContents(4, 2));

            var result = Subject.GetContents(_parsedContentInfo, _game, true, null);

            result.Select(e => e.PlatformId).Should().Equal(1, 1, 2, 2, 2, 3);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentByGame(_game.Id), Times.Once);

            Mocker.GetMock<IContentService>()
                .Verify(v => v.GetContentsByPort(It.IsAny<int>(), It.IsAny<int>()), Times.Never);
        }

        [Test]
        public void should_skip_ports_missing_from_the_game_in_a_multi_port_pack()
        {
            GivenFullPort();
            _parsedContentInfo.PlatformIds = [1, 2];

            GivenGameContents(GivenPortContents(1, 2));

            var result = Subject.GetContents(_parsedContentInfo, _game, true, null);

            result.Should().HaveCount(2);
        }

        [Test]
        public void should_return_contents_of_every_port_of_a_multi_port_pack_if_not_scene_source()
        {
            GivenFullPort();
            _parsedContentInfo.PlatformIds = [1, 2];

            GivenGameContents(GivenPortContents(1, 2), GivenPortContents(2, 2));

            var result = Subject.GetContents(_parsedContentInfo, _game, false, null);

            result.Select(e => e.PlatformId).Should().Equal(1, 1, 2, 2);
        }

        [Test]
        public void should_look_up_content_zero_by_its_number()
        {
            _parsedContentInfo.PlatformIds = [1];
            _parsedContentInfo.ContentNumbers = new int[] { 0 };
            _parsedContentInfo.ReleaseTitle = "Series.Title.S01E00.Episode.Title.1080p.AMZN.WEB-DL.DDP5.1.H264-TEPES";

            Subject.Map(_parsedContentInfo, _game.TvdbId, _game.TvRageId, _game.ImdbId, _game.TmdbId);

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.FindContent(_game.TvdbId, _parsedContentInfo.PlatformIds.First(), _parsedContentInfo.ContentNumbers.First()), Times.Once());
        }
    }
}
