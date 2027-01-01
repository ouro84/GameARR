using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.CustomFormats.Events;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Profiles.Preferences;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.PlatformTests
{
    [TestFixture]
    public class PlatformServiceFixture : DbTest<PlatformService, Platform>
    {
        [SetUp]
        public void Setup()
        {
            GivenCustomFormats();

            Mocker.SetConstant<IPlatformRepository>(Mocker.Resolve<PlatformRepository>());
        }

        private void GivenCustomFormats(params CustomFormat[] customFormats)
        {
            Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns(customFormats.ToList());
        }

        private Platform GetStored(string key)
        {
            return Subject.All().Single(p => p.Key == key);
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
        public void should_give_the_folders_that_were_chosen_and_keep_them_on_restart()
        {
            var path = @"D:\Jeux\ps2".AsOsAgnostic();

            Start();
            Subject.GetFolders().Should().BeEmpty();

            var ps2 = GetStored("ps2");
            ps2.Path = path;
            Subject.Update(ps2);

            Start();

            Subject.GetFolders().Should().ContainSingle().Which.Should().BeEquivalentTo(new PlatformFolder { PlatformId = ps2.Id, PlatformKey = "ps2", PlatformName = "PS2", Path = path });
        }

        [Test]
        public void should_give_each_platform_the_default_preference_profile_on_first_start()
        {
            Start();

            foreach (var definition in PlatformCatalog.All)
            {
                GetStored(definition.Key).PreferenceProfile.Should().BeEquivalentTo(PreferenceProfile.CreateDefault(definition), o => o.WithStrictOrdering());
            }
        }

        [Test]
        public void should_keep_a_modified_preference_profile_on_restart()
        {
            Start();

            var ps2 = GetStored("ps2");
            ps2.PreferenceProfile.Languages.Reverse();
            ps2.PreferenceProfile.Regions[0].Allowed = false;
            ps2.PreferenceProfile.Formats.Reverse();
            ps2.PreferenceProfile.Formats[0].Allowed = false;
            ps2.PreferenceProfile.PreferVerifiedDump = false;
            ps2.PreferenceProfile.UpgradeAllowed = false;
            ps2.PreferenceProfile.MinCustomFormatScore = 10;
            Subject.Update(ps2);

            Start();

            GetStored("ps2").PreferenceProfile.Should().BeEquivalentTo(ps2.PreferenceProfile, o => o.WithStrictOrdering());
        }

        [Test]
        public void should_add_a_format_new_to_the_catalog_last_and_allowed_on_restart()
        {
            Start();

            var ps2 = GetStored("ps2");
            ps2.PreferenceProfile.Formats.RemoveAll(f => f.Value == "ISO");
            Subject.Update(ps2);

            Start();

            var formats = GetStored("ps2").PreferenceProfile.Formats;
            formats.Select(f => f.Value).Should().Equal("CHD", "IMG", "CSO", "ISO");
            formats.Last().Allowed.Should().BeTrue();
        }

        [Test]
        public void should_list_every_custom_format_without_a_score_on_start()
        {
            Start();
            GivenCustomFormats(new CustomFormat("Repack") { Id = 1 });

            Start();

            GetStored("pc").PreferenceProfile.CustomFormatItems.Should().ContainSingle(i => i.Format.Name == "Repack" && i.Score == 0);
        }

        [Test]
        public void should_add_a_new_custom_format_to_every_profile()
        {
            Start();
            var customFormat = new CustomFormat("Repack") { Id = 1 };
            GivenCustomFormats(customFormat);

            Subject.Handle(new CustomFormatAddedEvent(customFormat));

            Subject.All().Should().OnlyContain(p => p.PreferenceProfile.CustomFormatItems.Single().Format.Id == 1);
            VerifyEventPublished<PreferenceProfilesUpdatedEvent>(Times.Once());
        }

        [Test]
        public void should_remove_a_deleted_custom_format_and_an_unreachable_minimum_score()
        {
            var customFormat = new CustomFormat("Repack") { Id = 1 };
            GivenCustomFormats(customFormat);
            Start();

            var pc = GetStored("pc");
            pc.PreferenceProfile.CustomFormatItems.Single().Score = 10;
            pc.PreferenceProfile.MinCustomFormatScore = 10;
            Subject.Update(pc);
            GetStored("pc").PreferenceProfile.CalculateCustomFormatScore([customFormat]).Should().Be(10);

            Subject.Handle(new CustomFormatDeletedEvent(customFormat));

            GetStored("pc").PreferenceProfile.CustomFormatItems.Should().BeEmpty();
            GetStored("pc").PreferenceProfile.MinCustomFormatScore.Should().Be(0);
        }

        [Test]
        public void should_publish_an_event_when_a_platform_is_updated()
        {
            Start();
            var pc = GetStored("pc");

            Subject.Update(pc);

            VerifyEventPublished<PreferenceProfilesUpdatedEvent>(Times.Once());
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
        [TestCase(14, "mac")]
        [TestCase(3, "linux")]
        [TestCase(37, "3ds")]
        [TestCase(137, "3ds")]
        [TestCase(20, "ds")]
        [TestCase(159, "ds")]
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

        // Android
        [Test]
        public void should_not_find_unknown_igdb_id()
        {
            Start();

            Subject.FindByIgdbId(34).Should().BeNull();
        }
    }
}
