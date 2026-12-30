using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Instrumentation.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Platforms;

namespace NzbDrone.Core.DecisionEngine
{
    public interface IMakeDownloadDecision
    {
        List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false);
        List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase);
    }

    public class DownloadDecisionMaker : IMakeDownloadDecision
    {
        // Newznab: PC/0day (software), PC/Mobile-iOS and PC/Mobile-Android
        private static readonly int[] NotAGameCategories = [4010, 4060, 4070];

        private readonly IEnumerable<IDownloadDecisionEngineSpecification> _specifications;
        private readonly IParsingService _parsingService;
        private readonly ICustomFormatCalculationService _formatCalculator;
        private readonly IRemoteContentAggregationService _aggregationService;
        private readonly Logger _logger;

        public DownloadDecisionMaker(IEnumerable<IDownloadDecisionEngineSpecification> specifications,
                                     IParsingService parsingService,
                                     ICustomFormatCalculationService formatService,
                                     IRemoteContentAggregationService aggregationService,
                                     Logger logger)
        {
            _specifications = specifications;
            _parsingService = parsingService;
            _formatCalculator = formatService;
            _aggregationService = aggregationService;
            _logger = logger;
        }

        public List<DownloadDecision> GetRssDecision(List<ReleaseInfo> reports, bool pushedRelease = false)
        {
            return GetDecisions(reports, pushedRelease).ToList();
        }

        public List<DownloadDecision> GetSearchDecision(List<ReleaseInfo> reports, SearchCriteriaBase searchCriteriaBase)
        {
            return GetDecisions(reports, false, searchCriteriaBase).ToList();
        }

        private IEnumerable<DownloadDecision> GetDecisions(List<ReleaseInfo> reports, bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (reports.Any())
            {
                _logger.ProgressInfo("Processing {0} releases", reports.Count);
            }
            else
            {
                _logger.ProgressInfo("No results found");
            }

            var reportNumber = 1;

            foreach (var report in reports)
            {
                DownloadDecision decision = null;
                ParsedContentInfo parsedContentInfo = null;
                _logger.ProgressTrace("Processing release {0}/{1}", reportNumber, reports.Count);
                _logger.Debug("Processing release '{0}' from '{1}'", report.Title, report.Indexer);

                try
                {
                    parsedContentInfo = GameReleaseParser.Parse(report.Title, report.Categories);

                    if (parsedContentInfo != null && !parsedContentInfo.GameTitle.IsNullOrWhiteSpace())
                    {
                        var remoteContent = _parsingService.Map(parsedContentInfo, searchCriteria);
                        remoteContent.Release = report;
                        remoteContent.ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria);

                        var mappingRejections = GetMappingRejections(remoteContent);

                        if (mappingRejections.Any())
                        {
                            decision = new DownloadDecision(remoteContent, mappingRejections.ToArray());
                        }
                        else
                        {
                            _aggregationService.Augment(remoteContent);

                            remoteContent.CustomFormats = _formatCalculator.ParseCustomFormat(remoteContent, remoteContent.Release.Size);
                            remoteContent.CustomFormatScore = remoteContent?.Game?.QualityProfile?.Value.CalculateCustomFormatScore(remoteContent.CustomFormats) ?? 0;

                            _logger.Trace("Custom Format Score of '{0}' [{1}] calculated for '{2}'", remoteContent.CustomFormatScore, remoteContent.CustomFormats?.ConcatToString(), report.Title);

                            remoteContent.DownloadAllowed = true;
                            decision = GetDecisionForReport(remoteContent, new ReleaseDecisionInformation(pushedRelease, searchCriteria));
                        }
                    }

                    if (searchCriteria != null)
                    {
                        if (parsedContentInfo == null)
                        {
                            parsedContentInfo = new ParsedContentInfo
                            {
                                Languages = LanguageParser.ParseLanguages(report.Title),
                                Quality = QualityParser.ParseQuality(report.Title)
                            };
                        }

                        if (parsedContentInfo.GameTitle.IsNullOrWhiteSpace())
                        {
                            var remoteContent = new RemoteContent
                            {
                                Release = report,
                                ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                                ParsedContentInfo = parsedContentInfo,
                                Languages = parsedContentInfo.Languages,
                            };

                            decision = new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.UnableToParse, "Unable to parse release"));
                        }
                    }
                }
                catch (Exception e)
                {
                    _logger.Error(e, "Couldn't process release.");

                    parsedContentInfo ??= new ParsedContentInfo
                    {
                        Languages = LanguageParser.ParseLanguages(report.Title),
                        Quality = QualityParser.ParseQuality(report.Title)
                    };

                    var remoteContent = new RemoteContent
                    {
                        Release = report,
                        ReleaseSource = GetReleaseSource(pushedRelease, searchCriteria),
                        ParsedContentInfo = parsedContentInfo,
                        Languages = parsedContentInfo.Languages,
                    };

                    decision = new DownloadDecision(remoteContent, new DownloadRejection(DownloadRejectionReason.Error, "Unexpected error processing release"));
                }

                reportNumber++;

                if (decision != null)
                {
                    if (decision.Rejections.Any())
                    {
                        _logger.Debug("Release '{0}' from '{1}' rejected for the following reasons: {2}", report.Title, report.Indexer, string.Join(", ", decision.Rejections));
                    }
                    else
                    {
                        _logger.Debug("Release '{0}' from '{1}' accepted", report.Title, report.Indexer);
                    }

                    yield return decision;
                }
            }
        }

        // What the release holds comes first: it explains why no content was found
        private static List<DownloadRejection> GetMappingRejections(RemoteContent remoteContent)
        {
            var rejections = GetReleaseRejections(remoteContent).ToList();

            if (remoteContent.AmbiguousGames.IsAmbiguous())
            {
                rejections.Add(new DownloadRejection(DownloadRejectionReason.AmbiguousGame, remoteContent.AmbiguousGames.ToAmbiguousGamesMessage()));
            }
            else if (remoteContent.Game == null)
            {
                rejections.Add(new DownloadRejection(DownloadRejectionReason.UnknownGame, "Unknown game"));
            }
            else if (rejections.Empty() && remoteContent.Contents.Empty())
            {
                rejections.Add(new DownloadRejection(DownloadRejectionReason.MissingPort, $"Game has no port on {PlatformCatalog.GetByKey(remoteContent.ParsedContentInfo.PlatformKey).Name}"));
            }

            return rejections;
        }

        private static IEnumerable<DownloadRejection> GetReleaseRejections(RemoteContent remoteContent)
        {
            var parsedContentInfo = remoteContent.ParsedContentInfo;

            if (remoteContent.Release.Categories.Intersect(NotAGameCategories).Any())
            {
                yield return new DownloadRejection(DownloadRejectionReason.NotAGame, "Software or mobile application, according to the category of the indexer");
                yield break;
            }

            if (parsedContentInfo.HasMultipleGames)
            {
                yield return new DownloadRejection(DownloadRejectionReason.MultipleGames, "Pack of several games");
            }

            if (parsedContentInfo.IsRecomp)
            {
                yield return new DownloadRejection(DownloadRejectionReason.Recomp, "Recomp: PC version made from a console game");
            }

            if (!parsedContentInfo.Contents.Contains(ContentType.BaseGame))
            {
                yield return new DownloadRejection(DownloadRejectionReason.NoBaseGame, "Update, DLC or fix without the base game");
            }

            if (parsedContentInfo.IsMacOrLinux)
            {
                yield return new DownloadRejection(DownloadRejectionReason.MacOrLinux, "macOS or Linux version");
            }
            else if (parsedContentInfo.PlatformKey == null)
            {
                yield return new DownloadRejection(DownloadRejectionReason.UnknownPlatform, "Unknown platform");
            }
            else if (PlatformCatalog.GetByKey(parsedContentInfo.PlatformKey) is { IsSupported: false } platform)
            {
                yield return new DownloadRejection(DownloadRejectionReason.UnsupportedPlatform, $"{platform.Name} is not supported");
            }
        }

        private DownloadDecision GetDecisionForReport(RemoteContent remoteContent, ReleaseDecisionInformation information)
        {
            var reasons = Array.Empty<DownloadRejection>();

            foreach (var specifications in _specifications.GroupBy(v => v.Priority).OrderBy(v => v.Key))
            {
                reasons = specifications.Select(c => EvaluateSpec(c, remoteContent, information))
                                        .Where(c => c != null)
                                        .ToArray();

                if (reasons.Any())
                {
                    break;
                }
            }

            return new DownloadDecision(remoteContent, reasons.ToArray());
        }

        private DownloadRejection EvaluateSpec(IDownloadDecisionEngineSpecification spec, RemoteContent remoteContent, ReleaseDecisionInformation information)
        {
            try
            {
                var result = spec.IsSatisfiedBy(remoteContent, information);

                if (!result.Accepted)
                {
                    return new DownloadRejection(result.Reason, result.Message, spec.Type);
                }
            }
            catch (Exception e)
            {
                e.Data.Add("report", remoteContent.Release.ToJson());
                e.Data.Add("parsed", remoteContent.ParsedContentInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", remoteContent.Release.Title);
                return new DownloadRejection(DownloadRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private ReleaseSourceType GetReleaseSource(bool pushedRelease, SearchCriteriaBase searchCriteria = null)
        {
            if (searchCriteria == null)
            {
                return pushedRelease ? ReleaseSourceType.ReleasePush : ReleaseSourceType.Rss;
            }

            if (searchCriteria.InteractiveSearch)
            {
                return ReleaseSourceType.InteractiveSearch;
            }
            else if (searchCriteria.UserInvokedSearch)
            {
                return ReleaseSourceType.UserInvokedSearch;
            }
            else
            {
                return ReleaseSourceType.Search;
            }
        }
    }
}
