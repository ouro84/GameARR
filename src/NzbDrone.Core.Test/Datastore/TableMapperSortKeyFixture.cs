using System.Runtime.CompilerServices;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class TableMapperSortKeyFixture
    {
        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            // The DbFactory static constructor registers the table mappings once per process.
            RuntimeHelpers.RunClassConstructor(typeof(DbFactory).TypeHandle);
        }

        [TestCase("contents.releaseDate", "Contents", "ReleaseDate")]
        [TestCase("contents.lastSearchTime", "Contents", "LastSearchTime")]
        [TestCase("games.sortTitle", "Games", "SortTitle")]
        [TestCase("Contents.ReleaseDate", "Contents", "ReleaseDate")]
        [TestCase("GAMES.SORTTITLE", "Games", "SortTitle")]
        public void should_map_api_sort_key_to_renamed_table_and_column(string sortKey, string table, string column)
        {
            var result = TableMapping.Mapper.GetSortKey(sortKey);

            result.Table.Should().Be(table);
            result.Column.Should().Be(column);
            TableMapping.Mapper.IsValidSortKey($"{result.Table}.{result.Column}").Should().BeTrue();
        }

        [TestCase("date", null, "Date")]
        [TestCase("quality", null, "Quality")]
        [TestCase("contents.releaseDate", "Contents", "ReleaseDate")]
        [TestCase("games.sortTitle", "Games", "SortTitle")]
        [TestCase("series.title", "series", "Title")]
        [TestCase("unknown.column", "unknown", "column")]
        public void should_resolve_other_sort_keys_unchanged(string sortKey, string table, string column)
        {
            var result = TableMapping.Mapper.GetSortKey(sortKey);

            result.Table.Should().Be(table);
            result.Column.Should().Be(column);
        }
    }
}
