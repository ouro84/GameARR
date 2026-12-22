using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ImportListTests
{
    public class ImportListSyncServiceFixture : CoreTest<ImportListSyncService>
    {
        private ImportListFetchResult _importListFetch;
        private List<ImportListItemInfo> _list1Games;
        private List<ImportListItemInfo> _list2Games;
        private List<ImportListItemInfo> _storedListItems;

        private List<Game> _existingGames;
        private List<IImportList> _importLists;
        private ImportListSyncCommand _commandAll;
        private ImportListSyncCommand _commandSingle;

        [SetUp]
        public void SetUp()
        {
            _importLists = new List<IImportList>();
            _storedListItems = new List<ImportListItemInfo>();

            var item1 = new ImportListItemInfo()
            {
                Title = "Breaking Bad"
            };

            _list1Games = new List<ImportListItemInfo>() { item1 };

            _existingGames = Builder<Game>.CreateListOfSize(3)
                .TheFirst(1)
                .With(s => s.TvdbId = 6)
                .With(s => s.ImdbId = "6")
                .With(s => s.TmdbId = 6)
                .With(s => s.MalIds = new HashSet<int> { 6 })
                .With(s => s.AniListIds = new HashSet<int> { 6 })
                .With(s => s.Monitored = true)
                .TheNext(1)
                .With(s => s.TvdbId = 7)
                .With(s => s.ImdbId = "7")
                .With(s => s.TmdbId = 7)
                .With(s => s.MalIds = new HashSet<int> { 7 })
                .With(s => s.AniListIds = new HashSet<int> { 7 })
                .With(s => s.Monitored = true)
                .TheNext(1)
                .With(s => s.TvdbId = 8)
                .With(s => s.ImdbId = "8")
                .With(s => s.TmdbId = 8)
                .With(s => s.MalIds = new HashSet<int> { 8 })
                .With(s => s.AniListIds = new HashSet<int> { 8 })
                .With(s => s.Monitored = true)
                .Build().ToList();

            _list2Games = Builder<ImportListItemInfo>.CreateListOfSize(3)
                .TheFirst(1)
                .With(s => s.TvdbId = 6)
                .With(s => s.ImdbId = "6")
                .With(s => s.TmdbId = 6)
                .With(s => s.MalId = 6)
                .With(s => s.AniListId = 6)
                .TheNext(1)
                .With(s => s.TvdbId = 7)
                .With(s => s.ImdbId = "7")
                .With(s => s.TmdbId = 7)
                .With(s => s.MalId = 7)
                .With(s => s.AniListId = 7)
                .TheNext(1)
                .With(s => s.TvdbId = 8)
                .With(s => s.ImdbId = "8")
                .With(s => s.TmdbId = 8)
                .With(s => s.MalId = 8)
                .With(s => s.AniListId = 8)
                .Build().ToList();

            _importListFetch = new ImportListFetchResult(_list1Games, false);

            _commandAll = new ImportListSyncCommand
            {
            };

            _commandSingle = new ImportListSyncCommand
            {
                DefinitionId = 1
            };

            var mockImportList = new Mock<IImportList>();

            Mocker.GetMock<IGameService>()
                  .Setup(v => v.AllSeriesTvdbIds())
                  .Returns(new Dictionary<int, int>());

            Mocker.GetMock<IGameService>()
                .Setup(v => v.GetAllGames())
                .Returns(_existingGames);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(v => v.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<ISearchForNewSeries>()
                  .Setup(v => v.SearchForNewSeriesByImdbId(It.IsAny<string>(), It.IsAny<Language>()))
                  .Returns(new List<Game>());

            Mocker.GetMock<IImportListFactory>()
                  .Setup(v => v.All())
                  .Returns(() => _importLists.Select(x => x.Definition as ImportListDefinition).ToList());

            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.GetAvailableProviders())
                .Returns(_importLists);

            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                .Returns(() => _importLists.Where(x => (x.Definition as ImportListDefinition).EnableAutomaticAdd).ToList());

            Mocker.GetMock<IFetchAndParseImportList>()
                  .Setup(v => v.Fetch())
                  .Returns(_importListFetch);

            Mocker.GetMock<IImportListExclusionService>()
                  .Setup(v => v.All())
                  .Returns(new List<ImportListExclusion>());

            Mocker.GetMock<IImportListItemService>()
                .Setup(s => s.All())
                .Returns(new List<ImportListItemInfo>());

            Mocker.GetMock<IImportListItemService>()
                .Setup(s => s.GetAllForLists(It.IsAny<List<int>>()))
                .Returns((List<int> ids) => _storedListItems.Where(i => ids.Contains(i.ImportListId)).ToList());
        }

        private void WithTvdbId()
        {
            _list1Games.First().TvdbId = 81189;
        }

        private void WithImdbId()
        {
            _list1Games.First().ImdbId = "tt0496424";

            Mocker.GetMock<ISearchForNewSeries>()
                .Setup(s => s.SearchForNewSeriesByImdbId(_list1Games.First().ImdbId, It.IsAny<Language>()))
                .Returns(
                    Builder<Game>
                        .CreateListOfSize(1)
                        .All()
                        .With(s => s.Title = "Breaking Bad")
                        .With(s => s.TvdbId = 81189)
                        .Build()
                        .ToList());
        }

        private void WithExistingGame()
        {
            Mocker.GetMock<IGameService>()
                  .Setup(v => v.AllSeriesTvdbIds())
                  .Returns(new Dictionary<int, int> { { 1, _list1Games.First().TvdbId } });
        }

        private void WithExcludedGame()
        {
            Mocker.GetMock<IImportListExclusionService>()
                  .Setup(v => v.All())
                  .Returns(new List<ImportListExclusion>
                    {
                      new ImportListExclusion
                        {
                          TvdbId = _list1Games.First().TvdbId
                        }
                    });
        }

        private List<ImportListItemInfo> WithImportListItems(int count)
        {
            var importListItems = Builder<ImportListItemInfo>.CreateListOfSize(count)
                .Build()
                .ToList();

            Mocker.GetMock<IImportListItemService>()
                .Setup(s => s.All())
                .Returns(importListItems);

            return importListItems;
        }

        private void WithMonitorType(MonitorTypes monitor)
        {
            _importLists.ForEach(li => (li.Definition as ImportListDefinition).ShouldMonitor = monitor);
        }

        private void WithTagExisting(TagExistingType tagExisting, int tagId)
        {
            _importLists.ForEach(li =>
            {
                var def = li.Definition as ImportListDefinition;
                def.TagExisting = tagExisting;
                def.Tags = new HashSet<int> { tagId };
            });
        }

        private void WithStoredListItems(int listId, params int[] tvdbIds)
        {
            var items = tvdbIds.Select(id => new ImportListItemInfo { ImportListId = listId, TvdbId = id, TmdbId = -1, MalId = -1, AniListId = -1 }).ToList();

            _storedListItems.AddRange(items);
        }

        private void WithExistingGamesTagged(int tagId)
        {
            _existingGames.ForEach(s => s.Tags = new HashSet<int> { tagId });
        }

        private void VerifyRemovedTag(int tagId, params int[] tvdbIds)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateTags(It.Is<List<Game>>(x => x.Select(s => s.TvdbId).OrderBy(i => i).SequenceEqual(tvdbIds.OrderBy(i => i)) && x.All(s => !s.Tags.Contains(tagId)))), Times.Once());
        }

        private void VerifyNoTagsRemoved()
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateTags(It.Is<List<Game>>(x => x.Count > 0)), Times.Never());
        }

        private void WithCleanLevel(ListSyncLevelType cleanLevel, int? tagId = null)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.ListSyncLevel)
                  .Returns(cleanLevel);
            if (tagId.HasValue)
            {
                Mocker.GetMock<IConfigService>()
                    .SetupGet(v => v.ListSyncTag)
                    .Returns(tagId.Value);
            }
        }

        [Test]
        public void should_not_add_tags_from_another_list_to_other_games_from_the_same_list()
        {
            WithList(1, true);
            WithList(2, true);

            _importLists[0].Definition.Tags = new HashSet<int> { 1 };
            _importLists[1].Definition.Tags = new HashSet<int> { 2 };

            _importListFetch.Games = new List<ImportListItemInfo>
            {
                new ImportListItemInfo { ImportListId = 1, Title = "Game A", TvdbId = 1 },
                new ImportListItemInfo { ImportListId = 1, Title = "Game B", TvdbId = 2 },
                new ImportListItemInfo { ImportListId = 2, Title = "Game A", TvdbId = 1 }
            };

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 2 &&
                                                                    t.Single(s => s.TvdbId == 1).Tags.SetEquals(new[] { 1, 2 }) &&
                                                                    t.Single(s => s.TvdbId == 2).Tags.SetEquals(new[] { 1 })),
                                           It.IsAny<bool>()));
        }

        private void WithList(int id, bool enabledAuto, int lastSyncHoursOffset = 0, bool pendingRemovals = true, DateTime? disabledTill = null)
        {
            var importListDefinition = new ImportListDefinition { Id = id, EnableAutomaticAdd = enabledAuto };

            Mocker.GetMock<IImportListFactory>()
                  .Setup(v => v.Get(id))
                  .Returns(importListDefinition);

            var mockImportList = new Mock<IImportList>();
            mockImportList.SetupGet(s => s.Definition).Returns(importListDefinition);
            mockImportList.SetupGet(s => s.MinRefreshInterval).Returns(TimeSpan.FromHours(12));

            var status = new ImportListStatus()
            {
                LastInfoSync = DateTime.UtcNow.AddHours(lastSyncHoursOffset),
                HasRemovedItemSinceLastClean = pendingRemovals,
                DisabledTill = disabledTill
            };

            if (disabledTill.HasValue)
            {
                _importListFetch.AnyFailure = true;
            }

            Mocker.GetMock<IImportListStatusService>()
                .Setup(v => v.GetListStatus(id))
                .Returns(status);

            _importLists.Add(mockImportList.Object);
        }

        private void VerifyDidAddTag(int expectedGameCount, int expectedTagId)
        {
            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.Is<List<Game>>(x => x.Count == expectedGameCount && x.All(game => game.Tags.Contains(expectedTagId))), false), Times.Once());
        }

        [Test]
        public void should_not_clean_library_if_lists_have_not_removed_any_items()
        {
            _importListFetch.Games = _existingGames.Select(x => new ImportListItemInfo() { TvdbId = x.TvdbId }).ToList();
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true, pendingRemovals: false);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.IsAny<List<Game>>(), false), Times.Never());
        }

        [Test]
        public void should_not_clean_library_if_config_value_disable()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.Disabled);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(new List<Game>(), false), Times.Never());
        }

        [Test]
        public void should_log_only_on_clean_library_if_config_value_logonly()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.LogOnly);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Once());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.DeleteGames(It.IsAny<List<int>>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(new List<Game>(), false), Times.Once());
        }

        [Test]
        public void should_unmonitor_on_clean_library_if_config_value_keepAndUnmonitor()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var monitored = _existingGames.Count(x => x.Monitored);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Once());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.DeleteGames(It.IsAny<List<int>>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == monitored && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_not_clean_on_clean_library_if_tvdb_match()
        {
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var importListItems = WithImportListItems(_existingGames.Count - 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            for (var i = 0; i < importListItems.Count; i++)
            {
                importListItems[i].TvdbId = _existingGames[i].TvdbId;
            }

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == 1 && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_not_clean_on_clean_library_if_imdb_match()
        {
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var importListItems = WithImportListItems(_existingGames.Count - 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            for (var i = 0; i < importListItems.Count; i++)
            {
                importListItems[i].ImdbId = _existingGames[i].ImdbId;
            }

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == 1 && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_not_clean_on_clean_library_if_tmdb_match()
        {
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var importListItems = WithImportListItems(_existingGames.Count - 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            for (var i = 0; i < importListItems.Count; i++)
            {
                importListItems[i].TmdbId = _existingGames[i].TmdbId;
            }

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == 1 && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_not_clean_on_clean_library_if_malid_match()
        {
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var importListItems = WithImportListItems(_existingGames.Count - 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            for (var i = 0; i < importListItems.Count; i++)
            {
                importListItems[i].MalId = _existingGames[i].MalIds.First();
            }

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == 1 && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_not_clean_on_clean_library_if_anilistid_match()
        {
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndUnmonitor);
            var importListItems = WithImportListItems(_existingGames.Count - 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            for (var i = 0; i < importListItems.Count; i++)
            {
                importListItems[i].AniListId = _existingGames[i].AniListIds.First();
            }

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                .Verify(v => v.UpdateGames(It.Is<List<Game>>(s => s.Count == 1 && s.All(m => !m.Monitored)), false), Times.Once());
        }

        [Test]
        public void should_tag_games_on_clean_library_if_config_value_keepAndTag()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.KeepAndTag, 1);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Once());

            VerifyDidAddTag(_existingGames.Count, 1);
        }

        [Test]
        public void should_not_clean_if_list_failures()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true, disabledTill: DateTime.UtcNow.AddHours(1));
            WithCleanLevel(ListSyncLevelType.LogOnly);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetAllGames(), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.IsAny<List<Game>>(), It.IsAny<bool>()), Times.Never());

            Mocker.GetMock<IGameService>()
                .Verify(v => v.DeleteGames(It.IsAny<List<int>>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_add_new_games_from_single_list_to_library()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithTvdbId();
            WithList(1, true);
            WithCleanLevel(ListSyncLevelType.Disabled);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(s => s.Count == 1), true), Times.Once());
        }

        [Test]
        public void should_add_new_games_from_multiple_list_to_library()
        {
            _list2Games.ForEach(m => m.ImportListId = 2);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            _importListFetch.Games.AddRange(_list2Games);

            WithTvdbId();
            WithList(1, true);
            WithList(2, true);

            WithCleanLevel(ListSyncLevelType.Disabled);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(s => s.Count == 4), true), Times.Once());
        }

        [Test]
        public void should_add_new_games_to_library_only_from_enabled_lists()
        {
            _list2Games.ForEach(m => m.ImportListId = 2);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            _importListFetch.Games.AddRange(_list2Games);

            WithTvdbId();
            WithList(1, true);
            WithList(2, false);

            WithCleanLevel(ListSyncLevelType.Disabled);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(s => s.Count == 1), true), Times.Once());
        }

        [Test]
        public void should_not_add_duplicate_games_from_seperate_lists()
        {
            _list2Games.ForEach(m => m.ImportListId = 2);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            _importListFetch.Games.AddRange(_list2Games);
            _importListFetch.Games[0].TvdbId = 6;

            WithList(1, true);
            WithList(2, true);

            WithCleanLevel(ListSyncLevelType.Disabled);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(s => s.Count == 3), true), Times.Once());
        }

        [Test]
        public void should_not_search_if_game_title_and_game_id()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithTvdbId();
            Subject.Execute(_commandAll);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(v => v.SearchForNewSeries(It.IsAny<string>(), It.IsAny<Language>()), Times.Never());
        }

        [Test]
        public void should_search_by_imdb_if_game_title_and_game_imdb()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            WithList(1, true);
            WithImdbId();

            Subject.Execute(_commandAll);

            Mocker.GetMock<ISearchForNewSeries>()
                  .Verify(v => v.SearchForNewSeriesByImdbId(It.IsAny<string>(), It.IsAny<Language>()), Times.Once());

            Mocker.GetMock<IAddGameService>()
                .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 1), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_add_if_existing_game()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithTvdbId();
            WithExistingGame();

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 0), It.IsAny<bool>()));
        }

        [TestCase(MonitorTypes.None, false)]
        [TestCase(MonitorTypes.All, true)]
        public void should_add_if_not_existing_game(MonitorTypes monitor, bool expectedGameMonitored)
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithTvdbId();
            WithMonitorType(monitor);

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 1 && t.First().Monitored == expectedGameMonitored), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_add_if_excluded_game()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithTvdbId();
            WithExcludedGame();

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 0), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_add_if_excluded_game_has_duplicate_exclusions()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithTvdbId();

            Mocker.GetMock<IImportListExclusionService>()
                  .Setup(v => v.All())
                  .Returns(new List<ImportListExclusion>
                  {
                      new ImportListExclusion { TvdbId = _list1Games.First().TvdbId },
                      new ImportListExclusion { TvdbId = _list1Games.First().TvdbId }
                  });

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                  .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 0), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_fetch_if_no_lists_are_enabled()
        {
            Mocker.GetMock<IImportListFactory>()
                .Setup(v => v.AutomaticAddEnabled(It.IsAny<bool>()))
                .Returns(new List<IImportList>());

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IFetchAndParseImportList>()
                .Verify(v => v.Fetch(), Times.Never);
        }

        [Test]
        public void should_not_process_if_no_items_are_returned()
        {
            Mocker.GetMock<IFetchAndParseImportList>()
                .Setup(v => v.Fetch())
                .Returns(new ImportListFetchResult());

            Subject.Execute(new ImportListSyncCommand());

            Mocker.GetMock<IImportListExclusionService>()
                .Verify(v => v.All(), Times.Never);
        }

        [Test]
        public void should_not_add_if_tvdbid_is_0()
        {
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);
            WithList(1, true);
            WithExcludedGame();

            Subject.Execute(_commandAll);

            Mocker.GetMock<IAddGameService>()
                .Verify(v => v.AddGames(It.Is<List<Game>>(t => t.Count == 0), It.IsAny<bool>()));
        }

        [Test]
        public void should_not_tag_existing_game_if_tag_existing_disabled()
        {
            WithList(1, true);
            WithTvdbId();
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Mocker.GetMock<IGameService>()
                  .Setup(v => v.AllSeriesTvdbIds())
                  .Returns(new Dictionary<int, int> { { 5, 81189 } });

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.GetGames(It.IsAny<IEnumerable<int>>()), Times.Never());

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateGames(It.IsAny<List<Game>>(), false), Times.Never());
        }

        [Test]
        public void should_tag_existing_game_if_existing_game_tags_add()
        {
            WithList(1, true);
            WithTvdbId();
            WithTagExisting(TagExistingType.Add, 1);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            var existing = new Game { Id = 5, TvdbId = 81189 };

            Mocker.GetMock<IGameService>()
                  .Setup(v => v.AllSeriesTvdbIds())
                  .Returns(new Dictionary<int, int> { { 5, 81189 } });

            Mocker.GetMock<IGameService>()
                  .Setup(v => v.GetGames(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Game> { existing });

            Subject.Execute(_commandAll);

            Mocker.GetMock<IGameService>()
                  .Verify(v => v.UpdateTags(It.Is<List<Game>>(x => x.Count == 1 && x[0].Tags.Contains(1))), Times.Once());
        }

        [Test]
        public void should_remove_tag_from_game_no_longer_on_list_if_existing_game_tags_sync()
        {
            WithList(1, true);
            WithTagExisting(TagExistingType.Sync, 1);
            WithExistingGamesTagged(1);
            WithStoredListItems(1, 6);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Subject.Execute(_commandAll);

            VerifyRemovedTag(1, 7, 8);
        }

        [Test]
        public void should_not_remove_tags_if_existing_game_tags_add()
        {
            WithList(1, true);
            WithTagExisting(TagExistingType.Add, 1);
            WithExistingGamesTagged(1);
            WithStoredListItems(1, 6);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Subject.Execute(_commandAll);

            VerifyNoTagsRemoved();
        }

        [Test]
        public void should_not_remove_tag_if_game_is_on_another_list_with_the_same_tag()
        {
            WithList(1, true);
            WithList(2, true);
            WithTagExisting(TagExistingType.Sync, 1);
            (_importLists[1].Definition as ImportListDefinition).TagExisting = TagExistingType.None;
            WithExistingGamesTagged(1);
            WithStoredListItems(1, 6);
            WithStoredListItems(2, 7);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Subject.Execute(_commandAll);

            VerifyRemovedTag(1, 8);
        }

        [Test]
        public void should_not_remove_tag_if_a_list_with_the_tag_has_not_synced_successfully()
        {
            WithList(1, true);
            WithList(2, true, disabledTill: DateTime.UtcNow.AddHours(1));
            WithTagExisting(TagExistingType.Sync, 1);
            WithExistingGamesTagged(1);
            WithStoredListItems(1, 6);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Subject.Execute(_commandAll);

            VerifyNoTagsRemoved();
        }

        [Test]
        public void should_not_remove_tags_that_do_not_belong_to_the_list()
        {
            WithList(1, true);
            WithTagExisting(TagExistingType.Sync, 1);
            WithExistingGamesTagged(2);
            _importListFetch.Games.ForEach(m => m.ImportListId = 1);

            Subject.Execute(_commandAll);

            VerifyNoTagsRemoved();
        }
    }
}
