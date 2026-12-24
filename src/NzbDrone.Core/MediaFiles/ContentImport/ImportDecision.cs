using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport
{
    public class ImportDecision
    {
        public LocalContent LocalContent { get; private set; }
        public IEnumerable<ImportRejection> Rejections { get; private set; }

        public bool Approved => Rejections.Empty();

        public ImportDecision(LocalContent localContent, params ImportRejection[] rejections)
        {
            LocalContent = localContent;
            Rejections = rejections.ToList();
        }
    }
}
