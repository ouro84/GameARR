using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.Test.ImportListTests
{
    [TestFixture]
    public class ImportListExclusionServiceFixture : DbTest<ImportListExclusionService, ImportListExclusion>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IImportListExclusionRepository>(Mocker.Resolve<ImportListExclusionRepository>());
        }

        [Test]
        public void should_exclude_a_deleted_game_once()
        {
            Subject.Add(new ImportListExclusion { IgdbId = 7346, Title = "Zelda" });

            var games = new List<Game>
            {
                new() { IgdbId = 7346, Title = "Zelda" },
                new() { IgdbId = 1802, Title = "Chrono Trigger" }
            };

            Subject.HandleAsync(new GameDeletedEvent(games, [], false, true));

            AllStoredModels.Select(e => (e.IgdbId, e.Title)).Should().BeEquivalentTo(new[] { (7346, "Zelda"), (1802, "Chrono Trigger") });
            Subject.FindByIgdbId(1802).Title.Should().Be("Chrono Trigger");
            Subject.FindByIgdbId(1).Should().BeNull();
        }
    }
}
