using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileService
    {
        ContentFile Add(ContentFile contentFile);
        void Update(ContentFile contentFile);
        void Update(List<ContentFile> contentFiles);
        void Delete(ContentFile contentFile, DeleteMediaFileReason reason);
        List<ContentFile> GetFilesByGame(int gameId);
        List<ContentFile> GetFilesByGameIds(List<int> gameIds);
        List<ContentFile> GetFilesByPort(int gameId, int platformId);
        List<ContentFile> GetFiles(IEnumerable<int> ids);
        List<ContentFile> GetFilesWithoutMediaInfo();
        List<string> FilterExistingFiles(List<string> files, Game game);
        List<string> GetFolderPaths(Game game);
        ContentFile Get(int id);
        List<ContentFile> Get(IEnumerable<int> ids);
        List<ContentFile> GetFilesWithRelativePath(int gameId, string relativePath);
    }

    public class MediaFileService : IMediaFileService, IHandleAsync<GameDeletedEvent>
    {
        private readonly IEventAggregator _eventAggregator;
        private readonly IMediaFileRepository _mediaFileRepository;
        private readonly Logger _logger;

        public MediaFileService(IMediaFileRepository mediaFileRepository, IEventAggregator eventAggregator, Logger logger)
        {
            _mediaFileRepository = mediaFileRepository;
            _eventAggregator = eventAggregator;
            _logger = logger;
        }

        public ContentFile Add(ContentFile contentFile)
        {
            var addedFile = _mediaFileRepository.Insert(contentFile);
            _eventAggregator.PublishEvent(new ContentFileAddedEvent(addedFile));
            return addedFile;
        }

        public void Update(ContentFile contentFile)
        {
            _mediaFileRepository.Update(contentFile);
        }

        public void Update(List<ContentFile> contentFiles)
        {
            _mediaFileRepository.UpdateMany(contentFiles);
        }

        public void Delete(ContentFile contentFile, DeleteMediaFileReason reason)
        {
            // Little hack so we have the contents and game attached for the event consumers
            contentFile.Contents.LazyLoad();
            contentFile.Path = Path.Combine(contentFile.Game.Value.Path, contentFile.RelativePath);

            _mediaFileRepository.Delete(contentFile);
            _eventAggregator.PublishEvent(new ContentFileDeletedEvent(contentFile, reason));
        }

        public List<ContentFile> GetFilesByGame(int gameId)
        {
            return _mediaFileRepository.GetFilesByGame(gameId);
        }

        public List<ContentFile> GetFilesByGameIds(List<int> gameIds)
        {
            return _mediaFileRepository.GetFilesByGameIds(gameIds);
        }

        public List<ContentFile> GetFilesByPort(int gameId, int platformId)
        {
            return _mediaFileRepository.GetFilesByPort(gameId, platformId);
        }

        public List<ContentFile> GetFiles(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<ContentFile> GetFilesWithoutMediaInfo()
        {
            return _mediaFileRepository.GetFilesWithoutMediaInfo();
        }

        public List<string> FilterExistingFiles(List<string> files, Game game)
        {
            var gameFiles = GetFilesByGame(game.Id);

            return FilterExistingFiles(files, gameFiles, game);
        }

        public List<string> GetFolderPaths(Game game)
        {
            return GetFolderPaths(GetFilesByGame(game.Id), game);
        }

        public ContentFile Get(int id)
        {
            return _mediaFileRepository.Get(id);
        }

        public List<ContentFile> Get(IEnumerable<int> ids)
        {
            return _mediaFileRepository.Get(ids).ToList();
        }

        public List<ContentFile> GetFilesWithRelativePath(int gameId, string relativePath)
        {
            return _mediaFileRepository.GetFilesWithRelativePath(gameId, relativePath);
        }

        public void HandleAsync(GameDeletedEvent message)
        {
            _mediaFileRepository.DeleteForGames(message.Games.Select(s => s.Id).ToList());
        }

        public static List<string> FilterExistingFiles(List<string> files, List<ContentFile> gameFiles, Game game)
        {
            var gameFilePaths = gameFiles.Select(f => Path.Combine(game.Path, f.RelativePath)).ToList();

            if (!gameFilePaths.Any())
            {
                return files;
            }

            var gameFolderPaths = GetFolderPaths(gameFiles, game);

            // The files inside the folder of a game are that game, not another one
            return files.Except(gameFilePaths, PathEqualityComparer.Instance)
                        .Where(file => !gameFolderPaths.Any(folder => folder.IsParentPath(file)))
                        .ToList();
        }

        private static List<string> GetFolderPaths(IEnumerable<ContentFile> gameFiles, Game game)
        {
            return gameFiles.Where(f => f.IsFolder).Select(f => Path.Combine(game.Path, f.RelativePath)).ToList();
        }
    }
}
