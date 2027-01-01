using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ContentImport;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation;
using NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ContentImport.Specifications;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Framework
{
    // The folders of two Platforms, on a real disk and in a real database. Each of them is shared by two Games and by
    // elements that GameARR does not know.
    public abstract class LibraryTest<TSubject> : DbTest
        where TSubject : class
    {
        private TSubject _subject;

        protected TSubject Subject => _subject ??= Mocker.Resolve<TSubject>();

        protected string Library { get; private set; }
        protected string Bin { get; private set; }
        protected string Downloads { get; private set; }
        protected int PcId { get; private set; }
        protected int Ps2Id { get; private set; }
        protected Game Hades { get; private set; }
        protected Game Celeste { get; private set; }

        protected List<ContentFile> Files => Mocker.Resolve<IMediaFileRepository>().All().ToList();

        [SetUp]
        public void SetupLibrary()
        {
            _subject = null;

            UseRealDisk();

            Library = Path.Combine(TempFolder, "library");
            Bin = Path.Combine(TempFolder, "bin");
            Downloads = Path.Combine(TempFolder, "downloads");

            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<ContentFileAddedEvent>()))
                  .Callback<ContentFileAddedEvent>(e =>
                  {
                      Mocker.Resolve<ContentService>().Handle(e);
                      Mocker.Resolve<UserUnlinkedElementService>().Handle(e);
                  });
            Mocker.GetMock<IEventAggregator>()
                  .Setup(s => s.PublishEvent(It.IsAny<ContentFileDeletedEvent>()))
                  .Callback<ContentFileDeletedEvent>(e => Mocker.Resolve<ContentService>().Handle(e));

            Mocker.GetMock<ICustomFormatService>().Setup(s => s.All()).Returns([]);
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<ContentFile>(), It.IsAny<Game>()))
                  .Returns([]);
            Mocker.GetMock<IRootFolderService>().Setup(s => s.All()).Returns([new RootFolder { Path = Library }]);

            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.SetConstant<IPlatformRepository>(Mocker.Resolve<PlatformRepository>());
            Mocker.SetConstant<IGameRepository>(Mocker.Resolve<GameRepository>());
            Mocker.SetConstant<IContentRepository>(Mocker.Resolve<ContentRepository>());
            Mocker.SetConstant<IMediaFileRepository>(Mocker.Resolve<MediaFileRepository>());
            Mocker.SetConstant<IUserUnlinkedElementRepository>(Mocker.Resolve<UserUnlinkedElementRepository>());

            var platformService = Mocker.Resolve<PlatformService>();

            platformService.Handle(new ApplicationStartedEvent());

            Mocker.SetConstant<IPlatformService>(platformService);
            Mocker.SetConstant<IPlatformPathService>(new PlatformPathService(platformService, Mocker.Resolve<IMediaFileRepository>(), Mocker.Resolve<IDiskProvider>(), TestLogger));
            Mocker.SetConstant<IPlatformFolderService>(Mocker.Resolve<PlatformFolderService>());
            Mocker.SetConstant<IContentService>(Mocker.Resolve<ContentService>());
            Mocker.SetConstant<IMediaFileService>(Mocker.Resolve<MediaFileService>());
            Mocker.SetConstant<IGameService>(Mocker.Resolve<GameService>());
            Mocker.SetConstant<IDiskElementService>(Mocker.Resolve<DiskElementService>());
            Mocker.SetConstant<ILibraryElementService>(Mocker.Resolve<LibraryElementService>());
            Mocker.SetConstant<IUserUnlinkedElementService>(Mocker.Resolve<UserUnlinkedElementService>());
            Mocker.SetConstant<IElementLayoutService>(Mocker.Resolve<ElementLayoutService>());
            Mocker.SetConstant<IDiskElementTransferService>(Mocker.Resolve<DiskElementTransferService>());
            Mocker.SetConstant<IRecycleBinProvider>(Mocker.Resolve<RecycleBinProvider>());

            PcId = GivenPlatformFolder("pc");
            Ps2Id = GivenPlatformFolder("ps2");
            Hades = GivenGame("Hades", 2020, PcId, Ps2Id);
            Celeste = GivenGame("Celeste", 2018, PcId, Ps2Id);
        }

        // In the library, under the key of the Platform
        protected int GivenPlatformFolder(string key, string path = null)
        {
            var service = Mocker.Resolve<IPlatformService>();
            var platform = service.FindByKey(key);

            platform.Path = path ?? Path.Combine(Library, key);
            Directory.CreateDirectory(platform.Path);

            return service.Update(platform).Id;
        }

        protected void GivenNoPlatformFolder(int platformId)
        {
            var service = Mocker.Resolve<IPlatformService>();
            var platform = service.GetById(platformId);

            platform.Path = null;
            service.Update(platform);
        }

        // Each Platform has the base game
        protected Game GivenGame(string title, int year, params int[] platformIds)
        {
            var repository = Mocker.Resolve<IGameRepository>();
            var game = repository.Insert(new Game
            {
                Title = title,
                CleanTitle = title.CleanGameTitle(),
                SortTitle = title,
                TitleSlug = $"{title}-{year}-{repository.Count()}",
                Year = year,
                IgdbId = repository.Count() + 1,
                Monitored = true,
                Ports = platformIds.Select(id => new Port { PlatformId = id, Monitored = true }).ToList()
            });

            foreach (var platformId in platformIds)
            {
                Mocker.Resolve<IContentRepository>().Insert(new Content
                {
                    GameId = game.Id,
                    PlatformId = platformId,
                    IgdbId = game.IgdbId,
                    Title = title,
                    Monitored = true,
                    ContentNumber = Content.BaseGameNumber
                });
            }

            return game;
        }

        // From the decision to the row of the file, with the real services. Only the name of the element is given here.
        protected void UseRealImport()
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<Content>(), It.IsAny<Game>(), It.IsAny<ContentFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns<Content, Game, ContentFile, string, NamingConfig, List<CustomFormat>>((content, game, _, extension, _, _) =>
                      Path.Combine(Mocker.Resolve<IPlatformPathService>().GetFolder(content.PlatformId), $"{game.Title} ({game.Year}){extension}"));
            Mocker.GetMock<ILocalContentCustomFormatCalculationService>()
                  .Setup(s => s.UpdateContentCustomFormats(It.IsAny<LocalContent>()));

            Mocker.SetConstant<IParsingService>(Mocker.Resolve<ParsingService>());
            Mocker.SetConstant<IRejectedFileExtensionService>(Mocker.Resolve<RejectedFileExtensionService>());
            Mocker.SetConstant<IEnumerable<IAggregateLocalContent>>([Mocker.Resolve<AggregateContents>()]);
            Mocker.SetConstant<IAggregationService>(Mocker.Resolve<AggregationService>());
            Mocker.SetConstant<IEnumerable<IImportDecisionEngineSpecification>>([Mocker.Resolve<PlatformFolderSpecification>()]);
            Mocker.SetConstant<IMakeImportDecision>(Mocker.Resolve<ImportDecisionMaker>());
            Mocker.SetConstant<IImportScript>(Mocker.Resolve<ImportScriptService>());
            Mocker.SetConstant<IMoveContentFiles>(Mocker.Resolve<ContentFileMovingService>());
            Mocker.SetConstant<IUpgradeMediaFiles>(Mocker.Resolve<UpgradeMediaFileService>());
            Mocker.SetConstant<IImportApprovedContents>(Mocker.Resolve<ImportApprovedContents>());
        }

        protected void GivenRecycleBin(bool isConfigured = true)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RecycleBin).Returns(isConfigured ? Bin : "");
        }

        protected string GetPath(string path)
        {
            return Path.Combine(Library, Path.Combine(path.Split('/')));
        }

        // The text of a file is its name
        protected void GivenFiles(params string[] paths)
        {
            paths.Select(GetPath).ToList().ForEach(path => Write(path));
        }

        protected static string Write(string path, string text = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text ?? Path.GetFileName(path));

            return path;
        }

        // The first folder of the path is the key of the Platform. The disk is not touched.
        protected ContentFile GivenLinked(Game game, string path, bool isFolder = false)
        {
            var key = path.Split('/')[0];
            var platform = Mocker.Resolve<IPlatformService>().FindByKey(key);
            var file = Mocker.Resolve<IMediaFileRepository>().Insert(new ContentFile
            {
                GameId = game.Id,
                PlatformId = platform.Id,
                IsFolder = isFolder,
                RelativePath = path.Substring(key.Length + 1).Replace('/', Path.DirectorySeparatorChar),
                Languages = [Language.English],
                DateAdded = DateTime.UtcNow
            });

            var content = GetContent(game, platform.Id);

            if (!content.HasFile)
            {
                Mocker.Resolve<IContentRepository>().SetFileId(content, file.Id);
            }

            return Mocker.Resolve<IMediaFileRepository>().Get(file.Id);
        }

        protected Content GetContent(Game game, int platformId)
        {
            return Mocker.Resolve<IContentRepository>().Find(game.Id, platformId, Content.BaseGameNumber);
        }

        // The name of what the base game has on this Platform, or null
        protected string GetLinkedName(Game game, int platformId)
        {
            var fileId = GetContent(game, platformId).ContentFileId;

            return fileId == 0 ? null : Files.Single(f => f.Id == fileId).RelativePath;
        }

        protected string[] LibraryFiles => GetFiles(Library);

        // Under the dated folder of each element
        protected string[] BinFiles => GetFiles(Bin).Select(path => path.Substring(path.IndexOf('/') + 1)).ToArray();

        protected static string[] GetFiles(string folder)
        {
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/')).ToArray()
                : [];
        }

        protected void VerifyFolderExists(string path)
        {
            Directory.Exists(GetPath(path)).Should().BeTrue(path);
        }
    }
}
