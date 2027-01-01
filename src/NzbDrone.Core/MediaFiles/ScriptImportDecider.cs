using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Tags;

namespace NzbDrone.Core.MediaFiles
{
    public interface IImportScript
    {
        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalContent localContent, ContentFile contentFile, TransferMode mode);
    }

    public class ImportScriptService : IImportScript
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IProcessProvider _processProvider;
        private readonly IConfigService _configService;
        private readonly ITagRepository _tagRepository;
        private readonly IDiskProvider _diskProvider;
        private readonly IPlatformPathService _platformPathService;
        private readonly Logger _logger;

        public ImportScriptService(IProcessProvider processProvider,
                                   IConfigService configService,
                                   IConfigFileProvider configFileProvider,
                                   ITagRepository tagRepository,
                                   IDiskProvider diskProvider,
                                   IPlatformPathService platformPathService,
                                   Logger logger)
        {
            _processProvider = processProvider;
            _configService = configService;
            _configFileProvider = configFileProvider;
            _tagRepository = tagRepository;
            _diskProvider = diskProvider;
            _platformPathService = platformPathService;
            _logger = logger;
        }

        private static readonly Regex OutputRegex = new Regex(@"^(?:\[(?<mediaFile>MediaFile)\]\s?(?<fileName>.+)|\[MoveStatus\]\s?(?:(?<deferMove>DeferMove)|(?<moveComplete>MoveComplete)|(?<renameRequested>RenameRequested)))$", RegexOptions.Compiled);

        private ScriptImportInfo ProcessOutput(List<ProcessOutputLine> processOutputLines)
        {
            string mediaFile = null;
            var decision = ScriptImportDecision.MoveComplete;

            foreach (var line in processOutputLines)
            {
                var match = OutputRegex.Match(line.Content);

                if (match.Groups["mediaFile"].Success)
                {
                    if (mediaFile is not null)
                    {
                        throw new ScriptImportException("Script output contains multiple media files. Only one media file can be returned.");
                    }

                    mediaFile = match.Groups["fileName"].Value;

                    if (!_diskProvider.ElementExists(mediaFile))
                    {
                        throw new ScriptImportException("Script output contains non-existent media file: {0}", mediaFile);
                    }
                }
                else if (match.Groups["moveComplete"].Success)
                {
                    decision = ScriptImportDecision.MoveComplete;
                }
                else if (match.Groups["renameRequested"].Success)
                {
                    decision = ScriptImportDecision.RenameRequested;
                }
                else if (match.Groups["deferMove"].Success)
                {
                    decision = ScriptImportDecision.DeferMove;
                }
            }

            return new ScriptImportInfo(mediaFile, decision);
        }

        public ScriptImportDecision TryImport(string sourcePath, string destinationFilePath, LocalContent localContent, ContentFile contentFile, TransferMode mode)
        {
            var game = localContent.Game;
            var oldFiles = localContent.OldFiles;
            var downloadClientInfo = localContent.DownloadItem?.DownloadClientInfo;
            var downloadId = localContent.DownloadItem?.DownloadId;

            if (!_configService.UseScriptImport)
            {
                return ScriptImportDecision.DeferMove;
            }

            var environmentVariables = new StringDictionary();

            environmentVariables.Add("GameARR_SourcePath", sourcePath);
            environmentVariables.Add("GameARR_DestinationPath", destinationFilePath);

            environmentVariables.Add("GameARR_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("GameARR_ApplicationUrl", _configService.ApplicationUrl);
            environmentVariables.Add("GameARR_TransferMode", mode.ToString());

            environmentVariables.Add("GameARR_Game_Id", game.Id.ToString());
            environmentVariables.Add("GameARR_Game_Title", game.Title);
            environmentVariables.Add("GameARR_Game_TitleSlug", game.TitleSlug);
            environmentVariables.Add("GameARR_Game_IgdbId", game.IgdbId.ToString());
            environmentVariables.Add("GameARR_Game_Genres", string.Join("|", game.Genres));
            environmentVariables.Add("GameARR_Game_Tags", string.Join("|", _tagRepository.GetTags(game.Tags).Select(t => t.Label)));

            environmentVariables.Add("GameARR_ContentFile_ContentCount", localContent.Contents.Count.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentIds", string.Join(",", localContent.Contents.Select(e => e.Id)));
            environmentVariables.Add("GameARR_ContentFile_PlatformId", localContent.PlatformId.ToString());
            environmentVariables.Add("GameARR_ContentFile_ContentNumbers", string.Join(",", localContent.Contents.Select(e => e.ContentNumber)));
            environmentVariables.Add("GameARR_ContentFile_ContentReleaseDates", string.Join(",", localContent.Contents.Select(e => e.ReleaseDate)));
            environmentVariables.Add("GameARR_ContentFile_ContentTitles", string.Join("|", localContent.Contents.Select(e => e.Title)));
            environmentVariables.Add("GameARR_ContentFile_ContentOverviews", string.Join("|", localContent.Contents.Select(e => e.Overview)));
            environmentVariables.Add("GameARR_ContentFile_Criteria", localContent.Criteria?.GetSummary() ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_ReleaseGroup", localContent.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_SceneName", localContent.SceneName ?? string.Empty);
            environmentVariables.Add("GameARR_ContentFile_Languages", string.Join("|", localContent.Languages));

            environmentVariables.Add("GameARR_Download_Client", downloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Client_Type", downloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("GameARR_Download_Id", downloadId ?? string.Empty);

            environmentVariables.Add("GameARR_ContentFile_CustomFormat", string.Join("|", localContent.CustomFormats));
            environmentVariables.Add("GameARR_ContentFile_CustomFormatScore", localContent.CustomFormatScore.ToString());

            if (oldFiles.Any())
            {
                environmentVariables.Add("GameARR_DeletedRelativePaths", string.Join("|", oldFiles.Select(e => e.ContentFile.RelativePath)));
                environmentVariables.Add("GameARR_DeletedPaths", string.Join("|", oldFiles.Select(e => _platformPathService.GetPath(e.ContentFile))));
                environmentVariables.Add("GameARR_DeletedDateAdded", string.Join("|", oldFiles.Select(e => e.ContentFile.DateAdded)));
                environmentVariables.Add("GameARR_DeletedRecycleBinPaths", string.Join("|", oldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            _logger.Debug("Executing external script: {0}", _configService.ScriptImportPath);

            var previousElements = GetElements(contentFile.PlatformId);
            var processOutput = _processProvider.StartAndCapture(_configService.ScriptImportPath, $"\"{sourcePath}\" \"{destinationFilePath}\"", environmentVariables);

            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            if (processOutput.ExitCode != 0)
            {
                throw new ScriptImportException("Script exited with non-zero exit code: {0}", processOutput.ExitCode);
            }

            var scriptImportInfo = ProcessOutput(processOutput.Lines);

            // GameARR moves the game itself, to the destination that it gave to the script
            if (scriptImportInfo.Decision == ScriptImportDecision.DeferMove)
            {
                return ScriptImportDecision.DeferMove;
            }

            var mediaFile = scriptImportInfo.MediaFile ?? destinationFilePath;

            EnsureWrittenByScript(contentFile.PlatformId, mediaFile, previousElements);

            contentFile.RelativePath = _platformPathService.GetRelativePath(contentFile.PlatformId, mediaFile);
            contentFile.Path = mediaFile;

            if (scriptImportInfo.MediaFile != null)
            {
                contentFile.IsFolder = _diskProvider.FolderExists(mediaFile);
            }

            localContent.ScriptImported = true;

            if (scriptImportInfo.Decision == ScriptImportDecision.RenameRequested)
            {
                contentFile.Path = null;
            }

            return scriptImportInfo.Decision;
        }

        private HashSet<string> GetElements(int platformId)
        {
            var folder = _platformPathService.GetFolder(platformId);

            return _diskProvider.GetFiles(folder, false).Concat(_diskProvider.GetDirectories(folder)).Select(path => ElementName.GetKey(Path.GetFileName(path))).ToHashSet();
        }

        // The previous game is deleted once the script is done: the new one has to be there. An element that was
        // there before belongs to another game, or is not known.
        private void EnsureWrittenByScript(int platformId, string mediaFile, HashSet<string> previousElements)
        {
            if (!_diskProvider.ElementExists(mediaFile))
            {
                throw new ScriptImportException("The script did not import the game to: {0}", mediaFile);
            }

            if (previousElements.Contains(ElementName.GetKey(_platformPathService.GetRelativePath(platformId, mediaFile))))
            {
                throw new ScriptImportException("The script returned a file or a folder that was already in the library: {0}", mediaFile);
            }
        }
    }
}
