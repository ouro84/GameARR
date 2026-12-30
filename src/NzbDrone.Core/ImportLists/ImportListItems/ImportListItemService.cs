using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.ThingiProvider.Events;

namespace NzbDrone.Core.ImportLists.ImportListItems
{
    public interface IImportListItemService
    {
        List<ImportListItemInfo> All();
        List<ImportListItemInfo> GetAllForLists(List<int> listIds);
        int SyncGamesForList(List<ImportListItemInfo> listGames, int listId);
    }

    public class ImportListItemService : IImportListItemService, IHandleAsync<ProviderDeletedEvent<IImportList>>
    {
        private readonly IImportListItemRepository _importListItemRepository;

        public ImportListItemService(IImportListItemRepository importListItemRepository)
        {
            _importListItemRepository = importListItemRepository;
        }

        public int SyncGamesForList(List<ImportListItemInfo> listGames, int listId)
        {
            var existingListGames = GetAllForLists(new List<int> { listId });

            var toAdd = new List<ImportListItemInfo>();
            var toUpdate = new List<ImportListItemInfo>();

            listGames.ForEach(item =>
            {
                var existingItem = FindItem(existingListGames, item);

                if (existingItem == null)
                {
                    toAdd.Add(item);
                    return;
                }

                // Remove so we'll only be left with items to remove at the end
                existingListGames.Remove(existingItem);
                toUpdate.Add(existingItem);

                existingItem.Title = item.Title;
                existingItem.Year = item.Year;
                existingItem.IgdbId = item.IgdbId;
                existingItem.ReleaseDate = item.ReleaseDate;
            });

            _importListItemRepository.InsertMany(toAdd);
            _importListItemRepository.UpdateMany(toUpdate);
            _importListItemRepository.DeleteMany(existingListGames);

            return existingListGames.Count;
        }

        public List<ImportListItemInfo> All()
        {
            return _importListItemRepository.All().ToList();
        }

        public List<ImportListItemInfo> GetAllForLists(List<int> listIds)
        {
            return _importListItemRepository.GetAllForLists(listIds).ToList();
        }

        public void HandleAsync(ProviderDeletedEvent<IImportList> message)
        {
            var gamesOnList = _importListItemRepository.GetAllForLists(new List<int> { message.ProviderId });
            _importListItemRepository.DeleteMany(gamesOnList);
        }

        private static ImportListItemInfo FindItem(List<ImportListItemInfo> existingItems, ImportListItemInfo item)
        {
            return existingItems.FirstOrDefault(e => e.IgdbId > 0 && e.IgdbId == item.IgdbId);
        }
    }
}
