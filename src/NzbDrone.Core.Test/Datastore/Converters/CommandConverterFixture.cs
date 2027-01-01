using System.Data.SQLite;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.MediaFiles.ContentImport.Manual;
using NzbDrone.Core.MediaFiles.LibraryImport;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv.Commands;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class CommandConverterFixture : CoreTest<CommandConverter>
    {
        private SQLiteParameter _param;

        [SetUp]
        public void Setup()
        {
            _param = new SQLiteParameter();
        }

        [Test]
        public void should_return_json_string_when_saving_boolean_to_db()
        {
            var command = new RefreshGameCommand();

            Subject.SetValue(_param, command);
            _param.Value.Should().BeOfType<string>();
        }

        [Test]
        public void should_return_null_for_null_value_when_saving_to_db()
        {
            Subject.SetValue(_param, null);
            _param.Value.Should().BeNull();
        }

        [Test]
        public void should_return_command_when_getting_json_from_db()
        {
            var data = "{\"name\": \"RefreshGame\"}";

            Subject.Parse(data).Should().BeOfType<RefreshGameCommand>();
        }

        [Test]
        public void should_return_unknown_command_when_getting_json_from_db()
        {
            var data = "{\"name\": \"EnsureMediaCovers\"}";

            Subject.Parse(data).Should().BeOfType<UnknownCommand>();
        }

        [Test]
        public void should_read_manual_import_files_and_ignore_unknown_keys()
        {
            var data = "{\"name\": \"ManualImport\", \"files\": [{\"path\": \"file.mkv\", \"gameId\": 3, \"contentIds\": [5, 6], \"contentFileId\": 7, \"unknownId\": 8}]}";

            var file = Subject.Parse(data).Should().BeOfType<ManualImportCommand>().Which.Files.Should().ContainSingle().Subject;

            file.GameId.Should().Be(3);
            file.ContentIds.Should().Equal(5, 6);
            file.ContentFileId.Should().Be(7);
        }

        [Test]
        public void should_read_the_elements_of_a_library_import()
        {
            var data = "{\"name\": \"LibraryImport\", \"elements\": [{\"platformId\": 3, \"name\": \"Hades (2020).iso\", \"igdbId\": 7}]}";

            Subject.Parse(data).Should().BeOfType<LibraryImportCommand>()
                   .Which.Elements.Should().Equal(new LibraryImportElement { PlatformId = 3, Name = "Hades (2020).iso", IgdbId = 7 });
        }

        [Test]
        public void should_return_null_for_null_value_when_getting_from_db()
        {
            Subject.Parse(null).Should().BeNull();
        }
    }
}
