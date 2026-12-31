using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class UpdateCleanTitleForGamesFixture : CoreTest<UpdateCleanTitleForGames>
    {
        [Test]
        public void should_update_clean_title()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Title = "Full Title")
                                        .With(s => s.CleanTitle = "unclean")
                                        .Build();

            Mocker.GetMock<IGameRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { game });

            Subject.Clean();

            Mocker.GetMock<IGameRepository>()
                .Verify(v => v.Update(It.Is<Game>(s => s.CleanTitle == "fulltitle")), Times.Once());
        }

        [Test]
        public void should_update_the_clean_form_of_the_other_titles()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Title = "Fatal Frame")
                                        .With(s => s.CleanTitle = "fatalframe")
                                        .With(s => s.AlternativeTitles = [new AlternativeTitle { Title = "Project Zero", CleanTitle = "unclean" }])
                                        .Build();

            Mocker.GetMock<IGameRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { game });

            Subject.Clean();
            Subject.Clean();

            Mocker.GetMock<IGameRepository>()
                .Verify(v => v.Update(It.Is<Game>(s => s.AlternativeTitles[0].CleanTitle == "projectzero")), Times.Once());
        }

        [Test]
        public void should_not_update_unchanged_title()
        {
            var game = Builder<Game>.CreateNew()
                                        .With(s => s.Title = "Full Title")
                                        .With(s => s.CleanTitle = "fulltitle")
                                        .Build();

            Mocker.GetMock<IGameRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { game });

            Subject.Clean();

            Mocker.GetMock<IGameRepository>()
                .Verify(v => v.Update(It.Is<Game>(s => s.CleanTitle == "fulltitle")), Times.Never());
        }
    }
}
