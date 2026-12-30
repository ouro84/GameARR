using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class TruncatedContentTitleFixture : CoreTest<FileNameBuilder>
    {
        private Game _game;
        private Content _content;
        private ContentFile _contentFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _game = Builder<Game>
                    .CreateNew()
                    .With(s => s.Title = "Game Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Chapter Title 1")
                            .Build();

            _contentFile = new ContentFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "RlsGrp" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_truncate_with_extension()
        {
            _game.Title = "The Fantastic Life of Mr. Sisko";

            _content.Title = "This title has to be 197 characters in length, combined with the game's title, quality and content number it becomes 254ish and the extension puts it above the 255 limit and triggers the truncation";
            _contentFile.Quality.Quality = Quality.Bluray1080p;
            _namingConfig.StandardContentFormat = "{Game Title} - Disc 1 - {Content Title} {Quality Full}";

            var result = Subject.BuildFileName(_content, _game, _contentFile, ".mkv");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - Disc 1 - This title has to be 197 characters in length, combined with the game's title, quality and content number it becomes 254ish and the extension puts it above the 255 limit and triggers the trunc... Bluray-1080p.mkv");
        }

        [Test]
        public void should_truncate_first_content_title_with_ellipsis_if_only_partially_fits()
        {
            _game.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardContentFormat = "{Game Title} - Disc 1 - {Content Title} {Quality Full}";

            var result = Subject.BuildFileName(_content, _game, _contentFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - Disc 1 - Chapter Ti... HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_game_title_bytes()
        {
            _game.Title = "Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardContentFormat = "{Game Title} - Disc 1 - {Content Title} {Quality Full}";

            var result = Subject.BuildFileName(_content, _game, _contentFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - Disc 1 - Chapter T... HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_content_title_bytes()
        {
            _game.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardContentFormat = "{Game Title} - Disc 1 - {Content Title} {Quality Full}";

            _content.Title = "Chapt\u00E9r Title";

            var result = Subject.BuildFileName(_content, _game, _contentFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - Disc 1 - Chapt\u00E9r T... HDTV-720p");
        }

        [Test]
        public void should_truncate_titles_measuring_content_title_bytes_middle()
        {
            _game.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.StandardContentFormat = "{Game Title} - Disc 1 - {Content Title} {Quality Full}";

            _content.Title = "Chapter T\u00E9tle";

            var result = Subject.BuildFileName(_content, _game, _contentFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - Disc 1 - Chapter T... HDTV-720p");
        }
    }
}
