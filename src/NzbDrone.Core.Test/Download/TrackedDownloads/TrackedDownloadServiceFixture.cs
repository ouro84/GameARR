using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.History;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.History;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Indexers.TorrentRss;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Test.Profiles.Preferences;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.Download.TrackedDownloads
{
    [TestFixture]
    public class TrackedDownloadServiceFixture : CoreTest<TrackedDownloadService>
    {
        private void GivenDownloadHistory()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([
                    new ContentHistory()
                    {
                        DownloadId = "35238",
                        SourceTitle = "[Switch] The Game [EU-MULTi] NSP",
                        GameId = 5,
                        ContentId = 4
                    }
                ]);
        }

        [Test]
        public void should_track_downloads_using_the_source_title_if_it_cannot_be_found_using_the_download_title()
        {
            GivenDownloadHistory();

            var remoteContent = new RemoteContent
            {
                Game = new Game() { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo()
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.Is<ParsedContentInfo>(i => i.PlatformKey == "switch" && i.GameTitle == "The Game"), It.IsAny<int>(), It.IsAny<IEnumerable<int>>()))
                  .Returns(remoteContent);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "The torrent release folder",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteContent.Should().NotBeNull();
            trackedDownload.RemoteContent.Game.Should().NotBeNull();
            trackedDownload.RemoteContent.Game.Id.Should().Be(5);
            trackedDownload.RemoteContent.Contents.First().Id.Should().Be(4);
            trackedDownload.RemoteContent.ParsedContentInfo.PlatformKey.Should().Be("switch");
        }

        [Test]
        public void should_set_indexer()
        {
            var contentHistory = new ContentHistory()
            {
                DownloadId = "35238",
                SourceTitle = "[Switch] The Game [EU-MULTi] NSP",
                GameId = 5,
                ContentId = 4,
                EventType = ContentHistoryEventType.Grabbed,
            };
            contentHistory.Data.Add("indexer", "MyIndexer (Prowlarr)");
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([
                    contentHistory
                ]);

            var indexerDefinition = new IndexerDefinition
            {
                Id = 1,
                Name = "MyIndexer (Prowlarr)",
                Settings = new TorrentRssIndexerSettings { MultiLanguages = new List<int> { Language.English.Id, Language.French.Id } }
            };
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.Get(indexerDefinition.Id))
                .Returns(indexerDefinition);
            Mocker.GetMock<IIndexerFactory>()
                .Setup(v => v.All())
                .Returns([indexerDefinition]);

            var remoteContent = new RemoteContent
            {
                Game = new Game() { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo()
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                .Returns(remoteContent);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "[Switch] The.Game [EU-MULTi] NSP",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteContent.Should().NotBeNull();
            trackedDownload.RemoteContent.Release.Should().NotBeNull();
            trackedDownload.RemoteContent.Release.Indexer.Should().Be("MyIndexer (Prowlarr)");
        }

        [Test]
        public void should_unmap_tracked_download_if_content_deleted()
        {
            GivenDownloadHistory();

            var remoteContent = new RemoteContent
                                {
                                    Game = new Game() { Id = 5 },
                                    Contents = [new Content { Id = 4 }],
                                    ParsedContentInfo = new ParsedContentInfo()
                                                        {
                                                            GameTitle = "The Game",
                                                            PlatformKey = "switch"
                                                        }
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(remoteContent);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                                     {
                                         Id = 1,
                                         Type = "Blackhole",
                                         Name = "Blackhole Client",
                                         Protocol = DownloadProtocol.Torrent
                                     }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(default(RemoteContent));

            Subject.Handle(new ContentInfoRefreshedEvent(remoteContent.Game, new List<Content>(), new List<Content>(), remoteContent.Contents));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteContent.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_contents()
        {
            GivenDownloadHistory();

            var remoteContent = new RemoteContent
            {
                Game = new Game() { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo()
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(default(RemoteContent));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(default(RemoteContent));

            Subject.Handle(new ContentInfoRefreshedEvent(remoteContent.Game, new List<Content>(), new List<Content>(), remoteContent.Contents));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteContent.Should().BeNull();
        }

        [Test]
        public void should_not_throw_when_processing_deleted_game()
        {
            GivenDownloadHistory();

            var remoteContent = new RemoteContent
            {
                Game = new Game() { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo()
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(default(RemoteContent));

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition()
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem()
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Id = 1,
                    Type = "Blackhole",
                    Name = "Blackhole Client",
                    Protocol = DownloadProtocol.Torrent
                }
            };

            Subject.TrackDownload(client, item);
            Subject.GetTrackedDownloads().Should().HaveCount(1);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(default(RemoteContent));

            Subject.Handle(new GameDeletedEvent([remoteContent.Game], [], true, true));

            var trackedDownloads = Subject.GetTrackedDownloads();
            trackedDownloads.Should().HaveCount(1);
            trackedDownloads.First().RemoteContent.Should().BeNull();
        }

        [Test]
        public void should_retrack_as_downloading_when_grabbed_again_after_being_imported()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    GameId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteContent = new RemoteContent
            {
                Game = new Game { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedContentInfo>(i => i.PlatformKey == "switch" && i.GameTitle == "The Game"), It.IsAny<Game>()))
                .Returns(remoteContent);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var imported = Subject.TrackDownload(client, item);
            imported.State.Should().Be(TrackedDownloadState.Imported);

            Subject.Handle(new ContentGrabbedEvent(remoteContent) { DownloadId = "35238" });

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    GameId = 5,
                    EventType = DownloadHistoryEventType.DownloadGrabbed,
                });

            var regrabbed = Subject.TrackDownload(client, item);
            regrabbed.State.Should().Be(TrackedDownloadState.Downloading);
        }

        [Test]
        public void should_track_downloads_using_the_game_id_for_already_imported_downloads()
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByDownloadId(It.Is<string>(sr => sr == "35238")))
                .Returns([]);

            Mocker.GetMock<IDownloadHistoryService>()
                .Setup(s => s.GetLatestDownloadHistoryItem(It.Is<string>(sr => sr == "35238")))
                .Returns(new DownloadHistory
                {
                    GameId = 5,
                    EventType = DownloadHistoryEventType.DownloadImported,
                });

            var remoteContent = new RemoteContent
            {
                Game = new Game { Id = 5 },
                Contents = [new Content { Id = 4 }],
                ParsedContentInfo = new ParsedContentInfo
                {
                    GameTitle = "The Game",
                    PlatformKey = "switch"
                }
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.Map(It.Is<ParsedContentInfo>(i => i.PlatformKey == "switch" && i.GameTitle == "The Game"), It.IsAny<Game>()))
                .Returns(remoteContent);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "35238",
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id,
                    Name = client.Name
                }
            };

            var trackedDownload = Subject.TrackDownload(client, item);

            trackedDownload.Should().NotBeNull();
            trackedDownload.RemoteContent.Should().NotBeNull();
            trackedDownload.RemoteContent.Game.Should().NotBeNull();
            trackedDownload.RemoteContent.Game.Id.Should().Be(5);
            trackedDownload.RemoteContent.Contents.First().Id.Should().Be(4);
            trackedDownload.RemoteContent.ParsedContentInfo.PlatformKey.Should().Be("switch");
        }

        [Test]
        public void should_stop_tracking_downloads_missing_from_their_download_client()
        {
            GivenTrackedDownload(1, "present");
            GivenTrackedDownload(1, "missing");
            GivenTrackedDownload(2, "other");

            Subject.StopTrackingMissing(1, new List<string> { "present" });

            Subject.Find("present").Should().NotBeNull();
            Subject.Find("missing").Should().BeNull();
            Subject.Find("other").Should().NotBeNull();
        }

        private void GivenTrackedDownload(int downloadClientId, string downloadId)
        {
            var client = new DownloadClientDefinition
            {
                Id = downloadClientId,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "Unparsable",
                DownloadId = downloadId,
                DownloadClientInfo = new DownloadClientItemClientInfo
                {
                    Protocol = client.Protocol,
                    Id = client.Id
                }
            };

            Subject.TrackDownload(client, item);
        }

        private void GivenTrackedDownloadForGame(Game game, List<Game> ambiguousGames = null)
        {
            GivenDownloadHistory();

            var remoteContent = new RemoteContent
                                {
                                    Game = game,
                                    AmbiguousGames = ambiguousGames ?? [],
                                    Contents = [new Content { Id = 4 }],
                                    ParsedContentInfo = new ParsedContentInfo
                                                        {
                                                            GameTitle = "The Game",
                                                            PlatformKey = "switch"
                                                        }
                                };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(remoteContent);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([]);

            var client = new DownloadClientDefinition
            {
                Id = 1,
                Protocol = DownloadProtocol.Torrent
            };

            var item = new DownloadClientItem
            {
                Title = "[Switch] The Game [EU] NSP",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo
                                     {
                                         Id = 1,
                                         Type = "Blackhole",
                                         Name = "Blackhole Client",
                                         Protocol = DownloadProtocol.Torrent
                                     }
            };

            Subject.TrackDownload(client, item);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(new RemoteContent { Contents = [] });
        }

        [Test]
        public void should_refresh_ambiguous_tracked_download_when_one_of_its_games_is_deleted()
        {
            var game = new Game { Id = 5, IgdbId = 81189 };
            var otherGame = new Game { Id = 6, IgdbId = 81190 };

            GivenTrackedDownloadForGame(null, [game, otherGame]);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(new RemoteContent { Game = game, Contents = [] });

            Subject.Handle(new GameDeletedEvent([otherGame], [], false, false));

            Subject.GetTrackedDownloads().First().RemoteContent.Game.Should().Be(game);
        }

        [TestCase("thegame", "anothertitle")]
        [TestCase("anothergame", "thegame")]
        public void should_refresh_tracked_download_when_added_game_shares_its_title(string cleanTitle, string otherCleanTitle)
        {
            var game = new Game { Id = 5, IgdbId = 81189, CleanTitle = "thegame" };
            var addedGame = new Game { Id = 6, IgdbId = 81190, CleanTitle = cleanTitle, AlternativeTitles = [new AlternativeTitle { CleanTitle = otherCleanTitle }] };

            GivenTrackedDownloadForGame(game);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns(new RemoteContent { AmbiguousGames = [game, addedGame], Contents = [] });

            Subject.Handle(new GameAddedEvent(addedGame));

            var trackedDownload = Subject.GetTrackedDownloads().First();

            trackedDownload.RemoteContent.Game.Should().BeNull();
            trackedDownload.StatusMessages.Should().ContainSingle();
        }

        [Test]
        public void should_keep_the_platform_of_the_grab_when_the_download_does_not_say_it()
        {
            var game = new Game { Id = 5, IgdbId = 81189, CleanTitle = "thegame" };

            GivenTrackedDownloadForGame(game);

            var trackedDownload = Subject.GetTrackedDownloads().First();
            trackedDownload.DownloadItem.Title = "Supraland-PLAZA";
            trackedDownload.RemoteContent.Platform = new Platform { Key = "pc" };

            Subject.Handle(new GameAddedEvent(new Game { Id = 6, IgdbId = 81190, CleanTitle = "thegame" }));

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.Map(It.Is<ParsedContentInfo>(p => p.PlatformKey == "pc"), (SearchCriteriaBase)null), Times.Once());
        }

        [Test]
        public void should_keep_the_criteria_of_the_grab()
        {
            GivenDownloadHistory();

            var criteria = PreferenceProfileTestHelpers.GetCriteria(Language.French);

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.FindByDownloadId(It.IsAny<string>()))
                  .Returns([new ContentHistory { SourceTitle = "[Switch] The Game [EU] NSP [FRENCH]", EventType = ContentHistoryEventType.Grabbed, Criteria = criteria }]);

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedContentInfo>(), (SearchCriteriaBase)null))
                  .Returns<ParsedContentInfo, SearchCriteriaBase>((parsed, _) => new RemoteContent
                  {
                      Game = new Game { Id = 5, IgdbId = 81189, CleanTitle = "thegame" },
                      Contents = [new Content { Id = 4 }],
                      ParsedContentInfo = parsed
                  });

            var client = new DownloadClientDefinition { Id = 1, Protocol = DownloadProtocol.Torrent };
            var item = new DownloadClientItem
            {
                Title = "[Switch] The Game [US] XCI",
                DownloadId = "12345",
                DownloadClientInfo = new DownloadClientItemClientInfo { Id = 1, Type = "Blackhole", Name = "Blackhole Client", Protocol = DownloadProtocol.Torrent }
            };

            Subject.TrackDownload(client, item).RemoteContent.ParsedContentInfo.Criteria.Should().BeEquivalentTo(criteria);

            Subject.Handle(new GameAddedEvent(new Game { Id = 6, IgdbId = 81190, CleanTitle = "thegame" }));

            Subject.GetTrackedDownloads().Single().RemoteContent.ParsedContentInfo.Criteria.Should().BeEquivalentTo(criteria);
        }

        [Test]
        public void should_not_refresh_tracked_download_when_added_game_has_a_different_title()
        {
            var game = new Game { Id = 5, IgdbId = 81189, CleanTitle = "thegame" };
            var addedGame = new Game { Id = 6, IgdbId = 81190, CleanTitle = "anothergame" };

            GivenTrackedDownloadForGame(game);

            Subject.Handle(new GameAddedEvent(addedGame));

            Subject.GetTrackedDownloads().First().RemoteContent.Game.Should().Be(game);
        }
    }
}
