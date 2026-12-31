using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Platforms;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class FileNameBuilderFixture : CoreTest<FileNameBuilder>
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
                    .With(s => s.Title = "Chrono Trigger")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameContents = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Crimson Echoes")
                            .With(e => e.PlatformId = 3)
                            .With(e => e.ContentNumber = 6)
                            .Build();

            _contentFile = new ContentFile { ReleaseGroup = "RlsGrp" };

            Mocker.GetMock<IPlatformService>()
                  .Setup(s => s.GetById(3))
                  .Returns(new Platform { Id = 3, Key = "snes", Name = "SNES" });

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_replace_Game_space_Title()
        {
            _namingConfig.StandardContentFormat = "{Game Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger");
        }

        [Test]
        public void should_replace_Game_underscore_Title()
        {
            _namingConfig.StandardContentFormat = "{Game_Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono_Trigger");
        }

        [Test]
        public void should_replace_Game_dot_Title()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger");
        }

        [Test]
        public void should_replace_Game_dash_Title()
        {
            _namingConfig.StandardContentFormat = "{Game-Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono-Trigger");
        }

        [Test]
        public void should_replace_GAME_TITLE_with_all_caps()
        {
            _namingConfig.StandardContentFormat = "{GAME TITLE}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("CHRONO TRIGGER");
        }

        [Test]
        public void should_replace_GAME_TITLE_with_random_casing_should_keep_original_casing()
        {
            _namingConfig.StandardContentFormat = "{gAmE-tItLE}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(_game.Title.Replace(' ', '-'));
        }

        [Test]
        public void should_replace_game_title_with_all_lower_case()
        {
            _namingConfig.StandardContentFormat = "{game title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("chrono trigger");
        }

        [Test]
        public void should_cleanup_Game_Title()
        {
            _namingConfig.StandardContentFormat = "{Game.CleanTitle}";
            _game.Title = "Chrono Trigger (1995)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger.1995");
        }

        [Test]
        public void should_replace_content_title()
        {
            _namingConfig.StandardContentFormat = "{Content Title}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Crimson Echoes");
        }

        [Test]
        public void should_replace_content_title_if_pattern_has_random_casing()
        {
            _namingConfig.StandardContentFormat = "{cOnTeNt-TitLe}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Crimson-Echoes");
        }

        [Test]
        public void should_replace_platform_with_its_name()
        {
            _namingConfig.StandardContentFormat = "{Game Title} [{Platform}]";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger [SNES]");
        }

        [TestCase("{Unknown}")]
        [TestCase("{Unknown Title}")]
        public void should_leave_out_an_unknown_token(string token)
        {
            _namingConfig.StandardContentFormat = "{Game Title} " + token;

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger");
        }

        [Test]
        public void should_leave_out_an_empty_folder()
        {
            _contentFile.ReleaseGroup = null;
            _namingConfig.StandardContentFormat = "{Release Group}\\{Game Title}\\{Release Group}";

            Subject.BuildFileName(_content, _game, _contentFile, ".sfc")
                   .Should().Be("Chrono Trigger.sfc");
        }

        [Test]
        public void should_replace_all_tokens_in_pattern()
        {
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title} [{Release Group}]";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger - Crimson Echoes [RlsGrp]");
        }

        [TestCase("Some Escaped {{ String", "Some Escaped { String")]
        [TestCase("Some Escaped }} String", "Some Escaped } String")]
        [TestCase("Some Escaped {{Game Title}} String", "Some Escaped {Game Title} String")]
        [TestCase("Some Escaped {{{Game Title}}} String", "Some Escaped {Chrono Trigger} String")]
        public void should_escape_token_in_format(string format, string expected)
        {
            _namingConfig.StandardContentFormat = format;

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_escape_token_in_title()
        {
            _namingConfig.StandardContentFormat = "Some Unescaped {Game Title} String";
            _game.Title = "My {Release Group} Title";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Some Unescaped My {Release Group} Title String");
        }

        [Test]
        public void use_file_name_when_sceneName_is_null()
        {
            _namingConfig.RenameContents = false;
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_contentFile.RelativePath));
        }

        [Test]
        public void use_path_when_sceneName_and_relative_path_are_null()
        {
            _namingConfig.RenameContents = false;
            _contentFile.RelativePath = null;
            _contentFile.Path = @"C:\Test\Unsorted\Chrono Trigger (USA)".AsOsAgnostic();

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_contentFile.Path));
        }

        [Test]
        public void use_file_name_when_sceneName_is_not_null()
        {
            _namingConfig.RenameContents = false;
            _contentFile.SceneName = "Chrono.Trigger.USA.SNES-LOL";
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger.USA.SNES-LOL");
        }

        [Test]
        public void should_replace_illegal_characters_when_renaming_is_disabled()
        {
            _namingConfig.RenameContents = false;
            _namingConfig.ReplaceIllegalCharacters = true;
            _namingConfig.ColonReplacementFormat = ColonReplacementFormat.Smart;

            _contentFile.SceneName = "Chrono.Trigger.USA.SNES:LOL";
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                .Should().Be("Chrono.Trigger.USA.SNES-LOL");
        }

        [Test]
        public void should_should_replace_release_group()
        {
            _namingConfig.StandardContentFormat = "{Release Group}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(_contentFile.ReleaseGroup);
        }

        [Test]
        public void should_be_able_to_use_original_title()
        {
            _game.Title = "Chrono Trigger";
            _namingConfig.StandardContentFormat = "{Game Title} - {Original Title}";

            _contentFile.SceneName = "Chrono.Trigger.USA.SNES-LOL";
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger - Chrono.Trigger.USA.SNES-LOL");
        }

        [Test]
        public void should_trim_periods_from_end_of_content_title()
        {
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title}";

            var content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Part 1.")
                            .Build();

            Subject.BuildFileName(content, new Game { Title = "Chrono Trigger" }, _contentFile)
                   .Should().Be("Chrono Trigger - Part 1");
        }

        [Test]
        public void should_trim_question_marks_from_end_of_content_title()
        {
            _namingConfig.StandardContentFormat = "{Game Title} - {Content Title}";

            var content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Part 1?")
                            .Build();

            Subject.BuildFileName(content, new Game { Title = "Chrono Trigger" }, _contentFile)
                   .Should().Be("Chrono Trigger - Part 1");
        }

        [Test]
        public void should_replace_double_period_with_single_period()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}.{Content.Title}";

            var content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .Build();

            Subject.BuildFileName(content, new Game { Title = "Super Mario Bros." }, _contentFile)
                   .Should().Be("Super.Mario.Bros.Part.1");
        }

        [Test]
        public void should_replace_triple_period_with_single_period()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}.{Content.Title}";

            var content = Builder<Content>.CreateNew()
                            .With(e => e.Title = "Part 1")
                            .Build();

            Subject.BuildFileName(content, new Game { Title = "Super Mario Bros.." }, _contentFile)
                   .Should().Be("Super.Mario.Bros.Part.1");
        }

        [Test]
        public void should_include_affixes_if_value_not_empty()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}{_Content.Title_}{Release.Group}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger_Crimson.Echoes_RlsGrp");
        }

        [Test]
        public void should_not_include_affixes_if_value_empty()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}{_Content.Title_}";

            _content.Title = "";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger");
        }

        [Test]
        public void should_use_existing_filename_when_scene_name_is_not_available()
        {
            _namingConfig.StandardContentFormat = "{Original Title}";

            _contentFile.SceneName = null;
            _contentFile.RelativePath = "existing.file.mkv";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(Path.GetFileNameWithoutExtension(_contentFile.RelativePath));
        }

        [Test]
        public void should_be_able_to_use_only_original_title()
        {
            _game.Title = "Chrono Trigger";
            _namingConfig.StandardContentFormat = "{Original Title}";

            _contentFile.SceneName = "Chrono.Trigger.USA.SNES-LOL";
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono.Trigger.USA.SNES-LOL");
        }

        [Test]
        public void should_wrap_a_value_in_square_brackets()
        {
            _namingConfig.StandardContentFormat = "{Game Title} [{Release Group}] {[Release Hash]}";

            _contentFile.ReleaseHash = "1234ABCD";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger [RlsGrp] [1234ABCD]");
        }

        [Test]
        public void should_not_wrap_a_missing_value_in_square_brackets()
        {
            _namingConfig.StandardContentFormat = "{Game Title} [{Release Group}] {[Release Hash]}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger [RlsGrp]");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_end_when_a_value_is_missing(char separator)
        {
            _namingConfig.StandardContentFormat = string.Format("{{Release{0}Group}}{0}{{Release{0}Hash}}", separator);

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("RlsGrp");
        }

        [TestCase(' ')]
        [TestCase('-')]
        [TestCase('.')]
        [TestCase('_')]
        public void should_trim_extra_separators_from_middle_when_a_value_is_missing(char separator)
        {
            _namingConfig.StandardContentFormat = string.Format("{{Release{0}Group}}{0}{{Release{0}Hash}}{0}{{Content{0}Title}}", separator);

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(string.Format("RlsGrp{0}Crimson{0}Echoes", separator));
        }

        [Test]
        public void should_not_require_a_separator_between_tokens()
        {
            _namingConfig.StandardContentFormat = "[{Release Group}]{Game.CleanTitle}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("[RlsGrp]Chrono.Trigger");
        }

        [Test]
        public void should_be_able_to_use_original_filename_only()
        {
            _game.Title = "Chrono Trigger";
            _namingConfig.StandardContentFormat = "{Original Filename}";

            _contentFile.SceneName = "Chrono.Trigger.USA.SNES-LOL";
            _contentFile.RelativePath = "Chrono Trigger (USA)";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger (USA)");
        }

        [Test]
        public void should_leave_out_the_release_group_when_not_available()
        {
            _contentFile.ReleaseGroup = null;
            _namingConfig.StandardContentFormat = "{Game Title} {Release Group}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("Chrono Trigger");
        }

        [TestCase("{Content Title}{-Release Group}", "Crimson Echoes")]
        [TestCase("{Content Title}{ Release Group}", "Crimson Echoes")]
        [TestCase("{Content Title}{ [Release Group]}", "Crimson Echoes")]
        public void should_not_include_affixes_if_release_group_is_not_available(string pattern, string expectedFileName)
        {
            _contentFile.ReleaseGroup = null;
            _namingConfig.StandardContentFormat = pattern;

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(expectedFileName);
        }

        [TestCase("0SEC")]
        [TestCase("2HD")]
        [TestCase("IMMERSE")]
        public void should_use_existing_casing_for_release_group(string releaseGroup)
        {
            _contentFile.ReleaseGroup = releaseGroup;
            _namingConfig.StandardContentFormat = "{Release Group}";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(releaseGroup);
        }

        [Test]
        public void should_replace_release_hash_with_stored_hash()
        {
            _namingConfig.StandardContentFormat = "{Release Hash}";

            _contentFile.ReleaseHash = "ABCDEFGH";

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be("ABCDEFGH");
        }

        [Test]
        public void should_replace_null_release_hash_with_empty_string()
        {
            _namingConfig.StandardContentFormat = "{Release Hash}";

            _contentFile.ReleaseHash = null;

            Subject.BuildFileName(_content, _game, _contentFile)
                   .Should().Be(string.Empty);
        }

        [Test]
        public void should_maintain_ellipsis_in_naming_format()
        {
            _namingConfig.StandardContentFormat = "{Game.Title}...{Content.CleanTitle}";

            Subject.BuildFileName(_content, _game, _contentFile)
                .Should().Be("Chrono.Trigger...Crimson.Echoes");
        }
    }
}
