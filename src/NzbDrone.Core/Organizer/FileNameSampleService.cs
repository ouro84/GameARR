using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameSampleService
    {
        List<string> GetContentSamples(NamingConfig namingConfig);
        List<string> GetGameFolderSamples(NamingConfig namingConfig);
        string GetPortFolderSample(NamingConfig namingConfig);
    }

    public class FileNameSampleService : IFilenameSampleService
    {
        // Real games, with the titles, years and identifiers that IGDB gave on 2026-12-30:
        // a plain one, one with an illegal character, and one without a release date
        private static readonly List<Sample> Samples =
        [
            new("Chrono Trigger", 1995, 1802, "snes", "Chrono.Trigger.USA.SNES-RlsGrp"),
            new("The Legend of Zelda: Breath of the Wild", 2017, 7346, "switch", "The.Legend.of.Zelda.Breath.of.the.Wild.NSW-RlsGrp"),
            new("Chrono Trigger: Crimson Echoes", 0, 38266, "snes", "Chrono.Trigger.Crimson.Echoes.SNES-RlsGrp")
        ];

        private static readonly List<CustomFormat> CustomFormats =
        [
            new() { Name = "Verified Dump", IncludeCustomFormatWhenRenaming = true }
        ];

        private readonly IBuildFileNames _buildFileNames;
        private readonly IPlatformService _platformService;

        public FileNameSampleService(IBuildFileNames buildFileNames, IPlatformService platformService)
        {
            _buildFileNames = buildFileNames;
            _platformService = platformService;
        }

        public List<string> GetContentSamples(NamingConfig namingConfig)
        {
            return Samples.Select(sample => BuildContentSample(sample, namingConfig)).ToList();
        }

        public List<string> GetGameFolderSamples(NamingConfig namingConfig)
        {
            return Samples.Select(sample => _buildFileNames.GetGameFolder(GetGame(sample), namingConfig)).ToList();
        }

        public string GetPortFolderSample(NamingConfig namingConfig)
        {
            var sample = Samples.First();

            return _buildFileNames.GetPortFolder(GetGame(sample), GetPlatformId(sample), namingConfig);
        }

        private string BuildContentSample(Sample sample, NamingConfig namingConfig)
        {
            var content = new Content
            {
                PlatformId = GetPlatformId(sample),
                ContentNumber = Content.BaseGameNumber,
                Title = sample.Title
            };

            var contentFile = new ContentFile
            {
                Quality = new QualityModel(Quality.Unknown),
                RelativePath = sample.SceneName,
                SceneName = sample.SceneName,
                ReleaseGroup = "RlsGrp"
            };

            return _buildFileNames.BuildFileName(content, GetGame(sample), contentFile, "", namingConfig, CustomFormats);
        }

        private int GetPlatformId(Sample sample)
        {
            return _platformService.FindByKey(sample.PlatformKey).Id;
        }

        private static Game GetGame(Sample sample)
        {
            return new Game
            {
                Title = sample.Title,
                Year = sample.Year,
                IgdbId = sample.IgdbId
            };
        }

        private record Sample(string Title, int Year, int IgdbId, string PlatformKey, string SceneName);
    }
}
