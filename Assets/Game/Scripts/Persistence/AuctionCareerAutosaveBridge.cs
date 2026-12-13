using System;
using IPLLegends.Application;
using IPLLegends.Persistence;

namespace IPLLegends.Persistence
{
    /// <summary>
    /// Saves and restores an in-progress offline auction through the active career slot.
    /// Call TrySaveNow after each accepted bid, lot close, or auction transition.
    /// </summary>
    public sealed class AuctionCareerAutosaveBridge
    {
        private readonly CareerSaveService saveService;
        private readonly CareerSave career;
        private readonly AuctionRoomService auctionRoom;

        public bool LastSaveSucceeded { get; private set; }
        public string LastSaveError { get; private set; }
        public long LastSavedUtcTicks { get; private set; }

        public event Action SaveSucceeded;
        public event Action<Exception> SaveFailed;

        public AuctionCareerAutosaveBridge(CareerSaveService careerSaveService,
            CareerSave activeCareer, AuctionRoomService activeAuctionRoom)
        {
            saveService = careerSaveService ?? throw new ArgumentNullException(nameof(careerSaveService));
            career = activeCareer ?? throw new ArgumentNullException(nameof(activeCareer));
            auctionRoom = activeAuctionRoom ?? throw new ArgumentNullException(nameof(activeAuctionRoom));
            if (career.gameMode != IPLLegends.Core.GameMode.FranchiseAuction)
                throw new InvalidOperationException("Auction checkpoints can only be attached to Franchise Auction careers.");
        }

        public static AuctionRoomService RestoreRoom(CareerSave career)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (career.gameMode != IPLLegends.Core.GameMode.FranchiseAuction)
                throw new InvalidOperationException("This career does not use Franchise Auction mode.");
            if (career.auction == null)
                throw new InvalidOperationException("This career has no saved auction checkpoint.");
            return AuctionRoomService.RestoreSnapshot(career.auction);
        }

        public bool TrySaveNow()
        {
            Exception failure = null;
            try
            {
                career.auction = auctionRoom.ExportSnapshot();
                saveService.SaveCareer(career);
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            if (failure != null)
            {
                LastSaveSucceeded = false;
                LastSaveError = failure.Message;
                SaveFailed?.Invoke(failure);
                return false;
            }

            LastSaveSucceeded = true;
            LastSaveError = null;
            LastSavedUtcTicks = DateTime.UtcNow.Ticks;
            SaveSucceeded?.Invoke();
            return true;
        }
    }
}