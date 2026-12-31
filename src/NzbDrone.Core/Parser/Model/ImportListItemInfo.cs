using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Parser.Model
{
    public class ImportListItemInfo : ModelBase
    {
        public int ImportListId { get; set; }
        public string ImportList { get; set; }
        public string Title { get; set; }
        public int Year { get; set; }
        public int IgdbId { get; set; }
        public DateTime ReleaseDate { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}] {1}", ReleaseDate, Title);
        }
    }
}
