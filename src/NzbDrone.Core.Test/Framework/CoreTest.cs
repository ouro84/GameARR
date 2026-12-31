using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DryIoc;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Http;
using NzbDrone.Common.Http.Dispatchers;
using NzbDrone.Common.Http.Proxy;
using NzbDrone.Common.TPL;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Http;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Security;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Framework
{
    public abstract class CoreTest : TestBase
    {
        private bool _usesRealDisk;

        [SetUp]
        public void SetupElementPaths()
        {
            _usesRealDisk = false;

            // A mock would give no path at all, where most tests only expect the one of the file
            Mocker.GetMock<IPlatformService>().Setup(s => s.GetFolders()).Returns(new List<PlatformFolder>());
            Mocker.GetMock<IMediaFileRepository>().Setup(s => s.GetFilesByPlatform(It.IsAny<int>())).Returns([]);
            SetPlatformPathService();
        }

        // Created again for each disk provider: it asks it whether a folder can be used
        private void SetPlatformPathService()
        {
            Mocker.SetConstant<IPlatformPathService>(new PlatformPathService(Mocker.GetMock<IPlatformService>().Object,
                Mocker.GetMock<IMediaFileRepository>().Object,
                Mocker.Resolve<IDiskProvider>(),
                TestLogger));
        }

        // To call first before anything that uses it is created, a later call only changes the folders. The id of a
        // Platform is the rank of its folder, from 1. With a mock of the disk, the folders exist and are not empty.
        protected void GivenPlatformFolders(params string[] paths)
        {
            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetFolders())
                  .Returns(paths.Select((path, index) => new PlatformFolder { PlatformId = index + 1, PlatformName = $"Platform {index + 1}", Path = path }).ToList());

            if (!_usesRealDisk)
            {
                paths.ToList().ForEach(path => Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(path)).Returns(true));
            }

            Mocker.SetConstant<IPlatformFolderService>(Mocker.Resolve<PlatformFolderService>());
        }

        protected void UseRealHttp()
        {
            Mocker.GetMock<IPlatformInfo>().SetupGet(c => c.Version).Returns(new Version("3.0.0"));
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Version).Returns("1.0.0");
            Mocker.GetMock<IOsInfo>().SetupGet(c => c.Name).Returns("TestOS");

            Mocker.SetConstant<IHttpProxySettingsProvider>(new HttpProxySettingsProvider(Mocker.Resolve<ConfigService>()));
            Mocker.SetConstant<ICreateManagedWebProxy>(new ManagedWebProxyFactory(Mocker.Resolve<CacheManager>()));
            Mocker.SetConstant<ICertificateValidationService>(new X509CertificateValidationService(Mocker.Resolve<ConfigService>(), TestLogger));
            Mocker.SetConstant<IHttpDispatcher>(new ManagedHttpDispatcher(Mocker.Resolve<IHttpProxySettingsProvider>(), Mocker.Resolve<ICreateManagedWebProxy>(), Mocker.Resolve<ICertificateValidationService>(), Mocker.Resolve<UserAgentBuilder>(), Mocker.Resolve<CacheManager>(), TestLogger));
            Mocker.SetConstant<IHttpClient>(new HttpClient(Array.Empty<IHttpRequestInterceptor>(), Mocker.Resolve<CacheManager>(), Mocker.Resolve<RateLimitService>(), Mocker.Resolve<IHttpDispatcher>(), TestLogger));
        }

        // The disk provider of the platform is in an assembly that this project does not reference
        protected void UseRealDisk()
        {
            var assembly = Assembly.Load(OsInfo.IsWindows ? "Sonarr.Windows" : "Sonarr.Mono");
            var type = assembly.GetTypes().Single(t => t.IsSubclassOf(typeof(DiskProviderBase)) && !t.IsAbstract);

            // On Linux it reads the mounts and the links through two services of the same assembly. A mock of them
            // finds no mount, which logs warnings.
            var services = type.GetConstructors()
                .Single()
                .GetParameters()
                .Select(p => p.ParameterType)
                .Where(t => t.IsInterface && t.Assembly == assembly);

            foreach (var service in services)
            {
                var implementation = assembly.GetTypes().Single(t => t.IsClass && service.IsAssignableFrom(t));

                Mocker.Container.RegisterInstance(service, Mocker.Container.Resolve(implementation), ifAlreadyRegistered: IfAlreadyRegistered.Replace);
            }

            Mocker.SetConstant((IDiskProvider)Mocker.Container.Resolve(type));
            Mocker.SetConstant<IDiskTransferService>(Mocker.Resolve<DiskTransferService>());

            _usesRealDisk = true;
            SetPlatformPathService();
        }
    }

    public abstract class CoreTest<TSubject> : CoreTest
        where TSubject : class
    {
        private TSubject _subject;

        [SetUp]
        public void CoreTestSetup()
        {
            _subject = null;
        }

        protected TSubject Subject
        {
            get
            {
                if (_subject == null)
                {
                    _subject = Mocker.Resolve<TSubject>();
                }

                return _subject;
            }
        }
    }
}
