using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Datastore.Migration.Framework;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore
{
    public abstract class InitialSchemaFixtureBase : DbTest
    {
        protected static readonly HashSet<string> LogTables = new HashSet<string> { "Logs", "UpdateHistory" };

        protected List<string> GetColumns(string table)
        {
            using var connection = Db.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT * FROM \"{table}\" WHERE 1 = 0";

            using var reader = command.ExecuteReader();

            return Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
        }

        protected void ShouldMatchMappedColumns(Func<string, bool> tableFilter)
        {
            var mappings = TableMapping.Mapper.TableMap.Where(m => tableFilter(m.Value)).ToList();

            mappings.Should().NotBeEmpty();

            var differences = new List<string>();

            foreach (var (type, table) in mappings)
            {
                var excluded = TableMapping.Mapper.ExcludeProperties(type).Select(p => p.Name).ToHashSet();
                var mapped = type.GetProperties()
                    .Where(p => p.IsMappableProperty() && !excluded.Contains(p.Name))
                    .Select(p => p.Name)
                    .ToList();
                var columns = GetColumns(table);

                differences.AddRange(mapped.Except(columns).Select(c => $"{table}.{c} is mapped but missing"));
                differences.AddRange(columns.Except(mapped).Select(c => $"{table}.{c} exists but is not mapped"));
            }

            string.Join(Environment.NewLine, differences).Should().BeEmpty();
        }
    }

    [TestFixture]
    public class InitialSchemaFixture : InitialSchemaFixtureBase
    {
        [Test]
        public void should_create_every_mapped_table_of_the_main_database()
        {
            ShouldMatchMappedColumns(table => !LogTables.Contains(table));
        }

        [Test]
        public void should_create_the_default_delay_profile()
        {
            var profiles = Db.GetDirectDataMapper().Query("SELECT * FROM \"DelayProfiles\"");

            profiles.Should().ContainSingle();
            Convert.ToInt64(profiles[0]["EnableUsenet"]).Should().Be(1);
            Convert.ToInt64(profiles[0]["EnableTorrent"]).Should().Be(1);
            Convert.ToInt64(profiles[0]["PreferredProtocol"]).Should().Be(1);
            Convert.ToInt64(profiles[0]["UsenetDelay"]).Should().Be(0);
            Convert.ToInt64(profiles[0]["TorrentDelay"]).Should().Be(0);
            Convert.ToInt64(profiles[0]["Order"]).Should().Be(int.MaxValue);
            profiles[0]["Tags"].Should().Be("[]");
            Convert.ToInt64(profiles[0]["BypassIfHighestQuality"]).Should().Be(1);
            Convert.ToInt64(profiles[0]["BypassIfAboveCustomFormatScore"]).Should().Be(0);
        }

        [Test]
        public void should_create_the_platforms_table_with_unique_keys()
        {
            GetColumns("Platforms").Should().BeEquivalentTo("Id", "Key", "Name", "IgdbIds", "PreferenceProfile");

            using var connection = Db.OpenConnection();
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO \"Platforms\" (\"Key\", \"Name\", \"IgdbIds\", \"PreferenceProfile\") VALUES ('nes', 'NES', '[18]', '{}')";
            command.ExecuteNonQuery();

            Assert.That(() => command.ExecuteNonQuery(), Throws.Exception.With.Message.Contains("UNIQUE"));
        }

        [Test]
        public void should_enable_completed_download_handling()
        {
            var config = Db.GetDirectDataMapper().Query("SELECT * FROM \"Config\"");

            config.Should().ContainSingle();
            config[0]["Key"].Should().Be("enablecompleteddownloadhandling");
            config[0]["Value"].Should().Be("True");
        }
    }

    [TestFixture]
    public class InitialSchemaLogFixture : InitialSchemaFixtureBase
    {
        protected override MigrationType MigrationType => MigrationType.Log;

        [Test]
        public void should_create_every_mapped_table_of_the_log_database()
        {
            ShouldMatchMappedColumns(table => LogTables.Contains(table));
        }
    }
}
