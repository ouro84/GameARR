using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Qualities
{
    [TestFixture]
    public class QualityProfileRankIntegrationFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IQualityProfileRepository>(Mocker.Resolve<QualityProfileRepository>());
            Mocker.SetConstant<IQualityProfileRankRepository>(Mocker.Resolve<QualityProfileRankRepository>());
            Mocker.SetConstant<IQualityProfileRankService>(Mocker.Resolve<QualityProfileRankService>());
            Mocker.SetConstant<IQualityProfileService>(Mocker.Resolve<QualityProfileService>());
        }

        [Test]
        public void quality_sort_orders_history_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var gameA = AddGame("a", profileA.Id);
            var gameB = AddGame("b", profileB.Id);

            var contentA = AddContent(gameA.Id, 1, 1);
            var contentB1 = AddContent(gameB.Id, 1, 1);
            var contentB2 = AddContent(gameB.Id, 1, 2);

            Mocker.SetConstant<IHistoryRepository>(Mocker.Resolve<HistoryRepository>());

            InsertHistory(gameA.Id, contentA.Id, Quality.HDTV720p);
            InsertHistory(gameB.Id, contentB1.Id, Quality.HDTV720p);
            InsertHistory(gameB.Id, contentB2.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<ContentHistory>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<IHistoryRepository>().GetPaged(spec, null, null);

            var rows = result.Records
                .Select(r => (gameId: r.GameId, qualityId: r.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((gameB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((gameA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((gameB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_blocklist_across_two_profiles_by_normalized_score()
        {
            var profileA = AddProfile("A", Quality.HDTV720p, Quality.SDTV, Quality.HDTV720p);
            var profileB = AddProfile("B", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);

            var gameA = AddGame("a", profileA.Id);
            var gameB = AddGame("b", profileB.Id);

            InsertBlocklist(gameA.Id, Quality.HDTV720p);
            InsertBlocklist(gameB.Id, Quality.HDTV720p);
            InsertBlocklist(gameB.Id, Quality.Bluray1080p);

            var spec = new PagingSpec<Blocklist>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<BlocklistRepository>().GetPaged(spec);

            var rows = result.Records
                .Select(b => (gameId: b.GameId, qualityId: b.Quality.Quality.Id))
                .ToList();

            rows.Should().HaveCount(3);
            rows[0].Should().Be((gameB.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((gameA.Id, Quality.HDTV720p.Id));
            rows.Skip(1).Should().Contain((gameB.Id, Quality.Bluray1080p.Id));
        }

        [Test]
        public void quality_sort_orders_cutoff_unmet_by_normalized_score()
        {
            var profile = AddProfile("A", Quality.Bluray1080p, Quality.SDTV, Quality.HDTV720p, Quality.WEBDL1080p, Quality.Bluray1080p);
            var game = AddGame("a", profile.Id);

            var sdFile = InsertContentFile(Quality.SDTV);
            var hdFile = InsertContentFile(Quality.HDTV720p);
            var webFile = InsertContentFile(Quality.WEBDL1080p);

            AddContent(game.Id, 1, 1, sdFile.Id);
            AddContent(game.Id, 1, 2, hdFile.Id);
            AddContent(game.Id, 1, 3, webFile.Id);

            var qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
            {
                new(profile.Id, new[] { Quality.SDTV.Id, Quality.HDTV720p.Id, Quality.WEBDL1080p.Id })
            };

            var spec = new PagingSpec<Content>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "quality",
                SortDirection = SortDirection.Ascending
            };

            var result = Mocker.Resolve<ContentRepository>().ContentsWhereCutoffUnmet(spec, qualitiesBelowCutoff);

            result.Records.Select(e => e.ContentFileId)
                  .Should().Equal(sdFile.Id, hdFile.Id, webFile.Id);
        }

        private QualityProfile AddProfile(string name, Quality cutoff, params Quality[] qualities)
        {
            var profile = new QualityProfile
            {
                Name = name,
                Cutoff = cutoff.Id,
                Items = qualities.Select(q => new QualityProfileQualityItem { Quality = q, Allowed = true }).ToList()
            };

            Mocker.Resolve<IQualityProfileService>().Add(profile);

            return profile;
        }

        private Game AddGame(string slug, int profileId)
        {
            var game = new Game
            {
                Title = slug,
                CleanTitle = slug,
                SortTitle = slug,
                TitleSlug = slug,
                Path = $"/games/{slug}",
                IgdbId = RandomNumber,
                QualityProfileId = profileId
            };

            game.Id = Db.Insert(game).Id;

            return game;
        }

        private Content AddContent(int gameId, int platformId, int contentNumber, int contentFileId = 0)
        {
            var content = new Content
            {
                GameId = gameId,
                PlatformId = platformId,
                ContentNumber = contentNumber,
                Title = $"Content {contentNumber}",
                ContentFileId = contentFileId,
                Monitored = true,
                ReleaseDate = DateTime.UtcNow.AddDays(-1)
            };

            content.Id = Db.Insert(content).Id;

            return content;
        }

        private ContentFile InsertContentFile(Quality quality)
        {
            return Mocker.Resolve<MediaFileRepository>().Insert(new ContentFile
            {
                RelativePath = $"file-{quality.Id}",
                Quality = new QualityModel(quality),
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertHistory(int gameId, int contentId, Quality quality)
        {
            Mocker.Resolve<IHistoryRepository>().Insert(new ContentHistory
            {
                GameId = gameId,
                ContentId = contentId,
                SourceTitle = "test",
                Date = DateTime.UtcNow,
                Quality = new QualityModel(quality),
                EventType = ContentHistoryEventType.Grabbed,
                Languages = new List<Language> { Language.English }
            });
        }

        private void InsertBlocklist(int gameId, Quality quality)
        {
            Mocker.Resolve<BlocklistRepository>().Insert(new Blocklist
            {
                GameId = gameId,
                ContentIds = new List<int>(),
                SourceTitle = "test",
                Quality = new QualityModel(quality),
                Date = DateTime.UtcNow,
                Languages = new List<Language> { Language.English }
            });
        }
    }
}
