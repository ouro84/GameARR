using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;
using Sonarr.Api.V5.Games;

namespace NzbDrone.Integration.Test
{
    // An application ready to add games
    public abstract class GameIntegrationTest : IntegrationTest
    {
        private string _dataFolder;

        protected string LibraryFolder { get; private set; }

        protected override void InitializeTestTarget()
        {
            base.InitializeTestTarget();

            _dataFolder = Path.Combine(TestContext.CurrentContext.TestDirectory, "_games_" + TestBase.GetUID());
            LibraryFolder = GivenFolder("library");
        }

        protected override void StopTestTarget()
        {
            base.StopTestTarget();

            TestBase.DeleteTempFolder(_dataFolder);
        }

        // Lives as long as the fixture, unlike GetTempDirectory
        protected string GivenFolder(string name)
        {
            return Directory.CreateDirectory(Path.Combine(_dataFolder, name)).FullName;
        }

        // Saved as the settings page does, IGDB reads them on the next request
        protected void GivenIgdbKeys(string clientId = "theclientid", string clientSecret = "theclientsecret")
        {
            var settings = MetadataSourceSettings.GetSingle();

            settings.IgdbClientId = clientId;
            settings.IgdbClientSecret = clientSecret;

            MetadataSourceSettings.Put(settings);
        }

        // The games of a platform share this folder
        protected string GivenPlatformFolder(string key)
        {
            var platform = Platforms.All().Single(p => p.Key == key);

            platform.Path = GivenFolder(Path.Combine("library", key));

            return Platforms.Put(platform).Path;
        }

        // Adds a game found by a search, and only monitors these platforms
        protected GameResource AddGame(GameResource game, params string[] platforms)
        {
            game.Monitored = true;
            game.Ports.ForEach(p => p.Monitored = platforms.Contains(p.Title));
            game.AddOptions = new AddGameOptions { Monitor = MonitorTypes.Skip };

            var added = Games.Post(game);

            // The contents come with the refresh that follows
            Commands.WaitAll();

            return Games.Get(added.Id);
        }

        protected static Dictionary<string, object> ForGame(int gameId)
        {
            return new Dictionary<string, object> { { "gameId", gameId } };
        }
    }
}
