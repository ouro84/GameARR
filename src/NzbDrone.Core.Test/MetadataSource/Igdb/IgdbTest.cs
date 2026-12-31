using System;
using System.Linq;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Common.Options;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.Igdb;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MetadataSource.Igdb
{
    // Runs the real HttpClient, keys, token and proxy classes against FakeIgdb.
    public abstract class IgdbTest<TSubject> : CoreTest<TSubject>
        where TSubject : class
    {
        protected const string ClientId = "theclientid";
        protected const string ClientSecret = "theclientsecret";

        protected FakeIgdb Igdb { get; private set; }
        protected IgdbOptions Environment { get; private set; }

        [SetUp]
        public void IgdbSetUp()
        {
            Igdb = new FakeIgdb();
            Environment = new IgdbOptions();

            Mocker.GetMock<IOptions<IgdbOptions>>().SetupGet(o => o.Value).Returns(Environment);
            GivenSettings(ClientId, ClientSecret);

            Mocker.SetConstant<IHttpClient>(new HttpClient(Array.Empty<IHttpRequestInterceptor>(), Mocker.Resolve<CacheManager>(), Mocker.GetMock<IRateLimitService>().Object, Igdb, TestLogger));
            Mocker.SetConstant<IIgdbKeysProvider>(Mocker.Resolve<IgdbKeysProvider>());
            Mocker.SetConstant<IIgdbTokenProvider>(Mocker.Resolve<IgdbTokenProvider>());
            Mocker.SetConstant<IIgdbProxy>(Mocker.Resolve<IgdbProxy>());

            foreach (var (definition, index) in PlatformCatalog.All.Select((d, i) => (d, i)))
            {
                foreach (var igdbId in definition.IgdbIds)
                {
                    Mocker.GetMock<IPlatformService>()
                          .Setup(s => s.FindByIgdbId(igdbId))
                          .Returns(new Platform { Id = index + 1, Key = definition.Key, Name = definition.Name, IgdbIds = definition.IgdbIds.ToList() });
                }
            }
        }

        protected void GivenSettings(string clientId, string clientSecret)
        {
            Mocker.GetMock<IConfigService>().SetupGet(c => c.IgdbClientId).Returns(clientId);
            Mocker.GetMock<IConfigService>().SetupGet(c => c.IgdbClientSecret).Returns(clientSecret);
        }

        protected static int PlatformId(string key)
        {
            return PlatformCatalog.All.TakeWhile(p => p.Key != key).Count() + 1;
        }
    }
}
