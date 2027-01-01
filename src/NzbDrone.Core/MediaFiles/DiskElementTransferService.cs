using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common;
using NzbDrone.Common.Crypto;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.MediaFiles
{
    public interface IDiskElementTransferService
    {
        void Transfer(string sourcePath, string destinationPath, TransferMode mode, IElementReplacement replacement = null, ElementLayout layout = null);
        bool TryRename(string sourcePath, string destinationPath);
        string SetAside(string path);
        bool PutBack(string asidePath, string path);
        void DeleteAside(string asidePath);
        bool IsInUse(string temporaryFolder);
    }

    // Moves or copies a whole game, be it a file or a folder. The game appears under its final name once
    // it is complete, and a source that had to be copied is deleted only after that.
    //
    // While it waits, a game keeps its own name inside a temporary folder, whose prefix tells what an
    // interruption leaves there:
    //   .copying-    a copy, maybe not complete: the source was not touched
    //   .importing-  a new game that was moved: maybe its only copy
    //   .replaced-   the previous game, or a game that is being renamed: maybe its only copy. It has the name that its
    //                row gives, and the next scan puts it back
    //   .deleting-   what is left of a game whose deletion had started, or a playlist that is being written
    public class DiskElementTransferService : IDiskElementTransferService
    {
        public const string CopyingPrefix = ".copying-";
        public const string ImportingPrefix = ".importing-";
        public const string ReplacedPrefix = ".replaced-";
        public const string DeletingPrefix = ".deleting-";

        private static readonly Regex TemporaryFolderRegex = new(@"^\.(?:copying|importing|replaced|deleting)-[0-9a-f]{16}$", RegexOptions.Compiled);

        private readonly IDiskProvider _diskProvider;
        private readonly IDiskTransferService _diskTransferService;
        private readonly Logger _logger;

        private readonly ConcurrentDictionary<string, bool> _foldersInUse = new(PathEqualityComparer.Instance);

        public DiskElementTransferService(IDiskProvider diskProvider, IDiskTransferService diskTransferService, Logger logger)
        {
            _diskProvider = diskProvider;
            _diskTransferService = diskTransferService;
            _logger = logger;
        }

        public static bool IsTemporaryFolder(string name)
        {
            return TemporaryFolderRegex.IsMatch(name);
        }

        public bool IsInUse(string temporaryFolder)
        {
            return _foldersInUse.ContainsKey(temporaryFolder);
        }

        public void Transfer(string sourcePath, string destinationPath, TransferMode mode, IElementReplacement replacement = null, ElementLayout layout = null)
        {
            sourcePath = sourcePath.GetCleanPath();
            destinationPath = destinationPath.GetCleanPath();

            EnsureFolderExists(destinationPath.GetParentPath());

            var replacedPaths = replacement?.Paths ?? [];

            // Without case sensitivity the destination is the source itself: only Place can tell
            var changesOnlyCase = sourcePath.PathEquals(destinationPath, StringComparison.InvariantCultureIgnoreCase);

            if (!changesOnlyCase)
            {
                if (IsTaken(destinationPath) && !replacedPaths.Any(path => path.PathEquals(destinationPath)))
                {
                    throw new DestinationAlreadyExistsException($"Destination {destinationPath} already exists.");
                }

                if (sourcePath.IsParentPath(destinationPath))
                {
                    throw new IOException($"Destination cannot be a child of the source [{sourcePath}] => [{destinationPath}]");
                }
            }

            _logger.Debug("{0} [{1}] > [{2}]", mode, sourcePath, destinationPath);

            var needsPlaylist = layout?.IsReady(Path.GetFileName(destinationPath)) == false;

            if (mode == TransferMode.Move && replacement == null && !changesOnlyCase && !needsPlaylist)
            {
                DeleteEmptyFolder(destinationPath);

                if (TryRename(sourcePath, destinationPath))
                {
                    return;
                }
            }

            var arrival = Prepare(sourcePath, destinationPath, mode);

            try
            {
                if (needsPlaylist)
                {
                    PreparePlaylist(arrival, layout, Path.GetFileName(destinationPath));
                }

                replacement?.Remove();
                Place(arrival, destinationPath);
                replacement?.Confirm();
            }
            catch
            {
                Undo(arrival);

                throw;
            }

            Release(arrival.TemporaryFolder);

            if (mode == TransferMode.Move && !arrival.IsMoved)
            {
                DeleteSource(sourcePath, destinationPath);
            }
        }

        // Renaming keeps the game complete at any time. False means that nothing changed on disk.
        public bool TryRename(string sourcePath, string destinationPath)
        {
            // The system would copy a file to another disk under its final name
            if (_diskProvider.FileExists(sourcePath) && !AreOnSameDisk(sourcePath, destinationPath))
            {
                return false;
            }

            try
            {
                Rename(sourcePath, destinationPath);

                return true;
            }
            catch (IOException ex) when (_diskProvider.FolderExists(sourcePath) && !Exists(destinationPath))
            {
                _logger.Debug(ex, "Unable to rename [{0}] to [{1}]", sourcePath, destinationPath);

                return false;
            }
        }

        // The rename fails when a file of the game is open on Windows, before anything is lost
        public string SetAside(string path)
        {
            var folder = CreateTemporaryFolder(path.GetParentPath(), ReplacedPrefix);
            var asidePath = Path.Combine(folder, Path.GetFileName(path));

            try
            {
                Rename(path, asidePath);
            }
            catch
            {
                Release(folder);

                throw;
            }

            _logger.Debug("[{0}] was set aside in [{1}]", path, asidePath);

            return asidePath;
        }

        public bool PutBack(string asidePath, string path)
        {
            try
            {
                if (IsTaken(path))
                {
                    throw new DestinationAlreadyExistsException($"Destination {path} already exists.");
                }

                EnsureFolderExists(path.GetParentPath());
                DeleteEmptyFolder(path);
                Rename(asidePath, path);
                _logger.Warn("The game was put back: {0}", path);

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "The game could not be put back to [{0}], it is in [{1}]", path, asidePath);

                return false;
            }
            finally
            {
                Release(asidePath.GetParentPath());
            }
        }

        public void DeleteAside(string asidePath)
        {
            var folder = asidePath.GetParentPath();
            var deletedFolder = Path.Combine(folder.GetParentPath(), DeletingPrefix + Path.GetFileName(folder)[ReplacedPrefix.Length..]);

            try
            {
                _diskProvider.MoveFolder(folder, deletedFolder);
                _diskProvider.DeleteFolder(deletedFolder, true);
            }
            catch (Exception ex)
            {
                var remainingFolder = _diskProvider.FolderExists(folder) ? folder : deletedFolder;

                _logger.Warn(ex, "The game could not be deleted, what remains of it is in [{0}]", remainingFolder);
            }
            finally
            {
                _foldersInUse.TryRemove(folder, out _);
            }
        }

        private Arrival Prepare(string sourcePath, string destinationPath, TransferMode mode)
        {
            var name = Path.GetFileName(destinationPath);
            var parent = destinationPath.GetParentPath();

            if (mode == TransferMode.Move)
            {
                // The game of a rename is still linked under its previous name, until it has the new one
                var isRename = sourcePath.GetParentPath().PathEquals(parent);
                var folder = CreateTemporaryFolder(parent, isRename ? ReplacedPrefix : ImportingPrefix);
                var path = Path.Combine(folder, isRename ? Path.GetFileName(sourcePath) : name);

                try
                {
                    if (TryRename(sourcePath, path))
                    {
                        return new Arrival(sourcePath, folder, path, true);
                    }
                }
                catch
                {
                    Release(folder);

                    throw;
                }

                Release(folder);
            }

            return Copy(sourcePath, parent, name, mode == TransferMode.Move ? TransferMode.Copy : mode);
        }

        private Arrival Copy(string sourcePath, string parent, string name, TransferMode mode)
        {
            EnsureFolderExists(parent);

            var folder = Path.Combine(parent, CopyingPrefix + HashConverter.GetHash(sourcePath + "|" + name).ToHexString()[..16]);
            var path = Path.Combine(folder, name);

            _foldersInUse[folder] = true;

            try
            {
                if (_diskProvider.FolderExists(folder))
                {
                    // The name comes from the source, which is still there
                    _logger.Warn("Deleting an unfinished copy of [{0}]: {1}", sourcePath, folder);
                    _diskProvider.DeleteFolder(folder, true);
                }

                _diskProvider.CreateFolder(folder);

                if (_diskProvider.FolderExists(sourcePath))
                {
                    CopyFolder(sourcePath, path, mode);
                }
                else
                {
                    _diskTransferService.TransferFile(sourcePath, path, mode);
                }
            }
            catch
            {
                DeleteCopy(path);
                Release(folder);

                throw;
            }

            return new Arrival(sourcePath, folder, path, false);
        }

        // Every file has to be there: unlike DiskTransferService.TransferFolder, no name is skipped
        private void CopyFolder(string sourcePath, string targetPath, TransferMode mode)
        {
            _diskProvider.CreateFolder(targetPath);

            foreach (var file in _diskProvider.GetFileInfos(sourcePath))
            {
                _diskTransferService.TransferFile(file.FullName, Path.Combine(targetPath, file.Name), mode);
            }

            foreach (var folder in _diskProvider.GetDirectoryInfos(sourcePath))
            {
                CopyFolder(folder.FullName, Path.Combine(targetPath, folder.Name), mode);
            }
        }

        // Before the game leaves the temporary folder. Its files may be hard links to those of the download: a file of the
        // game is renamed, never written.
        private void PreparePlaylist(Arrival arrival, ElementLayout layout, string name)
        {
            var path = Path.Combine(arrival.CurrentPath, name);

            if (Exists(path))
            {
                throw new DestinationAlreadyExistsException($"The game already has a file or a folder named '{name}'.");
            }

            if (layout.NewPlaylist == null)
            {
                _diskProvider.MoveFile(Path.Combine(arrival.CurrentPath, layout.PlaylistName), path);
                arrival.PreviousPlaylistName = layout.PlaylistName;
            }
            else
            {
                WritePlaylist(path, layout.NewPlaylist, arrival.TemporaryFolder.GetParentPath());
            }

            arrival.PlaylistName = name;
        }

        // It is written outside of the game: an interruption leaves no part of a playlist in it, and the next scan deletes
        // the temporary folder
        private void WritePlaylist(string path, string text, string parent)
        {
            var folder = CreateTemporaryFolder(parent, DeletingPrefix);
            var draftPath = Path.Combine(folder, Path.GetFileName(path));

            try
            {
                _diskProvider.WriteAllText(draftPath, text);
                _diskProvider.MoveFile(draftPath, path);
            }
            finally
            {
                DeleteCopy(draftPath);
                Release(folder);
            }
        }

        // The source was moved: it gets back the files that it had
        private void UndoPlaylist(Arrival arrival)
        {
            if (arrival.PlaylistName == null)
            {
                return;
            }

            var path = Path.Combine(arrival.CurrentPath, arrival.PlaylistName);

            try
            {
                if (arrival.PreviousPlaylistName != null)
                {
                    _diskProvider.MoveFile(path, Path.Combine(arrival.CurrentPath, arrival.PreviousPlaylistName));
                }
                else
                {
                    _diskProvider.DeleteFile(path);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "The playlist of the game could not be put back as it was: {0}", path);
            }
        }

        private void Place(Arrival arrival, string destinationPath)
        {
            if (IsTaken(destinationPath))
            {
                throw new DestinationAlreadyExistsException($"Destination {destinationPath} already exists.");
            }

            DeleteEmptyFolder(destinationPath);
            Rename(arrival.CurrentPath, destinationPath);
            arrival.CurrentPath = destinationPath;
        }

        private void Undo(Arrival arrival)
        {
            if (!arrival.IsMoved)
            {
                DeleteCopy(arrival.CurrentPath);
                _logger.Warn("The new game was not imported, it is still in [{0}]", arrival.SourcePath);
            }
            else
            {
                UndoPlaylist(arrival);

                try
                {
                    Rename(arrival.CurrentPath, arrival.SourcePath);
                    _logger.Warn("The new game was not imported, it was put back to [{0}]", arrival.SourcePath);
                }
                catch (Exception ex)
                {
                    _logger.Error(ex, "The new game could not be put back to [{0}], it is in [{1}]", arrival.SourcePath, arrival.CurrentPath);
                }
            }

            Release(arrival.TemporaryFolder);
        }

        // Only ever called with a path that this service has just written, while the source is untouched
        private void DeleteCopy(string path)
        {
            try
            {
                if (_diskProvider.FolderExists(path))
                {
                    _diskProvider.DeleteFolder(path, true);
                }
                else if (_diskProvider.FileExists(path))
                {
                    _diskProvider.DeleteFile(path);
                }
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to delete the unfinished copy: {0}", path);
            }
        }

        private void DeleteSource(string sourcePath, string destinationPath)
        {
            try
            {
                if (_diskProvider.FolderExists(sourcePath))
                {
                    _diskProvider.DeleteFolder(sourcePath, true);
                }
                else
                {
                    _diskProvider.DeleteFile(sourcePath);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "[{0}] was copied to [{1}], but the source could not be deleted", sourcePath, destinationPath);
            }
        }

        // Creating it would hide that a disk is not plugged in, and fill the disk that holds its mount point
        private void EnsureFolderExists(string folder)
        {
            if (!_diskProvider.FolderExists(folder))
            {
                throw new DirectoryNotFoundException($"Folder {folder} does not exist.");
            }
        }

        private string CreateTemporaryFolder(string parent, string prefix)
        {
            EnsureFolderExists(parent);

            var folder = Path.Combine(parent, prefix + Guid.NewGuid().ToString("N")[..16]);

            _foldersInUse[folder] = true;

            try
            {
                _diskProvider.CreateFolder(folder);
            }
            catch
            {
                _foldersInUse.TryRemove(folder, out _);

                throw;
            }

            return folder;
        }

        // A temporary folder that still holds something is left as it is
        private void Release(string temporaryFolder)
        {
            DeleteEmptyFolder(temporaryFolder);
            _foldersInUse.TryRemove(temporaryFolder, out _);
        }

        private void DeleteEmptyFolder(string path)
        {
            try
            {
                if (_diskProvider.FolderExists(path) && _diskProvider.FolderEmpty(path))
                {
                    _diskProvider.DeleteFolder(path, false);
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Unable to delete the empty folder: {0}", path);
            }
        }

        private void Rename(string sourcePath, string destinationPath)
        {
            if (_diskProvider.FileExists(sourcePath))
            {
                _diskProvider.MoveFile(sourcePath, destinationPath);
            }
            else
            {
                _diskProvider.MoveFolder(sourcePath, destinationPath);
            }
        }

        private bool Exists(string path)
        {
            return _diskProvider.FileExists(path) || _diskProvider.FolderExists(path);
        }

        private bool IsTaken(string path)
        {
            return _diskProvider.FileExists(path) || (_diskProvider.FolderExists(path) && !_diskProvider.FolderEmpty(path));
        }

        private bool AreOnSameDisk(string firstPath, string secondPath)
        {
            var firstMount = _diskProvider.GetMount(firstPath);
            var secondMount = _diskProvider.GetMount(secondPath);

            if (firstMount != null && secondMount != null)
            {
                return firstMount.RootDirectory == secondMount.RootDirectory;
            }

            // A network share on Windows has no mount
            return firstMount == null && secondMount == null &&
                   _diskProvider.GetPathRoot(firstPath).EqualsIgnoreCase(_diskProvider.GetPathRoot(secondPath));
        }

        private class Arrival
        {
            public Arrival(string sourcePath, string temporaryFolder, string currentPath, bool isMoved)
            {
                SourcePath = sourcePath;
                TemporaryFolder = temporaryFolder;
                CurrentPath = currentPath;
                IsMoved = isMoved;
            }

            public string SourcePath { get; }
            public string TemporaryFolder { get; }
            public string CurrentPath { get; set; }
            public bool IsMoved { get; }

            // Null while the files of the game are those of the source
            public string PlaylistName { get; set; }

            // Null when the playlist was written
            public string PreviousPlaylistName { get; set; }
        }
    }
}
