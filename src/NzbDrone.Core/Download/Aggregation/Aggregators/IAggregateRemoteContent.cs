using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Download.Aggregation.Aggregators
{
    public interface IAggregateRemoteContent
    {
        RemoteContent Aggregate(RemoteContent remoteContent);
    }
}
