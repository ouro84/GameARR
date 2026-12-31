using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.CustomFormats.Events;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Profiles.Preferences;

namespace NzbDrone.Core.Platforms;

public interface IPlatformService
{
    List<Platform> All();
    Platform GetById(int id);
    Platform FindByKey(string key);
    Platform FindByIgdbId(int igdbId);
    IEnumerable<PlatformFolder> GetFolders();
    Platform Update(Platform platform);
}

public class PlatformService : IPlatformService, IHandle<ApplicationStartedEvent>, IHandle<CustomFormatAddedEvent>, IHandle<CustomFormatDeletedEvent>
{
    private readonly IPlatformRepository _repository;
    private readonly ICustomFormatService _customFormatService;
    private readonly IEventAggregator _eventAggregator;
    private readonly Logger _logger;

    public PlatformService(IPlatformRepository repository, ICustomFormatService customFormatService, IEventAggregator eventAggregator, Logger logger)
    {
        _repository = repository;
        _customFormatService = customFormatService;
        _eventAggregator = eventAggregator;
        _logger = logger;
    }

    public List<Platform> All()
    {
        return _repository.All().ToList();
    }

    public Platform Update(Platform platform)
    {
        var updated = _repository.Update(platform);

        _eventAggregator.PublishEvent(new PreferenceProfilesUpdatedEvent());

        return updated;
    }

    public Platform GetById(int id)
    {
        return _repository.Get(id);
    }

    public Platform FindByKey(string key)
    {
        return _repository.FindByKey(key);
    }

    public Platform FindByIgdbId(int igdbId)
    {
        return _repository.All().SingleOrDefault(p => p.IgdbIds.Contains(igdbId));
    }

    public IEnumerable<PlatformFolder> GetFolders()
    {
        return _repository.GetFolders();
    }

    public void Handle(ApplicationStartedEvent message)
    {
        _logger.Debug("Setting up platforms");

        // Stored Platforms are never deleted: Contents may designate them.
        var stored = _repository.All().ToDictionary(p => p.Key);
        var customFormats = _customFormatService.All();
        var inserts = new List<Platform>();
        var updates = new List<Platform>();

        foreach (var definition in PlatformCatalog.All)
        {
            var platform = stored.GetValueOrDefault(definition.Key) ?? new Platform { Key = definition.Key };

            platform.Name = definition.Name;
            platform.IgdbIds = definition.IgdbIds.ToList();

            if (platform.Id == 0)
            {
                platform.PreferenceProfile = PreferenceProfile.CreateDefault(definition);
                inserts.Add(platform);
            }
            else
            {
                platform.PreferenceProfile.AddMissingValues(definition);
                updates.Add(platform);
            }

            platform.PreferenceProfile.AddMissingCustomFormats(customFormats);
        }

        _repository.InsertMany(inserts);
        _repository.UpdateMany(updates);
    }

    public void Handle(CustomFormatAddedEvent message)
    {
        var platforms = All();

        platforms.ForEach(p => p.PreferenceProfile.AddMissingCustomFormats([message.CustomFormat]));

        _repository.UpdateMany(platforms);
        _eventAggregator.PublishEvent(new PreferenceProfilesUpdatedEvent());
    }

    public void Handle(CustomFormatDeletedEvent message)
    {
        var platforms = All();

        foreach (var profile in platforms.Select(p => p.PreferenceProfile))
        {
            profile.CustomFormatItems.RemoveAll(i => i.Format.Id == message.CustomFormat.Id);

            // Without custom formats, no release would reach the minimum score
            if (profile.CustomFormatItems.Empty())
            {
                profile.MinCustomFormatScore = 0;
            }
        }

        _repository.UpdateMany(platforms);
        _eventAggregator.PublishEvent(new PreferenceProfilesUpdatedEvent());
    }
}
