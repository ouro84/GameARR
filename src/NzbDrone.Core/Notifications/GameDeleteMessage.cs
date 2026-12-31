using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class GameDeleteMessage
    {
        public string Message { get; set; }
        public Game Game { get; set; }
        public bool DeletedFiles { get; set; }

        // What leaves the disk with the game, empty when its files are kept
        public List<ContentFile> ContentFiles { get; set; }
        public string DeletedFilesMessage { get; set; }

        public override string ToString()
        {
            return Message;
        }

        public GameDeleteMessage(Game game, List<ContentFile> contentFiles, bool deleteFiles)
        {
            Game = game;
            ContentFiles = contentFiles;
            DeletedFiles = deleteFiles;
            DeletedFilesMessage = GetDeletedFilesMessage();
            Message = game.Title + " - " + DeletedFilesMessage;
        }

        // Sent before the deletion, which may take a long time
        private string GetDeletedFilesMessage()
        {
            if (!DeletedFiles)
            {
                return "Game removed, files were not deleted";
            }

            return ContentFiles.Any()
                ? "Game removed, deleting from the disk: " + string.Join(", ", ContentFiles.Select(f => f.RelativePath))
                : "Game removed, nothing to delete from the disk";
        }
    }
}
