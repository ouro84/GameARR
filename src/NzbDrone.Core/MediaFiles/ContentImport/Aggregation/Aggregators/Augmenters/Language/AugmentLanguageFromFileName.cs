using System.Linq;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ContentImport.Aggregation.Aggregators.Augmenters.Language
{
    public class AugmentLanguageFromFileName : IAugmentLanguage
    {
        public int Order => 1;
        public string Name => "FileName";

        public AugmentLanguageResult AugmentLanguage(LocalContent localContent, DownloadClientItem downloadClientItem)
        {
            var languages = localContent.FileContentInfo?.Criteria.Languages;

            if (languages == null)
            {
                return null;
            }

            foreach (var content in localContent.Contents)
            {
                var contentTitleLanguage = LanguageParser.ParseLanguages(content.Title);

                languages = languages.Except(contentTitleLanguage).ToList();
            }

            return new AugmentLanguageResult(languages, Confidence.Filename);
        }
    }
}
