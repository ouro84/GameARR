using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Platforms;

public interface IPlatformService
{
    Platform GetById(int id);
    Platform FindByKey(string key);
    Platform FindByIgdbId(int igdbId);
}

public class PlatformService : IPlatformService, IHandle<ApplicationStartedEvent>
{
    private readonly IPlatformRepository _repository;
    private readonly Logger _logger;

    public PlatformService(IPlatformRepository repository, Logger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public Platform GetById(int id)
    {
        return _repository.Get(id);
    }

    public Platform FindByKey(string key)
    {
        return _repository.All().SingleOrDefault(p => p.Key == key);
    }

    public Platform FindByIgdbId(int igdbId)
    {
        return _repository.All().SingleOrDefault(p => p.IgdbIds.Contains(igdbId));
    }

    public void Handle(ApplicationStartedEvent message)
    {
        _logger.Debug("Setting up platforms");

        // Stored Platforms are never deleted: Contents may designate them.
        var stored = _repository.All().ToDictionary(p => p.Key);
        var inserts = new List<Platform>();
        var updates = new List<Platform>();

        foreach (var definition in PlatformCatalog.All)
        {
            var platform = stored.GetValueOrDefault(definition.Key) ?? new Platform { Key = definition.Key };

            platform.Name = definition.Name;
            platform.IgdbIds = definition.IgdbIds.ToList();

            (platform.Id == 0 ? inserts : updates).Add(platform);
        }

        _repository.InsertMany(inserts);
        _repository.UpdateMany(updates);
    }
}
