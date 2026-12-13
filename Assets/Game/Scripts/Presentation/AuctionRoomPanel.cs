using System;
using System.Globalization;
using System.Linq;
using IPLLegends.Application;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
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
        private string newPlayerName = string.Empty;
        private string newPlayerCountryCode = "IND";
        private string newPlayerCountryName = "India";
        private string newPlayerAge = "24";
        private string newPlayerBasePrice = "2000000";
        private int newPlayerRoleIndex;
        private string rosterSourceName = "User supplied roster";
        private string rosterSourceUrl = string.Empty;
        private string rosterSeason = "2026";
        private string rosterCsv = string.Empty;
        private bool showCsvImporter;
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
            GUILayout.Label("PLAYER ROSTER — MANUAL ENTRY OR CSV IMPORT", GUI.skin.box);
            GUILayout.Label("Only import records you can substantiate. A supplied source link is recorded, not independently certified.");
            GUILayout.Label("Source name / season");
            GUILayout.BeginHorizontal();
            rosterSourceName = GUILayout.TextField(rosterSourceName, GUILayout.Height(36f));
            rosterSeason = GUILayout.TextField(rosterSeason, GUILayout.Height(36f));
            GUILayout.EndHorizontal();
            GUILayout.Label("Source URL (optional; HTTP/HTTPS)");
            rosterSourceUrl = GUILayout.TextField(rosterSourceUrl, GUILayout.Height(36f));
            if (GUILayout.Button(showCsvImporter ? "HIDE CSV IMPORT" : "IMPORT ROSTER FROM CSV", GUILayout.Height(42f)))
                showCsvImporter = !showCsvImporter;
            if (showCsvImporter)
            {
                GUILayout.Label("Required CSV columns: displayName,countryCode,countryName,age,role,basePrice");
                rosterCsv = GUILayout.TextArea(rosterCsv, GUILayout.MinHeight(110f));
                if (GUILayout.Button("VALIDATE & IMPORT ALL CSV ROWS", GUILayout.Height(46f)))
                    ImportRosterCsv();
            }
            GUILayout.Space(8f);
            GUILayout.Label("ADD ONE PLAYER MANUALLY", GUI.skin.box);
            GUILayout.Label("Player name");
            newPlayerName = GUILayout.TextField(newPlayerName, GUILayout.Height(38f));
            GUILayout.Label("Country code / country name");
            GUILayout.BeginHorizontal();
            newPlayerCountryCode = GUILayout.TextField(newPlayerCountryCode, GUILayout.Height(38f));
            newPlayerCountryName = GUILayout.TextField(newPlayerCountryName, GUILayout.Height(38f));
            GUILayout.EndHorizontal();
            GUILayout.Label("Age / role");
            GUILayout.BeginHorizontal();
            newPlayerAge = GUILayout.TextField(newPlayerAge, GUILayout.Height(38f));
            newPlayerRoleIndex = GUILayout.SelectionGrid(newPlayerRoleIndex,
                new[] { "Batter", "WK", "All-rounder", "Bowling AR", "Bowler" }, 2, GUILayout.Height(64f));
            GUILayout.EndHorizontal();
            GUILayout.Label("Base price (whole rupees)");
            newPlayerBasePrice = GUILayout.TextField(newPlayerBasePrice, GUILayout.Height(38f));
            if (GUILayout.Button("ADD PLAYER TO AUCTION", GUILayout.Height(46f)))
                AddPlayerLot();
            GUILayout.Space(10f);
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
                        bidAmountText = room.GetNextMinimumBidForLot(lot.lotId).ToString(CultureInfo.InvariantCulture);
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

        private void AddPlayerLot()
        {
            int age;
            long basePrice;
            if (string.IsNullOrWhiteSpace(newPlayerName) ||
                string.IsNullOrWhiteSpace(newPlayerCountryName) ||
                string.IsNullOrWhiteSpace(newPlayerCountryCode) ||
                newPlayerCountryCode.Trim().Length != 3)
            {
                statusMessage = "Enter the player's name and valid three-letter country details.";
                return;
            }
            if (!int.TryParse(newPlayerAge, NumberStyles.None, CultureInfo.InvariantCulture, out age) ||
                age < 16 || age > 50)
            {
                statusMessage = "Player age must be between 16 and 50.";
                return;
            }
            if (!Enum.IsDefined(typeof(PlayerRole), newPlayerRoleIndex))
            {
                statusMessage = "Choose a valid player role.";
                return;
            }
            if (!long.TryParse(newPlayerBasePrice, NumberStyles.None, CultureInfo.InvariantCulture, out basePrice) ||
                basePrice <= 0)
            {
                statusMessage = "Base price must be a positive whole-number rupee amount.";
                return;
            }

            try
            {
                if (string.IsNullOrWhiteSpace(rosterSourceName) || string.IsNullOrWhiteSpace(rosterSeason))
                {
                    statusMessage = "Enter a source name and season for player provenance.";
                    return;
                }
                if (!string.IsNullOrWhiteSpace(rosterSourceUrl))
                {
                    Uri sourceUri;
                    if (!Uri.TryCreate(rosterSourceUrl, UriKind.Absolute, out sourceUri) ||
                        (sourceUri.Scheme != Uri.UriSchemeHttp && sourceUri.Scheme != Uri.UriSchemeHttps))
                    {
                        statusMessage = "Source URL must use HTTP or HTTPS.";
                        return;
                    }
                }
                PlayerRecord player = PlayerRecord.Create(newPlayerName, newPlayerCountryCode,
                    newPlayerCountryName, age, (PlayerRole)newPlayerRoleIndex);
                player.rosterProvenance = new PlayerRosterProvenance
                {
                    sourceName = rosterSourceName.Trim(),
                    sourceUrl = rosterSourceUrl.Trim(),
                    season = rosterSeason.Trim(),
                    importedUtcTicks = DateTime.UtcNow.Ticks,
                    verificationStatus = string.IsNullOrWhiteSpace(rosterSourceUrl)
                        ? PlayerRosterVerificationStatus.UserProvided
                        : PlayerRosterVerificationStatus.SourceCited
                };
                if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
                {
                    statusMessage = "This player's nationality is not eligible for this game mode.";
                    return;
                }
                string lotId = "LOT-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                AuctionLot lot = room.OpenLot(lotId, player, basePrice);
                selectedLotId = lot.lotId;
                bidAmountText = room.GetNextMinimumBidForLot(lot.lotId).ToString(CultureInfo.InvariantCulture);
                if (autosave.TrySaveNow())
                {
                    statusMessage = "Player lot added and saved. Confirm the player details before bidding.";
                    newPlayerName = string.Empty;
                }
                else
                {
                    statusMessage = "Lot was added in memory but SAVE FAILED — " + autosave.LastSaveError;
                }
            }
            catch (Exception exception)
            {
                statusMessage = "Could not add player lot: " + exception.Message;
                Debug.LogException(exception, this);
            }
        }

        private void ImportRosterCsv()
        {
            try
            {
                PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                    rosterCsv, rosterSourceName, rosterSourceUrl, rosterSeason);
                if (!batch.IsSuccess)
                {
                    statusMessage = "Roster import rejected: " + string.Join(" ", batch.errors);
                    return;
                }

                var existing = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (AuctionLot lot in room.GetOpenLots())
                    existing.Add(lot.player.countryCode + "|" + lot.player.displayName.Trim());
                foreach (FranchiseRecord franchise in room.GetFranchises())
                    foreach (PlayerRecord player in room.GetSquad(franchise.franchiseId))
                        if (player != null)
                            existing.Add(player.countryCode + "|" + player.displayName.Trim());

                foreach (PlayerRosterImportEntry entry in batch.entries)
                {
                    string key = entry.player.countryCode + "|" + entry.player.displayName.Trim();
                    if (existing.Contains(key))
                    {
                        statusMessage = "Import rejected: player already exists in this auction or a franchise squad (" +
                            entry.player.displayName + "). No rows were added.";
                        return;
                    }
                    existing.Add(key);
                }

                foreach (PlayerRosterImportEntry entry in batch.entries)
                {
                    string lotId = "LOT-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant();
                    room.OpenLot(lotId, entry.player, entry.basePrice);
                }
                if (autosave.TrySaveNow())
                {
                    AuctionLot first = room.GetOpenLots().FirstOrDefault();
                    if (first != null)
                    {
                        selectedLotId = first.lotId;
                        bidAmountText = room.GetNextMinimumBidForLot(first.lotId).ToString(CultureInfo.InvariantCulture);
                    }
                    statusMessage = batch.entries.Count + " player lots imported and saved. Source metadata is attached to every player.";
                    rosterCsv = string.Empty;
                    showCsvImporter = false;
                }
                else
                {
                    statusMessage = "Roster lots were added in memory but SAVE FAILED — " + autosave.LastSaveError;
                }
            }
            catch (Exception exception)
            {
                statusMessage = "Roster import stopped: " + exception.Message;
                Debug.LogException(exception, this);
            }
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
                    bidAmountText = room.GetNextMinimumBidForLot(refreshed.lotId).ToString(CultureInfo.InvariantCulture);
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

            string outcome = lot.status == AuctionLotStatus.Sold
                ? "SOLD to " + lot.highestBidderFranchiseId + " for " + Money(lot.currentBid)
                : "UNSOLD. The lot can be listed again.";
            AuctionLot next = room.GetOpenLots().FirstOrDefault();
            selectedLotId = next == null ? null : next.lotId;
            bidAmountText = next == null ? string.Empty :
                room.GetNextMinimumBidForLot(next.lotId).ToString(CultureInfo.InvariantCulture);
            if (autosave.TrySaveNow())
                statusMessage = outcome + " Auction saved.";
            else
                statusMessage = outcome + " SAVE FAILED — " + autosave.LastSaveError;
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