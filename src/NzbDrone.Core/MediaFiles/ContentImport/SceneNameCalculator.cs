using System.IO;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport
{
    public static class SceneNameCalculator
    {
        public static string GetSceneName(LocalContent localContent)
        {
            var otherVideoFiles = localContent.OtherVideoFiles;
            var downloadClientInfo = localContent.DownloadClientContentInfo;

            if (!otherVideoFiles && downloadClientInfo != null && !downloadClientInfo.FullPort)
            {
                return FileExtensions.RemoveFileExtension(downloadClientInfo.ReleaseTitle);
            }

            var fileName = Path.GetFileNameWithoutExtension(localContent.Path.CleanFilePath());

            if (SceneChecker.IsSceneTitle(fileName))
            {
                return fileName;
            }

            var folderTitle = localContent.FolderContentInfo?.ReleaseTitle;

            if (!otherVideoFiles &&
                localContent.FolderContentInfo?.FullPort == false &&
                folderTitle.IsNotNullOrWhiteSpace() &&
                SceneChecker.IsSceneTitle(folderTitle))
            {
                return folderTitle;
            }

            return null;
        }
    }
}
