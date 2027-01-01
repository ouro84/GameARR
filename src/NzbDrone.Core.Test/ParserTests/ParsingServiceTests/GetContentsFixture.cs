using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetContentsFixture : CoreTest<ParsingService>
    {
        private const int Pc = 4000;
        private const int SwitchId = 8;
        private const int PcId = 1;
        private const int MacId = 2;
        private const int LinuxId = 3;

        private Game _game;
        private Content _switchContent;
        private Content _pcContent;

        [SetUp]
        public void Setup()
        {
            _game = new Game
            {
                Id = 12,
                Title = "The Game",
                CleanTitle = "thegame",
                Ports = [new Port { PlatformId = SwitchId }, new Port { PlatformId = PcId }]
            };

            _switchContent = new Content { Id = 100, GameId = _game.Id, PlatformId = SwitchId, ContentNumber = Content.BaseGameNumber };
            _pcContent = new Content { Id = 200, GameId = _game.Id, PlatformId = PcId, ContentNumber = Content.BaseGameNumber };

            GivenPlatform(SwitchId, "switch");
            GivenPlatform(PcId, "pc");
            GivenPlatform(MacId, "mac");
            GivenPlatform(LinuxId, "linux");
            GivenPlatform(9, "ps2");

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContent(_game.Id, SwitchId, Content.BaseGameNumber))
                  .Returns(_switchContent);

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContent(_game.Id, PcId, Content.BaseGameNumber))
                  .Returns(_pcContent);

            Mocker.GetMock<IGameService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns([_game]);
        }

        private void GivenPlatform(int id, string key)
        {
            var platform = new Platform { Id = id, Key = key, Name = key };

            Mocker.GetMock<IPlatformService>().Setup(s => s.FindByKey(key)).Returns(platform);
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetById(id)).Returns(platform);
        }

        [TestCase("[Switch] The.Game [EU-MULTi] NSP")]
        [TestCase("[SWITCH] The Game (Incl Update v1.1) [US-MULTI] NSP")]
        [TestCase("[SWITCH] The.Game.InclDlcs [EUR - MULTi] NSP -NOTAG")]
        [TestCase("[SWITCH] The Game (Incl update v1.13 & 4 DLC) [EUR MULTI] XCI")]
        public void should_attach_the_release_to_the_base_game_of_its_port(string releaseTitle)
        {
            var result = Subject.Map(GameReleaseParser.Parse(releaseTitle));

            result.Contents.Should().Equal(_switchContent);
            result.Platform.Key.Should().Be("switch");
        }

        [Test]
        public void should_attach_a_pc_release_by_its_category()
        {
            var result = Subject.Map(GameReleaseParser.Parse("The.Game-GROUP", [Pc]));

            result.Contents.Should().Equal(_pcContent);
            result.Platform.Key.Should().Be("pc");
        }

        [TestCase("The Game v1.5.12620 [macOS Multi] [GOG]", MacId)]
        [TestCase("The.Game.Linux-GROUP", LinuxId)]
        public void should_attach_a_mac_or_linux_release_to_its_own_port(string releaseTitle, int platformId)
        {
            var content = new Content { Id = 300, GameId = _game.Id, PlatformId = platformId, ContentNumber = Content.BaseGameNumber };

            _game.Ports.Add(new Port { PlatformId = platformId });
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.FindContent(_game.Id, platformId, Content.BaseGameNumber))
                  .Returns(content);

            Subject.Map(GameReleaseParser.Parse(releaseTitle, [Pc])).Contents.Should().Equal(content);
        }

        [TestCase("[SWITCH] The.Game.Update.v1.26.10-SUXXORS [EU-US-JP - MULTi] NSP", TestName = "Update alone")]
        [TestCase("[Switch] The_Game_DLC_Unlocker_NSW-VENOM [EU - MULTi] NSP", TestName = "DLC alone")]
        [TestCase("The.Game.CRACKFIX-GROUP", TestName = "Fix alone")]
        [TestCase("[Switch] The.Game [PACK]", TestName = "Several games")]
        [TestCase("The.Game-GROUP [RECOMPILED]", TestName = "Recomp")]
        [TestCase("The Game v1.5.12620 [macOS Multi] [GOG]", TestName = "macOS")]
        [TestCase("The.Game.Linux-GROUP", TestName = "Linux")]
        [TestCase("[Unknown] The.Game [EU] ISO", TestName = "Unknown platform")]
        [TestCase("[PS2] The.Game [EU] ISO", TestName = "Port not in the library")]
        public void should_not_attach_the_release_to_a_content(string releaseTitle)
        {
            var result = Subject.Map(GameReleaseParser.Parse(releaseTitle, [Pc]));

            result.Game.Should().Be(_game);
            result.Contents.Should().BeEmpty();
        }

        [Test]
        public void should_use_the_content_of_the_search()
        {
            var searched = new Content { Id = 100, GameId = _game.Id, PlatformId = SwitchId, ContentNumber = Content.BaseGameNumber };
            var searchCriteria = new PortSearchCriteria { Game = _game, PlatformId = SwitchId, Contents = [searched] };

            var result = Subject.Map(GameReleaseParser.Parse("[Switch] The.Game [EU-MULTi] NSP"), searchCriteria);

            result.Contents.Should().Equal(new List<Content> { searched });
            result.ContentRequested.Should().BeTrue();

            Mocker.GetMock<IContentService>()
                  .Verify(v => v.FindContent(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>()), Times.Never());
        }

        [Test]
        public void should_take_the_platform_of_the_chosen_contents()
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContents(It.IsAny<IEnumerable<int>>()))
                  .Returns([_pcContent]);

            var result = Subject.Map(GameReleaseParser.Parse("The.Game-GROUP"), _game.Id, [_pcContent.Id]);

            result.Platform.Key.Should().Be("pc");
        }
    }
}
