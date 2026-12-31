using System.Collections.Generic;
using System.Linq;
using Dapper;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.MediaFiles
{
    public interface IMediaFileRepository : IBasicRepository<ContentFile>
    {
        List<ContentFile> GetFilesByGame(int gameId);
        List<ContentFile> GetFilesByGameIds(List<int> gameIds);
        List<ContentFile> GetFilesByPort(int gameId, int platformId);
        List<ContentFile> GetFilesWithoutMediaInfo();
        List<ContentFile> GetFilesWithRelativePath(int gameId, string relativePath);
        List<ContentFile> GetCriteriaOfFiles();
        void DeleteForGames(List<int> gameIds);
    }

    public class MediaFileRepository : BasicRepository<ContentFile>, IMediaFileRepository
    {
        public MediaFileRepository(IMainDatabase database, IEventAggregator eventAggregator)
            : base(database, eventAggregator)
        {
        }

        public List<ContentFile> GetFilesByGame(int gameId)
        {
            return Query(c => c.GameId == gameId).ToList();
        }

        public List<ContentFile> GetFilesByGameIds(List<int> gameIds)
        {
            return Query(c => gameIds.Contains(c.GameId)).ToList();
        }

        public List<ContentFile> GetFilesByPort(int gameId, int platformId)
        {
            return Query(c => c.GameId == gameId && c.PlatformId == platformId).ToList();
        }

        public List<ContentFile> GetFilesWithoutMediaInfo()
        {
            return Query(c => c.MediaInfo == null).ToList();
        }

        public List<ContentFile> GetFilesWithRelativePath(int gameId, string relativePath)
        {
            return Query(c => c.GameId == gameId && c.RelativePath == relativePath)
                        .ToList();
        }

        // Only the columns that a comparison with a Preference Profile needs, without the files of unknown criteria
        public List<ContentFile> GetCriteriaOfFiles()
        {
            using var conn = _database.OpenConnection();

            return conn.Query<ContentFile>("SELECT \"Id\", \"PlatformId\", \"Criteria\" FROM \"ContentFiles\" WHERE \"Criteria\" IS NOT NULL").ToList();
        }

        public void DeleteForGames(List<int> gameIds)
        {
            Delete(x => gameIds.Contains(x.GameId));
        }
    }
}
