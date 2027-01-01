using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Model;
using NzbDrone.Common.Processes;
using NzbDrone.Host;
using NzbDrone.Test.Common;

namespace NzbDrone.App.Test
{
    [TestFixture]
    public class SingleInstancePolicyFixture : TestBase<SingleInstancePolicy>
    {
        private const int CURRENT_PROCESS_ID = 5;

        private List<ProcessInfo> _running;

        [SetUp]
        public void Setup()
        {
            _running = [new ProcessInfo { Id = CURRENT_PROCESS_ID, Name = "GameARR" }];

            Mocker.GetMock<IProcessProvider>()
                  .Setup(c => c.GetCurrentProcess())
                  .Returns(_running[0]);

            Mocker.GetMock<IProcessProvider>()
                  .Setup(c => c.FindProcessByName(It.IsAny<string>()))
                  .Returns<string>(name => _running.Where(p => p.Name == name).ToList());
        }

        private void GivenRunning(int id, string name)
        {
            _running.Add(new ProcessInfo { Id = id, Name = name });
        }

        [Test]
        public void should_continue_if_only_instance()
        {
            Subject.PreventStartIfAlreadyRunning();

            Mocker.GetMock<IBrowserService>().Verify(c => c.LaunchWebUI(), Times.Never());
        }

        [TestCase("GameARR")]
        [TestCase("GameARR.Console")]
        public void should_enforce_if_another_instance_is_running(string name)
        {
            GivenRunning(10, name);

            Assert.Throws<TerminateApplicationException>(() => Subject.PreventStartIfAlreadyRunning());

            Mocker.GetMock<IBrowserService>().Verify(c => c.LaunchWebUI(), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase("Sonarr")]
        [TestCase("Sonarr.Console")]
        [TestCase("NzbDrone")]
        public void should_not_count_another_application(string name)
        {
            GivenRunning(10, name);

            Subject.PreventStartIfAlreadyRunning();

            Mocker.GetMock<IBrowserService>().Verify(c => c.LaunchWebUI(), Times.Never());
        }

        [Test]
        public void should_only_stop_the_other_instances()
        {
            GivenRunning(10, "GameARR");
            GivenRunning(11, "GameARR.Console");
            GivenRunning(12, "Sonarr");
            GivenRunning(13, "Sonarr.Console");
            GivenRunning(14, "NzbDrone");

            Subject.KillAllOtherInstance();

            Mocker.GetMock<IProcessProvider>().Verify(c => c.Kill(10), Times.Once());
            Mocker.GetMock<IProcessProvider>().Verify(c => c.Kill(11), Times.Once());
            Mocker.GetMock<IProcessProvider>().Verify(c => c.Kill(It.IsAny<int>()), Times.Exactly(2));
        }
    }
}
