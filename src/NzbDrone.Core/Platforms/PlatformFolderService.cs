using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Platforms;

public interface IPlatformFolderService
{
    PlatformFolder FindHeldBy(string path);
    PlatformFolderConflict FindOverlap(string path);
    PlatformFolderConflict FindConflict(int platformId, string path);
}

// Everything in the folder of a Platform is the library: these answers guard what deletes or moves folders
public class PlatformFolderService : IPlatformFolderService
{
    private readonly IPlatformService _platformService;
    private readonly IGameService _gameService;
    private readonly IConfigService _configService;
    private readonly IAppFolderInfo _appFolderInfo;

    public PlatformFolderService(IPlatformService platformService, IGameService gameService, IConfigService configService, IAppFolderInfo appFolderInfo)
    {
        _platformService = platformService;
        _gameService = gameService;
        _configService = configService;
        _appFolderInfo = appFolderInfo;
    }

    // The folder of a Platform that would go away with this path
    public PlatformFolder FindHeldBy(string path)
    {
        var osPath = new OsPath(path);

        return _platformService.GetFolders().FirstOrDefault(folder => osPath.Contains(new OsPath(folder.Path)));
    }

    // The same folder, one that holds it or one inside it
    public PlatformFolderConflict FindOverlap(string path)
    {
        return FindOverlap(path, _platformService.GetFolders());
    }

    // What forbids this folder for this Platform
    public PlatformFolderConflict FindConflict(int platformId, string path)
    {
        return FindOverlap(path, _platformService.GetFolders().Where(folder => folder.PlatformId != platformId)) ??
               GetReservedFolders().Select(folder => Compare(path, folder.Name, folder.Path)).FirstOrDefault(conflict => conflict != null) ??
               FindGameThatHolds(path);
    }

    private static PlatformFolderConflict FindOverlap(string path, IEnumerable<PlatformFolder> folders)
    {
        return folders.Select(folder => Compare(path, $"the folder of {folder.PlatformName}", folder.Path)).FirstOrDefault(conflict => conflict != null);
    }

    private IEnumerable<(string Name, string Path)> GetReservedFolders()
    {
        yield return ("the recycling bin", _configService.RecycleBin);
        yield return ("the data folder of the application", _appFolderInfo.AppDataFolder);
        yield return ("the folder of the application", _appFolderInfo.StartUpFolder);

        foreach (var systemFolder in SystemFolders.GetSystemFolders())
        {
            yield return ("a system folder", systemFolder);
        }
    }

    // Deleting this Game would delete the folder. The Games inside the folder are fine.
    private PlatformFolderConflict FindGameThatHolds(string path)
    {
        var osPath = new OsPath(path);

        return _gameService.GetAllGamePaths().Values
            .Where(gamePath => new OsPath(gamePath).Contains(osPath))
            .Select(gamePath => Compare(path, "the folder of a game", gamePath))
            .FirstOrDefault();
    }

    // OsPath compares whole names, and gives false for a path that is empty or not absolute
    private static PlatformFolderConflict Compare(string path, string name, string otherPath)
    {
        var osPath = new OsPath(path);
        var otherOsPath = new OsPath(otherPath);
        var holdsOther = osPath.Contains(otherOsPath);
        var isInsideOther = otherOsPath.Contains(osPath);

        if (!holdsOther && !isInsideOther)
        {
            return null;
        }

        var relationship = holdsOther && isInsideOther ? "the same as" : holdsOther ? "a parent of" : "inside";

        return new PlatformFolderConflict(relationship, name, otherPath);
    }
}
