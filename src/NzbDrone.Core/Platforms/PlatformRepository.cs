using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Platforms;

public interface IPlatformRepository : IBasicRepository<Platform>
{
    Platform FindByKey(string key);
}

public class PlatformRepository : BasicRepository<Platform>, IPlatformRepository
{
    private readonly ICustomFormatService _customFormatService;

    public PlatformRepository(IMainDatabase database, IEventAggregator eventAggregator, ICustomFormatService customFormatService)
        : base(database, eventAggregator)
    {
        _customFormatService = customFormatService;
    }

    public Platform FindByKey(string key)
    {
        return Query(p => p.Key == key).SingleOrDefault();
    }

    // The database only holds the id of a custom format
    protected override List<Platform> Query(SqlBuilder builder)
    {
        var customFormats = _customFormatService.All().ToDictionary(c => c.Id);
        var platforms = base.Query(builder);

        foreach (var profile in platforms.Select(p => p.PreferenceProfile))
        {
            profile.CustomFormatItems = profile.CustomFormatItems.Where(i => customFormats.ContainsKey(i.Format.Id)).ToList();
            profile.CustomFormatItems.ForEach(i => i.Format = customFormats[i.Format.Id]);
        }

        return platforms;
    }
}
