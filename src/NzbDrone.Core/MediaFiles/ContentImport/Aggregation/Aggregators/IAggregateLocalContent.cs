using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators
{
    public interface IAggregateLocalContent
    {
        int Order { get; }
        LocalContent Aggregate(LocalContent localContent, DownloadClientItem downloadClientItem);
    }
}
