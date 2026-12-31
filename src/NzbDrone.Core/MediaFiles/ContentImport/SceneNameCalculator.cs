using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport
{
    public static class SceneNameCalculator
    {
        public static string GetSceneName(LocalContent localContent)
        {
            var downloadClientInfo = localContent.DownloadClientContentInfo;

            if (downloadClientInfo != null)
            {
                return FileExtensions.RemoveFileExtension(downloadClientInfo.ReleaseTitle);
            }

            var fileName = localContent.GetNameOnDisk();

            if (SceneChecker.IsSceneTitle(fileName))
            {
                return fileName;
            }

            var folderTitle = localContent.FolderContentInfo?.ReleaseTitle;

            if (folderTitle.IsNotNullOrWhiteSpace() && SceneChecker.IsSceneTitle(folderTitle))
            {
                return folderTitle;
            }

            return null;
        }
    }
}
