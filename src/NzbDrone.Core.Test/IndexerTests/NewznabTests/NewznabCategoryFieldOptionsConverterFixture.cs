using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    [TestFixture]
    public class NewznabCategoryFieldOptionsConverterFixture : CoreTest
    {
        [Test]
        public void should_offer_only_game_categories_by_default()
        {
            var options = NewznabCategoryFieldOptionsConverter.GetFieldSelectOptions(null);

            options.Where(o => o.ParentValue == null).Select(o => o.Value).Should().Equal(1000, 4000);
            options.Should().OnlyContain(o => (o.Value >= 1000 && o.Value < 2000) || (o.Value >= 4000 && o.Value < 5000));
            options.Where(o => o.ParentValue == 1000).Select(o => o.Value).Should().Contain(1180);
            options.Where(o => o.ParentValue == 4000).Select(o => o.Value).Should().Contain(4050);
        }

        [Test]
        public void should_offer_only_game_categories_of_indexer()
        {
            var categories = new[] { 5000, 4000, 2000, 1000, 101030 }
                .Select(id => new NewznabCategory
                {
                    Id = id,
                    Name = id.ToString(),
                    Subcategories = new List<NewznabCategory> { new() { Id = id + 10, Name = "Sub" } }
                })
                .ToList();

            var options = NewznabCategoryFieldOptionsConverter.GetFieldSelectOptions(categories);

            options.Select(o => o.Value).Should().Equal(1000, 1010, 4000, 4010);
        }
    }
}
