using System.Collections.Generic;
using System.Linq;
using System.Net;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUserUnlinkedElementService
    {
        void Unlink(ContentFile contentFile);
        bool IsUnlinked(int platformId, string name);
        void Clean(PlatformFolder folder);
    }

    // Undoes a wrong link. The disk is never changed, and the element waits for a choice of the user: its name would
    // make the next scan link it to the same Game.
    public class UserUnlinkedElementService : IUserUnlinkedElementService, IHandle<ContentFileAddedEvent>
    {
        private readonly IUserUnlinkedElementRepository _repository;
        private readonly IMediaFileService _mediaFileService;
        private readonly IPlatformPathService _platformPathService;
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public UserUnlinkedElementService(IUserUnlinkedElementRepository repository,
                                          IMediaFileService mediaFileService,
                                          IPlatformPathService platformPathService,
                                          IDiskProvider diskProvider,
                                          Logger logger)
        {
            _repository = repository;
            _mediaFileService = mediaFileService;
            _platformPathService = platformPathService;
            _diskProvider = diskProvider;
            _logger = logger;
        }

        // The message of each refusal is shown to the user
        public void Unlink(ContentFile contentFile)
        {
            var refusal = FindRefusal(contentFile);

            if (refusal != null)
            {
                _logger.Warn("'{0}' was not unlinked. {1}", contentFile.RelativePath, refusal);
                throw new NzbDroneClientException(HttpStatusCode.Conflict, "'{0}' was not unlinked. {1}", contentFile.RelativePath, refusal);
            }

            // First, or a scan that runs at the same time could link the element again
            if (!IsUnlinked(contentFile.PlatformId, contentFile.RelativePath))
            {
                _repository.Insert(new UserUnlinkedElement { PlatformId = contentFile.PlatformId, Name = contentFile.RelativePath });
            }

            _mediaFileService.Delete(contentFile, DeleteMediaFileReason.Unlinked);

            _logger.Info("Unlinked '{0}', which stays where it is", contentFile.Path);
        }

        public bool IsUnlinked(int platformId, string name)
        {
            return Find(platformId, name).Any();
        }

        // Forgets the elements that are no longer on disk
        public void Clean(PlatformFolder folder)
        {
            var missingElements = _repository.GetByPlatform(folder.PlatformId)
                .Where(element => !_diskProvider.ElementExists(_platformPathService.GetPath(element.PlatformId, element.Name)))
                .ToList();

            // Asked last, as a disk that is unplugged loses all its files at once. An empty folder can be used when no Game
            // has a file in it, and its disk may still be unplugged.
            if (missingElements.Empty() || _platformPathService.FindUnusableReason(folder.PlatformId) != null || _diskProvider.FolderEmpty(folder.Path))
            {
                return;
            }

            _logger.Debug("No longer in the folder of {0}: {1}", folder.PlatformName, string.Join(", ", missingElements.Select(element => element.Name)));
            _repository.DeleteMany(missingElements);
        }

        // The user has chosen a Game for it
        public void Handle(ContentFileAddedEvent message)
        {
            _repository.DeleteMany(Find(message.ContentFile.PlatformId, message.ContentFile.RelativePath));
        }

        // The element may be away for a moment, while another one replaces it
        private string FindRefusal(ContentFile contentFile)
        {
            var unusableReason = _platformPathService.FindUnusableReason(contentFile.PlatformId);

            if (unusableReason != null)
            {
                return unusableReason;
            }

            return _platformPathService.TryGetPath(contentFile, out var path) && _diskProvider.ElementExists(path)
                ? null
                : "It is not in the folder of its platform";
        }

        private List<UserUnlinkedElement> Find(int platformId, string name)
        {
            var key = ElementName.GetKey(name);

            return _repository.GetByPlatform(platformId).Where(element => ElementName.GetKey(element.Name) == key).ToList();
        }
    }
}
