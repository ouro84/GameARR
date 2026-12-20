using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.ContentRepositoryTests
{
    [TestFixture]
    public class ContentsWhereCutoffUnmetFixture : DbTest<ContentRepository, Content>
    {
        private Game _monitoredGame;
        private Game _unmonitoredGame;
        private PagingSpec<Content> _pagingSpec;
        private List<QualitiesBelowCutoff> _qualitiesBelowCutoff;
        private List<Content> _unreleasedContents;

        [SetUp]
        public void Setup()
        {
            var profile = new QualityProfile
            {
                Id = 1,
                Cutoff = Quality.WEBDL480p.Id,
                Items = new List<QualityProfileQualityItem>
                {
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.SDTV },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.WEBDL480p },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.RAWHD }
                }
            };

            _monitoredGame = Builder<Game>.CreateNew()
                                              .With(s => s.TvRageId = RandomNumber)
                                              .With(s => s.Runtime = 30)
                                              .With(s => s.Monitored = true)
                                              .With(s => s.TitleSlug = "Title3")
                                              .With(s => s.QualityProfileId = profile.Id)
                                              .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                              .BuildNew();

            _unmonitoredGame = Builder<Game>.CreateNew()
                                                .With(s => s.TvdbId = RandomNumber)
                                                .With(s => s.Runtime = 30)
                                                .With(s => s.Monitored = false)
                                                .With(s => s.TitleSlug = "Title2")
                                                .With(s => s.QualityProfileId = profile.Id)
                                                .With(s => s.Tags = new HashSet<int> { 30 })
                                                .BuildNew();

            _monitoredGame.Id = Db.Insert(_monitoredGame).Id;
            _unmonitoredGame.Id = Db.Insert(_unmonitoredGame).Id;

            _pagingSpec = new PagingSpec<Content>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "ReleaseDate",
                                  SortDirection = SortDirection.Ascending
                              };

            _qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
                                    {
                                        new QualitiesBelowCutoff(profile.Id, new[] { Quality.SDTV.Id })
                                    };

            var qualityMetLanguageUnmet = new EpisodeFile { RelativePath = "a", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.English } };
            var qualityMetLanguageMet = new EpisodeFile { RelativePath = "b", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.Spanish } };
            var qualityMetLanguageExceed = new EpisodeFile { RelativePath = "c", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.French } };
            var qualityUnmetLanguageUnmet = new EpisodeFile { RelativePath = "d", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.English } };
            var qualityUnmetLanguageMet = new EpisodeFile { RelativePath = "e", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.Spanish } };
            var qualityUnmetLanguageExceed = new EpisodeFile { RelativePath = "f", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.French } };
            var qualityRawHDLanguageUnmet = new EpisodeFile { RelativePath = "g", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.English } };
            var qualityRawHDLanguageMet = new EpisodeFile { RelativePath = "h", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.Spanish } };
            var qualityRawHDLanguageExceed = new EpisodeFile { RelativePath = "i", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.French } };

            var fileRepository = Mocker.Resolve<MediaFileRepository>();

            qualityMetLanguageUnmet = fileRepository.Insert(qualityMetLanguageUnmet);
            qualityMetLanguageMet = fileRepository.Insert(qualityMetLanguageMet);
            qualityMetLanguageExceed = fileRepository.Insert(qualityMetLanguageExceed);
            qualityUnmetLanguageUnmet = fileRepository.Insert(qualityUnmetLanguageUnmet);
            qualityUnmetLanguageMet = fileRepository.Insert(qualityUnmetLanguageMet);
            qualityUnmetLanguageExceed = fileRepository.Insert(qualityUnmetLanguageExceed);
            qualityRawHDLanguageUnmet = fileRepository.Insert(qualityRawHDLanguageUnmet);
            qualityRawHDLanguageMet = fileRepository.Insert(qualityRawHDLanguageMet);
            qualityRawHDLanguageExceed = fileRepository.Insert(qualityRawHDLanguageExceed);

            var monitoredGameContents = Builder<Content>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _monitoredGame.Id)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.EpisodeFileId = qualityUnmetLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.EpisodeFileId = qualityMetLanguageMet.Id)
                                           .TheNext(1)
                                           .With(e => e.EpisodeFileId = qualityRawHDLanguageExceed.Id)
                                           .TheLast(1)
                                           .With(e => e.PlatformId = 0)
                                           .Build();

            var unmonitoredGameContents = Builder<Content>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _unmonitoredGame.Id)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.EpisodeFileId = qualityRawHDLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.EpisodeFileId = qualityMetLanguageMet.Id)
                                           .TheLast(1)
                                           .With(e => e.PlatformId = 0)
                                           .Build();

            _unreleasedContents             = Builder<Content>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.GameId = _monitoredGame.Id)
                                           .With(e => e.ReleaseDate = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.EpisodeFileId = qualityUnmetLanguageUnmet.Id)
                                           .Build()
                                           .ToList();

            Db.InsertMany(monitoredGameContents);
            Db.InsertMany(unmonitoredGameContents);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Game.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Game.Monitored == false);
        }

        [Test]
        public void should_include_contents_where_cutoff_has_not_be_met()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.EpisodeFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_only_contain_monitored_contents()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Monitored);
        }

        [Test]
        public void should_only_contain_content_with_monitored_game()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Game.Monitored);
        }

        [Test]
        public void should_contain_unreleased_contents_if_file_does_not_meet_cutoff()
        {
            Db.InsertMany(_unreleasedContents);

            GivenMonitoredFilterExpression();

            var spec = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(2);
            spec.Records.Should().OnlyContain(e => e.Game.Monitored);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_game_tags()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int> { 10 });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.GameId == _monitoredGame.Id);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_quality()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, null, new List<int> { Quality.SDTV.Id });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.EpisodeFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_ignore_empty_filter_arrays()
        {
            GivenMonitoredFilterExpression();

            var withEmpty = Subject.ContentsWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int>(), new List<int>());

            var freshSpec = new PagingSpec<Content>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "ReleaseDate",
                SortDirection = SortDirection.Ascending
            };
            freshSpec.FilterExpressions.Add(e => e.Monitored == true && e.Game.Monitored == true);
            var withNull = Subject.ContentsWhereCutoffUnmet(freshSpec, _qualitiesBelowCutoff, false, null, null);

            withEmpty.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
