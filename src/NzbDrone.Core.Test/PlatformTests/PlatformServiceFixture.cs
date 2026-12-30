using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformServiceFixture : DbTest<PlatformService, Platform>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.SetConstant<IPlatformRepository>(Mocker.Resolve<PlatformRepository>());
        }

        private void Start()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_add_every_platform_of_the_catalog_on_first_start()
        {
            Start();

            AllStoredModels.Should().BeEquivalentTo(
                PlatformCatalog.All.Select(p => new { p.Key, p.Name, p.IgdbIds }),
                o => o.ExcludingMissingMembers());
        }

        [Test]
        public void should_not_duplicate_nor_renumber_platforms_on_second_start()
        {
            Start();
            var first = AllStoredModels.ToDictionary(p => p.Key, p => p.Id);

            Start();

            AllStoredModels.ToDictionary(p => p.Key, p => p.Id).Should().Equal(first);
        }

        [Test]
        public void should_align_a_stored_platform_on_the_catalog_and_keep_its_id()
        {
            var stored = Storage.Insert(new Platform { Key = "nes", Name = "Old name", IgdbIds = [1] });

            Start();

            var nes = AllStoredModels.Single(p => p.Key == "nes");

            nes.Id.Should().Be(stored.Id);
            nes.Name.Should().Be("NES");
            nes.IgdbIds.Should().Equal(18, 99);
        }

        [Test]
        public void should_keep_a_platform_missing_from_the_catalog()
        {
            var stored = Storage.Insert(new Platform { Key = "gone", Name = "Gone", IgdbIds = [1] });

            Start();

            AllStoredModels.Single(p => p.Key == "gone").Should().BeEquivalentTo(stored);
        }

        [Test]
        public void should_get_platform_by_id()
        {
            Start();
            var ps2 = AllStoredModels.Single(p => p.Key == "ps2");

            Subject.GetById(ps2.Id).Key.Should().Be("ps2");
        }

        [Test]
        public void should_throw_for_unknown_id()
        {
            Assert.Throws<ModelNotFoundException>(() => Subject.GetById(1000));
        }

        [Test]
        public void should_find_platform_by_key()
        {
            Start();

            Subject.FindByKey("megadrive").Name.Should().Be("Mega Drive");
        }

        [TestCase(18, "nes")]
        [TestCase(99, "nes")]
        [TestCase(19, "snes")]
        [TestCase(58, "snes")]
        [TestCase(6, "pc")]
        public void should_find_platform_by_igdb_id(int igdbId, string expected)
        {
            Start();

            Subject.FindByIgdbId(igdbId).Key.Should().Be(expected);
        }

        [Test]
        public void should_not_find_unknown_key()
        {
            Start();

            Subject.FindByKey("android").Should().BeNull();
        }

        // Mac
        [Test]
        public void should_not_find_unknown_igdb_id()
        {
            Start();

            Subject.FindByIgdbId(14).Should().BeNull();
        }
    }
}
