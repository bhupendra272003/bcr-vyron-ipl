using System;
using System.Globalization;
using System.Linq;
using IPLLegends.Application;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using UnityEngine;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Mobile-friendly IMGUI auction panel. A career/auction bootstrapper supplies the
    /// validated room and autosave bridge; this view never fabricates franchises or players.
    /// </summary>
    public sealed class AuctionRoomPanel : MonoBehaviour
    {
        private AuctionRoomService room;
        private AuctionCareerAutosaveBridge autosave;
        private string humanFranchiseId;
        private int contractSeasons = 1;
        private string selectedLotId;
        private string bidAmountText = string.Empty;
        private string statusMessage = string.Empty;
        private Vector2 scroll;
        private bool visible;

        public bool IsInitialized => room != null && autosave != null;
        public bool IsVisible => visible;

        public void Initialize(AuctionRoomService auctionRoom,
            AuctionCareerAutosaveBridge careerAutosave, string playerFranchiseId, int seasons = 1)
        {
            if (auctionRoom == null) throw new ArgumentNullException(nameof(auctionRoom));
            if (careerAutosave == null) throw new ArgumentNullException(nameof(careerAutosave));
            if (string.IsNullOrWhiteSpace(playerFranchiseId) ||
                auctionRoom.GetFranchise(playerFranchiseId) == null)
                throw new ArgumentException("The human franchise must belong to this auction room.", nameof(playerFranchiseId));
            if (seasons < 1) throw new ArgumentOutOfRangeException(nameof(seasons));

            room = auctionRoom;
            autosave = careerAutosave;
            humanFranchiseId = playerFranchiseId;
            contractSeasons = seasons;
            AuctionLot first = room.GetOpenLots().FirstOrDefault();
            selectedLotId = first == null ? null : first.lotId;
            bidAmountText = first == null ? string.Empty :
                room.GetOpenLot(first.lotId).basePrice.ToString(CultureInfo.InvariantCulture);
            statusMessage = "Auction ready. Progress is saved to this career.";
        }

        public void Show()
        {
            if (!IsInitialized) throw new InvalidOperationException("Initialize the auction panel before showing it.");
            visible = true;
        }

        public void Hide()
        {
            visible = false;
        }

        private void OnGUI()
        {
            if (!visible || !IsInitialized) return;
            Rect safe = Screen.safeArea;
            Rect area = new Rect(safe.xMin + 10f, Screen.height - safe.yMax + 10f,
                Mathf.Max(1f, safe.width - 20f), Mathf.Max(1f, safe.height - 20f));

            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.BeginVertical();
            GUILayout.Label("BCR GROUP  •  PLAYER AUCTION", GUI.skin.box);
            GUILayout.Label("Offline auction • Bid increment ₹5,00,000 • Auto-save enabled");

            scroll = GUILayout.BeginScrollView(scroll, false, true);
            GUILayout.Label("AVAILABLE LOTS", GUI.skin.box);
            var lots = room.GetOpenLots();
            if (lots.Count == 0)
            {
                GUILayout.Label("No open lots. The auction organiser can load the next verified player lot.");
            }
            else
            {
                foreach (AuctionLot lot in lots)
                {
                    string label = (lot.lotId == selectedLotId ? "▶ " : "") +
                        lot.player.displayName + " • " + lot.player.role + " • " + lot.player.countryCode;
                    if (GUILayout.Button(label, GUILayout.Height(42f)))
                    {
                        selectedLotId = lot.lotId;
                        bidAmountText = (lot.currentBid > 0
                            ? room.GetOpenLot(lot.lotId).currentBid + AuctionRoomService.MinimumBidIncrement
                            : lot.basePrice).ToString(CultureInfo.InvariantCulture);
                    }
                }
            }

            AuctionLot selected = room.GetOpenLot(selectedLotId);
            if (selected != null)
            {
                GUILayout.Space(8f);
                GUILayout.Label("PLAYER: " + selected.player.displayName, GUI.skin.box);
                GUILayout.Label("Role: " + selected.player.role + "   Country: " +
                    selected.player.countryName + " (" + selected.player.countryCode + ")");
                GUILayout.Label("Base price: " + Money(selected.basePrice));
                GUILayout.Label("Current bid: " + (selected.currentBid > 0 ? Money(selected.currentBid) : "No bids yet"));

                FranchiseRecord leader = room.GetFranchise(selected.highestBidderFranchiseId);
                GUILayout.Label("Highest bidder: " +
                    (leader == null || leader.branding == null ? "None" : leader.branding.franchiseName));

                long available = room.GetAvailablePurseForBid(humanFranchiseId, selected.lotId);
                GUILayout.Label("Your available purse for this lot: " + Money(available));
                GUILayout.Label("Your bid (whole rupees)");
                bidAmountText = GUILayout.TextField(bidAmountText, GUILayout.Height(42f));

                if (GUILayout.Button("PLACE BID", GUILayout.Height(48f)))
                    PlaceBid(selected);

                if (GUILayout.Button("RUN AI BIDDING ROUND", GUILayout.Height(44f)))
                    RunAiRound(selected);

                if (GUILayout.Button("CLOSE LOT / CONFIRM WINNER", GUILayout.Height(44f)))
                    CloseLot(selected);
            }

            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(statusMessage))
                GUILayout.Label(statusMessage, GUI.skin.box);
            if (GUILayout.Button("SAVE AUCTION NOW", GUILayout.Height(42f)))
                SaveNow();
            if (GUILayout.Button("RETURN TO CAREER", GUILayout.Height(42f)))
                Hide();
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }

        private void PlaceBid(AuctionLot lot)
        {
            long amount;
            if (!long.TryParse(bidAmountText, NumberStyles.None, CultureInfo.InvariantCulture, out amount))
            {
                statusMessage = "Enter a valid whole-number bid.";
                return;
            }

            AuctionBidResult result = room.PlaceHumanBid(lot, humanFranchiseId, amount);
            if (!result.accepted)
            {
                statusMessage = result.error;
                return;
            }

            statusMessage = "Bid accepted at " + Money(amount) + ". Saving...";
            SaveNow();
            AuctionLot refreshed = room.GetOpenLot(lot.lotId);
            if (refreshed != null)
                bidAmountText = result.nextMinimumBid.ToString(CultureInfo.InvariantCulture);
        }

        private void RunAiRound(AuctionLot lot)
        {
            try
            {
                var results = room.RunAiBidding(lot, humanFranchiseId);
                int accepted = results.Count(result => result.accepted);
                statusMessage = accepted == 0 ? "No AI franchise met its valuation for this bid." :
                    accepted + " AI bid(s) placed. Saving auction...";
                if (accepted > 0) SaveNow();
                AuctionLot refreshed = room.GetOpenLot(lot.lotId);
                if (refreshed != null)
                    bidAmountText = refreshed.currentBid > 0
                        ? (refreshed.currentBid + AuctionRoomService.MinimumBidIncrement).ToString(CultureInfo.InvariantCulture)
                        : refreshed.basePrice.ToString(CultureInfo.InvariantCulture);
            }
            catch (Exception exception)
            {
                statusMessage = "AI bidding stopped: " + exception.Message;
                Debug.LogException(exception, this);
            }
        }

        private void CloseLot(AuctionLot lot)
        {
            string error;
            if (!room.CloseLot(lot, contractSeasons, out error))
            {
                statusMessage = error;
                return;
            }

            statusMessage = lot.status == AuctionLotStatus.Sold
                ? "SOLD to " + lot.highestBidderFranchiseId + " for " + Money(lot.currentBid)
                : "UNSOLD. The lot can be listed again.";
            AuctionLot next = room.GetOpenLots().FirstOrDefault();
            selectedLotId = next == null ? null : next.lotId;
            bidAmountText = next == null ? string.Empty :
                (next.currentBid > 0 ? next.currentBid + AuctionRoomService.MinimumBidIncrement : next.basePrice)
                    .ToString(CultureInfo.InvariantCulture);
            SaveNow();
        }

        private void SaveNow()
        {
            if (autosave.TrySaveNow())
                statusMessage = "Auction saved successfully.";
            else
                statusMessage = "SAVE FAILED — " + autosave.LastSaveError;
        }

        private static string Money(long amount)
        {
            return "₹" + amount.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}