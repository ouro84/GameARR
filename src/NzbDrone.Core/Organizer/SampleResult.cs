using System.Collections.Generic;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public class SampleResult
    {
        public string FileName { get; set; }
        public Game Series { get; set; }
        public List<Content> Episodes { get; set; }
        public ContentFile ContentFile { get; set; }
    }
}
