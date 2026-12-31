using System;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Platforms;

public interface IPlatformPathService
{
    string GetPath(ContentFile file);
    string GetPath(int platformId, string relativePath);
    bool TryGetPath(ContentFile file, out string path);
    string GetFolder(int platformId);
    string GetRelativePath(int platformId, string path);
    PlatformFolder FindByElementPath(string path);
    PlatformFolderState GetState(int platformId);
    string FindUnusableReason(int platformId);
    void EnsureUsable(int platformId);
}

// The only place that gives the full path of what a Content has on disk: an element of the folder of its
// Platform, at the first level. The folder is shared by all the Games of the Platform.
public class PlatformPathService : IPlatformPathService
{
    private readonly IPlatformService _platformService;
    private readonly IMediaFileRepository _mediaFileRepository;
    private readonly IDiskProvider _diskProvider;
    private readonly Logger _logger;

    // The repository, as the service of the files needs these paths
    public PlatformPathService(IPlatformService platformService, IMediaFileRepository mediaFileRepository, IDiskProvider diskProvider, Logger logger)
    {
        _platformService = platformService;
        _mediaFileRepository = mediaFileRepository;
        _diskProvider = diskProvider;
        _logger = logger;
    }

    public string GetPath(ContentFile file)
    {
        return GetPath(file.PlatformId, file.RelativePath);
    }

    public string GetPath(int platformId, string relativePath)
    {
        var folder = GetFolder(platformId);

        if (!ElementName.IsValid(relativePath))
        {
            throw new PlatformFolderException($"'{relativePath}' is not the name of a file or a folder of '{folder}'");
        }

        return Path.Combine(folder, relativePath);
    }

    public bool TryGetPath(ContentFile file, out string path)
    {
        var folder = FindFolder(file.PlatformId);

        path = folder != null && ElementName.IsValid(file.RelativePath) ? Path.Combine(folder.Path, file.RelativePath) : null;

        return path != null;
    }

    public string GetFolder(int platformId)
    {
        return FindFolder(platformId)?.Path ?? throw new PlatformFolderException(GetNotSetReason(platformId));
    }

    public string GetRelativePath(int platformId, string path)
    {
        var folder = GetFolder(platformId);
        var relativePath = folder.IsParentPath(path) ? folder.GetRelativePath(path) : null;

        if (!ElementName.IsValid(relativePath))
        {
            throw new PlatformFolderException($"'{path}' is not directly in the folder of its platform, '{folder}'");
        }

        return relativePath;
    }

    public PlatformFolder FindByElementPath(string path)
    {
        return _platformService.GetFolders().FirstOrDefault(folder => folder.Path.IsParentPath(path));
    }

    public PlatformFolderState GetState(int platformId)
    {
        var folder = FindFolder(platformId);

        if (folder == null)
        {
            return PlatformFolderState.NotSet;
        }

        try
        {
            if (!folder.Path.IsPathValid(PathValidationType.CurrentOs) || !_diskProvider.FolderExists(folder.Path))
            {
                return PlatformFolderState.Missing;
            }

            return _diskProvider.FolderEmpty(folder.Path) && _mediaFileRepository.GetFilesByPlatform(platformId).Any()
                ? PlatformFolderState.Unplugged
                : PlatformFolderState.Usable;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot be read says nothing about what it holds
            _logger.Warn(ex, "Unable to read the folder of {0}: {1}", folder.PlatformName, folder.Path);

            return PlatformFolderState.Missing;
        }
    }

    // Null when the folder can be used
    public string FindUnusableReason(int platformId)
    {
        return GetState(platformId) switch
        {
            PlatformFolderState.Usable => null,
            PlatformFolderState.NotSet => GetNotSetReason(platformId),
            PlatformFolderState.Missing => $"The folder of {FindFolder(platformId)?.PlatformName} does not exist or cannot be read: '{FindFolder(platformId)?.Path}'",
            _ => $"The folder of {FindFolder(platformId)?.PlatformName} is empty, its disk may not be plugged in: '{FindFolder(platformId)?.Path}'"
        };
    }

    public void EnsureUsable(int platformId)
    {
        var reason = FindUnusableReason(platformId);

        if (reason != null)
        {
            throw new PlatformFolderException(reason);
        }
    }

    private PlatformFolder FindFolder(int platformId)
    {
        return _platformService.GetFolders().FirstOrDefault(folder => folder.PlatformId == platformId && folder.Path.IsNotNullOrWhiteSpace());
    }

    private string GetNotSetReason(int platformId)
    {
        return $"No folder is set for {_platformService.GetById(platformId)?.Name ?? $"the platform {platformId}"}: choose it in Settings, Profiles";
    }
}
