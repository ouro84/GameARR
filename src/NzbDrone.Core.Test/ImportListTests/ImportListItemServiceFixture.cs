using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.ImportLists.ImportListItems;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.ImportListTests
{
    public class ImportListItemServiceFixture : CoreTest<ImportListItemService>
    {
        private void GivenExisting(List<ImportListItemInfo> existing)
        {
            Mocker.GetMock<IImportListItemRepository>()
                .Setup(v => v.GetAllForLists(It.IsAny<List<int>>()))
                .Returns(existing);
        }

        [Test]
        public void should_insert_new_update_existing_and_delete_missing_based_on_igdb_id()
        {
            var existing = Builder<ImportListItemInfo>.CreateListOfSize(2)
                .TheFirst(1)
                .With(s => s.IgdbId = 6)
                .TheNext(1)
                .With(s => s.IgdbId = 7)
                .Build().ToList();

            var newItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.IgdbId = 5)
                .Build();

            var updatedItem = Builder<ImportListItemInfo>.CreateNew()
                .With(s => s.IgdbId = 6)
                .Build();

            GivenExisting(existing);
            var newItems = new List<ImportListItemInfo> { newItem, updatedItem };

            var numDeleted = Subject.SyncGamesForList(newItems, 1);

            numDeleted.Should().Be(1);

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.InsertMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].IgdbId == newItem.IgdbId)), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.UpdateMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].IgdbId == updatedItem.IgdbId)), Times.Once());

            Mocker.GetMock<IImportListItemRepository>()
                .Verify(v => v.DeleteMany(It.Is<List<ImportListItemInfo>>(s => s.Count == 1 && s[0].IgdbId != newItem.IgdbId && s[0].IgdbId != updatedItem.IgdbId)), Times.Once());
        }
    }
}
