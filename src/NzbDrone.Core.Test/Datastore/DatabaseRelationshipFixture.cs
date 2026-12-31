using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.History;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Datastore
{
    [TestFixture]
    public class DatabaseRelationshipFixture : DbTest
    {
        [SetUp]
        public void Setup()
        {
            AssertionOptions.AssertEquivalencyUsing(options =>
            {
                options.Using<DateTime>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.ToUniversalTime(), TimeSpan.FromMilliseconds(20))).WhenTypeIs<DateTime>();
                options.Using<DateTime?>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation.Value.ToUniversalTime(), TimeSpan.FromMilliseconds(20))).WhenTypeIs<DateTime?>();
                return options;
            });
        }

        [Test]
        public void one_to_one()
        {
            var contentFile = Builder<ContentFile>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(contentFile);

            var content = Builder<Content>.CreateNew()
                                          .With(c => c.ContentFileId = contentFile.Id)
                                          .BuildNew();

            Db.Insert(content);

            var loadedContentFile = Db.Single<Content>().ContentFile.Value;

            loadedContentFile.Should().NotBeNull();
            loadedContentFile.Should().BeEquivalentTo(contentFile,
                options => options
                    .IncludingAllRuntimeProperties()
                    .Excluding(c => c.DateAdded)
                    .Excluding(c => c.Path)
                    .Excluding(c => c.Game)
                    .Excluding(c => c.Contents));
        }

        [Test]
        public void one_to_one_should_not_query_db_if_foreign_key_is_zero()
        {
            var content = Builder<Content>.CreateNew()
                                          .With(c => c.ContentFileId = 0)
                                          .BuildNew();

            Db.Insert(content);

            Db.Single<Content>().ContentFile.Value.Should().BeNull();
        }

        [Test]
        public void embedded_document_as_json()
        {
            var criteria = new ReleaseCriteria { Languages = [Language.French], Regions = [Region.Europe], Formats = ["ISO"] };

            var history = Builder<ContentHistory>.CreateNew()
                .With(c => c.Languages = new List<Language> { Language.English })
                .With(c => c.Id = 0)
                .With(c => c.Criteria = criteria)
                .Build();

            Db.Insert(history);

            Db.Single<ContentHistory>().Criteria.Should().BeEquivalentTo(criteria);
        }

        [Test]
        public void embedded_list_of_document_with_json()
        {
            var history = Builder<ContentHistory>.CreateListOfSize(2)
                .All()
                .With(c => c.Id = 0)
                .With(c => c.Languages = new List<Language> { Language.English })
                .Build().ToList();

            history[0].Criteria = new ReleaseCriteria { Regions = [Region.Europe] };
            history[1].Criteria = new ReleaseCriteria { Regions = [Region.Japan] };

            Db.InsertMany(history);

            var returnedHistory = Db.All<ContentHistory>();

            returnedHistory[0].Criteria.Regions.Should().Equal(Region.Europe);
            returnedHistory[1].Criteria.Regions.Should().Equal(Region.Japan);
        }
    }
}
