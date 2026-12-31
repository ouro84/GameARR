using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Download.Pending
{
    [TestFixture]
    public class PendingReleaseRepositoryFixture : DbTest<PendingReleaseRepository, PendingRelease>
    {
        [SetUp]
        public void Setup()
        {
            var releases = Builder<PendingRelease>.CreateListOfSize(3)
                .All()
                .With(r => r.Id = 0)
                .With(r => r.GameId = 7)
                .With(r => r.ParsedContentInfo = new ParsedContentInfo())
                .With(r => r.Release = new ReleaseInfo())
                .TheLast(1)
                .With(r => r.GameId = 8)
                .BuildListOfNew();

            Db.InsertMany(releases);
        }

        [Test]
        public void should_get_pending_releases_by_game_id()
        {
            Subject.AllByGameId(7).Should().HaveCount(2).And.OnlyContain(r => r.GameId == 7);
        }

        [Test]
        public void should_round_trip_parsed_content_info()
        {
            var release = Builder<PendingRelease>.CreateNew()
                .With(r => r.Id = 0)
                .With(r => r.ParsedContentInfo = new ParsedContentInfo
                {
                    ReleaseTitle = "[PS2] Resident Evil 4 [EU-MULTI] ISO",
                    GameTitle = "Resident Evil 4",
                    PlatformKey = "ps2",
                    Criteria = new ReleaseCriteria
                    {
                        Languages = [Language.French],
                        IsMultiLanguage = true,
                        Regions = [Region.Europe],
                        Formats = ["ISO"],
                        IsVerifiedDump = true
                    },
                    Version = "1.02",
                    Contents = [ContentType.BaseGame, ContentType.Update],
                    HasMultipleGames = true,
                    IsRecomp = true,
                    IsMacOrLinux = true,
                    Quality = new QualityModel(Quality.Bluray1080p)
                })
                .With(r => r.Release = new ReleaseInfo())
                .With(r => r.AdditionalInfo = new PendingReleaseAdditionalInfo
                {
                    GameMatchType = GameMatchType.Alias,
                    ReleaseSource = ReleaseSourceType.Rss
                })
                .Build();

            Subject.Insert(release);

            var stored = Subject.Get(release.Id);

            stored.ParsedContentInfo.Should().BeEquivalentTo(release.ParsedContentInfo);
            stored.AdditionalInfo.Should().BeEquivalentTo(release.AdditionalInfo);
        }

        [Test]
        public void should_delete_pending_releases_by_game_id()
        {
            Subject.DeleteByGameIds(new List<int> { 7 });

            Subject.All().Should().ContainSingle().Which.GameId.Should().Be(8);
        }
    }
}
