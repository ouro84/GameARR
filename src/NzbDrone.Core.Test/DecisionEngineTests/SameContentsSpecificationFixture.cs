using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SameContentsSpecificationFixture : CoreTest<SameContentsSpecification>
    {
        private List<Content> _contents;

        [SetUp]
        public void Setup()
        {
            _contents = Builder<Content>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.ContentFileId = 1)
                                        .BuildList();
        }

        private void GivenContentsInFile(List<Content> contents)
        {
            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByFileId(It.IsAny<int>()))
                  .Returns(contents);
        }

        [Test]
        public void should_not_upgrade_when_new_release_contains_less_contents()
        {
            GivenContentsInFile(_contents);

            Subject.IsSatisfiedBy(new List<Content> { _contents.First() }).Should().BeFalse();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_more_contents()
        {
            GivenContentsInFile(new List<Content> { _contents.First() });

            Subject.IsSatisfiedBy(_contents).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_the_same_contents()
        {
            GivenContentsInFile(_contents);

            Subject.IsSatisfiedBy(_contents).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_release_contains_the_same_contents_as_multiple_files()
        {
            var contents = Builder<Content>.CreateListOfSize(2)
                                           .BuildList();

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByFileId(contents.First().ContentFileId))
                  .Returns(new List<Content> { contents.First() });

            Mocker.GetMock<IContentService>()
                  .Setup(s => s.GetContentsByFileId(contents.Last().ContentFileId))
                  .Returns(new List<Content> { contents.Last() });

            Subject.IsSatisfiedBy(contents).Should().BeTrue();
        }
    }
}
