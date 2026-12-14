using System;
using System.Collections.Generic;
using System.Linq;
using IPLLegends.Franchise;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    public enum AuctionLotStatus { Pending, Open, Sold, Unsold }

    [Serializable]
    public sealed class AuctionBid
    {
        public string lotId;
        public string franchiseId;
        public long amount;
        public bool isHuman;
    }

    [Serializable]
    public sealed class AuctionSquadSnapshot
    {
        public string franchiseId;
        public List<PlayerRecord> players = new List<PlayerRecord>();
    }

    [Serializable]
    public sealed class AuctionRoomSnapshot
    {
        public int schemaVersion = 1;
        public List<FranchiseRecord> franchises = new List<FranchiseRecord>();
        public List<AuctionSquadSnapshot> squads = new List<AuctionSquadSnapshot>();
        public List<AuctionLot> openLots = new List<AuctionLot>();
        public List<AuctionBid> bidEvents = new List<AuctionBid>();
    }

    [Serializable]
    public sealed class AuctionLot
    {
        public string lotId;
        public PlayerRecord player;
        public long basePrice;
        public long currentBid;
        public string highestBidderFranchiseId;
        public AuctionLotStatus status;
        public List<AuctionBid> bidHistory = new List<AuctionBid>();
    }

    public sealed class AuctionBidResult
    {
        public bool accepted;
        public string error;
        public long nextMinimumBid;
        public string leadingFranchiseId;
    }

    /// <summary>
    /// Deterministic offline auction-room rules and AI bidding. UI supplies lots and human bids;
    /// this service owns bid validation, AI valuation, purse limits and contract finalization.
    /// </summary>
    public sealed class AuctionRoomService
    {
        public const long MinimumBidIncrement = 500000L;
        public const int MaximumSquadSize = 25;
        public const int MinimumSquadSize = 18;
        public const int MaximumOverseasPlayers = 8;

        private readonly List<FranchiseRecord> franchises;
        private readonly Dictionary<string, List<PlayerRecord>> squads;
        private readonly HashSet<string> soldPlayerIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> openLotPlayerIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, AuctionLot> openLotsById = new Dictionary<string, AuctionLot>(StringComparer.Ordinal);
        private readonly List<AuctionBid> bidEvents = new List<AuctionBid>();

        public AuctionRoomService(IList<FranchiseRecord> teams,
            IDictionary<string, List<PlayerRecord>> existingSquads)
        {
            if (teams == null || teams.Count < 2) throw new ArgumentException("At least two franchises are required.", nameof(teams));
            franchises = teams.Where(t => t != null && t.finance != null && !string.IsNullOrWhiteSpace(t.franchiseId)).ToList();
            if (franchises.Count != teams.Count) throw new ArgumentException("Every franchise needs an ID and finance record.", nameof(teams));
            if (franchises.Select(t => t.franchiseId).Distinct(StringComparer.Ordinal).Count() != franchises.Count)
                throw new ArgumentException("Franchise IDs must be unique.", nameof(teams));

            squads = new Dictionary<string, List<PlayerRecord>>(StringComparer.Ordinal);
            var existingPlayerIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var team in franchises)
            {
                List<PlayerRecord> squad;
                squads[team.franchiseId] = existingSquads != null && existingSquads.TryGetValue(team.franchiseId, out squad) && squad != null
                    ? new List<PlayerRecord>(squad) : new List<PlayerRecord>();
                foreach (var player in squads[team.franchiseId])
                {
                    if (player == null || string.IsNullOrWhiteSpace(player.playerId))
                        throw new ArgumentException("Every existing squad entry must have a player record and unique player ID.", nameof(existingSquads));
                    if (!existingPlayerIds.Add(player.playerId.Trim()))
                        throw new ArgumentException("An existing player cannot appear more than once across auction squads: " + player.playerId, nameof(existingSquads));
                    if (player.contract != null && player.contract.IsActive)
                    {
                        if (!string.Equals(player.contract.franchiseId, team.franchiseId, StringComparison.Ordinal))
                            throw new ArgumentException("An active existing player contract must match its squad franchise: " + player.displayName, nameof(existingSquads));
                        soldPlayerIds.Add(player.playerId);
                    }
                }
            }
        }

        /// <summary>Creates a serializable checkpoint of every franchise, squad and active auction lot.</summary>
        public AuctionRoomSnapshot ExportSnapshot()
        {
            var snapshot = new AuctionRoomSnapshot();
            foreach (FranchiseRecord franchise in franchises)
                snapshot.franchises.Add(franchise);
            foreach (KeyValuePair<string, List<PlayerRecord>> entry in squads)
                snapshot.squads.Add(new AuctionSquadSnapshot
                {
                    franchiseId = entry.Key,
                    players = new List<PlayerRecord>(entry.Value)
                });
            foreach (AuctionLot lot in openLotsById.Values.OrderBy(x => x.lotId, StringComparer.Ordinal))
                snapshot.openLots.Add(new AuctionLot
                {
                    lotId = lot.lotId, player = lot.player, basePrice = lot.basePrice,
                    currentBid = lot.currentBid, highestBidderFranchiseId = lot.highestBidderFranchiseId,
                    status = lot.status, bidHistory = new List<AuctionBid>(lot.bidHistory)
                });
            foreach (AuctionBid bid in bidEvents)
                snapshot.bidEvents.Add(new AuctionBid
                {
                    lotId = bid.lotId, franchiseId = bid.franchiseId,
                    amount = bid.amount, isHuman = bid.isHuman
                });
            return snapshot;
        }

        /// <summary>Restores a checkpoint by replaying the ordered bid event stream through live rules.</summary>
        public static AuctionRoomService RestoreSnapshot(AuctionRoomSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (snapshot.schemaVersion != 1)
                throw new InvalidOperationException("Auction save uses an unsupported schema version.");
            if (snapshot.franchises == null || snapshot.squads == null ||
                snapshot.openLots == null || snapshot.bidEvents == null)
                throw new InvalidOperationException("Auction save is incomplete.");

            var squads = new Dictionary<string, List<PlayerRecord>>(StringComparer.Ordinal);
            foreach (AuctionSquadSnapshot squad in snapshot.squads)
            {
                if (squad == null || string.IsNullOrWhiteSpace(squad.franchiseId) ||
                    squads.ContainsKey(squad.franchiseId) || squad.players == null)
                    throw new InvalidOperationException("Auction save contains an invalid squad checkpoint.");
                squads.Add(squad.franchiseId, new List<PlayerRecord>(squad.players));
            }

            var room = new AuctionRoomService(snapshot.franchises, squads);
            var expected = new Dictionary<string, AuctionLot>(StringComparer.Ordinal);
            foreach (AuctionLot savedLot in snapshot.openLots)
            {
                if (savedLot == null || string.IsNullOrWhiteSpace(savedLot.lotId) ||
                    savedLot.player == null || savedLot.status != AuctionLotStatus.Open)
                    throw new InvalidOperationException("Auction save contains an invalid open lot.");
                expected.Add(savedLot.lotId, savedLot);
                room.OpenLot(savedLot.lotId, savedLot.player, savedLot.basePrice);
            }

            foreach (AuctionBid bid in snapshot.bidEvents)
            {
                if (bid == null || string.IsNullOrWhiteSpace(bid.lotId))
                    throw new InvalidOperationException("Auction save contains an invalid bid event.");
                AuctionLot lot;
                if (!room.openLotsById.TryGetValue(bid.lotId, out lot))
                    throw new InvalidOperationException("Auction bid references a lot that is not open.");
                AuctionBidResult replayed = room.PlaceBid(lot, bid.franchiseId, bid.amount, bid.isHuman);
                if (!replayed.accepted)
                    throw new InvalidOperationException("Auction bid history cannot be restored: " + replayed.error);
            }

            foreach (KeyValuePair<string, AuctionLot> entry in expected)
            {
                AuctionLot restored = room.openLotsById[entry.Key];
                AuctionLot saved = entry.Value;
                if (restored.currentBid != saved.currentBid ||
                    !string.Equals(restored.highestBidderFranchiseId ?? string.Empty,
                        saved.highestBidderFranchiseId ?? string.Empty, StringComparison.Ordinal))
                    throw new InvalidOperationException("Auction checkpoint does not match its replayed bid history.");
            }
            return room;
        }

        public AuctionLot GetOpenLot(string lotId)
        {
            AuctionLot lot;
            return !string.IsNullOrWhiteSpace(lotId) && openLotsById.TryGetValue(lotId, out lot) ? lot : null;
        }

        public IReadOnlyList<AuctionLot> GetOpenLots()
        {
            return openLotsById.Values.OrderBy(x => x.lotId, StringComparer.Ordinal).ToList().AsReadOnly();
        }

        public IReadOnlyList<FranchiseRecord> GetFranchises()
        {
            return franchises.AsReadOnly();
        }

        public FranchiseRecord GetFranchise(string franchiseId)
        {
            return franchises.Find(team => team.franchiseId == franchiseId);
        }

        public long GetNextMinimumBidForLot(string lotId)
        {
            AuctionLot lot = GetOpenLot(lotId);
            if (lot == null) throw new ArgumentException("The requested auction lot is not open.", nameof(lotId));
            return GetNextMinimumBid(lot);
        }

        public long GetAvailablePurseForBid(string franchiseId, string lotId)
        {
            AuctionLot lot = GetOpenLot(lotId);
            if (lot == null) throw new ArgumentException("The requested auction lot is not open.", nameof(lotId));
            return GetAvailablePurse(franchiseId, lot);
        }

        public IReadOnlyList<PlayerRecord> GetSquad(string franchiseId)
        {
            List<PlayerRecord> squad;
            if (!squads.TryGetValue(franchiseId ?? string.Empty, out squad))
                throw new ArgumentException("Unknown franchise.", nameof(franchiseId));
            return squad.AsReadOnly();
        }

        public AuctionLot OpenLot(string lotId, PlayerRecord player, long basePrice)
        {
            if (string.IsNullOrWhiteSpace(lotId)) throw new ArgumentException("Lot ID is required.", nameof(lotId));
            string normalizedLotId = lotId.Trim();
            if (openLotsById.ContainsKey(normalizedLotId))
                throw new InvalidOperationException("An auction lot with this ID is already open.");
            if (player == null || string.IsNullOrWhiteSpace(player.playerId) || string.IsNullOrWhiteSpace(player.displayName))
                throw new ArgumentException("A valid player is required.", nameof(player));
            if (!PlayerEligibilityPolicy.IsEligible(player.countryCode))
                throw new InvalidOperationException("This player's nationality is not eligible.");
            if (basePrice <= 0) throw new ArgumentOutOfRangeException(nameof(basePrice));
            if (soldPlayerIds.Contains(player.playerId) || openLotPlayerIds.Contains(player.playerId) ||
                (player.contract != null && player.contract.IsActive))
                throw new InvalidOperationException("This player is already contracted, sold, or listed in another open lot.");

            player.Normalize();
            var lot = new AuctionLot { lotId = normalizedLotId, player = player, basePrice = basePrice,
                currentBid = 0L, status = AuctionLotStatus.Open, bidHistory = new List<AuctionBid>() };
            openLotPlayerIds.Add(player.playerId);
            openLotsById.Add(normalizedLotId, lot);
            return lot;
        }

        public AuctionBidResult PlaceHumanBid(AuctionLot lot, string franchiseId, long amount)
        {
            return PlaceBid(lot, franchiseId, amount, true);
        }

        public IReadOnlyList<AuctionBidResult> RunAiBidding(AuctionLot lot, string humanFranchiseId)
        {
            ValidateOpenLot(lot);
            var results = new List<AuctionBidResult>();
            // Stable order makes offline saves/replays reproducible.
            foreach (FranchiseRecord team in franchises.OrderBy(t => t.franchiseId, StringComparer.Ordinal))
            {
                if (team.franchiseId == humanFranchiseId) continue;
                long availablePurse = GetAvailablePurse(team.franchiseId, lot);
                long valuation = Math.Min(
                    GetAiMaximumValuation(lot.player, team, squads[team.franchiseId]),
                    availablePurse);
                long next = GetNextMinimumBid(lot);
                if (availablePurse >= next && valuation >= next &&
                    CanRosterAdd(team.franchiseId, lot.player, lot))
                {
                    AuctionBidResult bid = PlaceBid(lot, team.franchiseId, next, false);
                    if (bid.accepted) results.Add(bid);
                }
            }
            return results.AsReadOnly();
        }

        public long GetAiMaximumValuation(PlayerRecord player, FranchiseRecord team, IList<PlayerRecord> squad)
        {
            if (player == null || team == null || team.finance == null) return 0L;
            int batting = player.attributes == null ? 50 : player.attributes.batting;
            int bowling = player.attributes == null ? 50 : player.attributes.bowling;
            int fielding = player.attributes == null ? 50 : player.attributes.fielding;
            int roleNeed = 0;
            if (squad != null)
            {
                int sameRole = squad.Count(p => p != null && p.role == player.role);
                roleNeed = Math.Max(0, 4 - sameRole) * 3;
            }
            int rating = Math.Max(batting, bowling) * 2 + fielding / 2 + roleNeed;
            long valuation = (long)Math.Max(1, rating) * 100000L;
            return Math.Min(team.finance.playerPurse, valuation);
        }

        public bool CloseLot(AuctionLot lot, int contractSeasons, out string error)
        {
            error = null;
            ValidateOpenLot(lot);
            if (soldPlayerIds.Contains(lot.player.playerId))
                return Fail("This player has already been sold in this auction.", out error);

            if (lot.currentBid <= 0 || string.IsNullOrWhiteSpace(lot.highestBidderFranchiseId))
            {
                lot.status = AuctionLotStatus.Unsold;
                ReleaseOpenLot(lot);
                return true;
            }

            FranchiseRecord winner = franchises.Find(t => t.franchiseId == lot.highestBidderFranchiseId);
            if (winner == null || !CanRosterAdd(winner.franchiseId, lot.player, lot) ||
                lot.currentBid > GetAvailablePurse(winner.franchiseId, lot))
                return Fail("Winning franchise no longer satisfies committed purse or squad eligibility.", out error);
            if (!PlayerAuctionService.TrySignPlayer(winner, lot.player, lot.currentBid, contractSeasons, out error))
                return false;
            squads[winner.franchiseId].Add(lot.player);
            soldPlayerIds.Add(lot.player.playerId);
            lot.status = AuctionLotStatus.Sold;
            ReleaseOpenLot(lot);
            return true;
        }

        public List<string> ValidateTournamentSquads()
        {
            var errors = new List<string>();
            foreach (FranchiseRecord team in franchises)
            {
                List<PlayerRecord> squad = squads[team.franchiseId];
                SquadCompositionResult result = SquadCompositionPolicy.ValidateComplete(squad);
                foreach (string error in result.Errors) errors.Add(team.franchiseId + ": " + error);
            }
            return errors;
        }

        private AuctionBidResult PlaceBid(AuctionLot lot, string franchiseId, long amount, bool human)
        {
            ValidateOpenLot(lot);
            FranchiseRecord team = franchises.Find(t => t.franchiseId == franchiseId);
            if (team == null) return Reject("Unknown bidding franchise.", lot);
            if (lot.highestBidderFranchiseId == franchiseId) return Reject("This franchise is already the highest bidder.", lot);
            long minimum = GetNextMinimumBid(lot);
            if (lot.currentBid > 0 && lot.currentBid > long.MaxValue - MinimumBidIncrement)
                return Reject("The bid has reached the maximum supported amount.", lot);
            if (amount < minimum) return Reject("Bid must be at least the next minimum bid.", lot);
            if (amount > GetAvailablePurse(franchiseId, lot)) return Reject("Bid exceeds the uncommitted player purse.", lot);
            if (!CanRosterAdd(franchiseId, lot.player, lot)) return Reject("Bid would violate squad size or overseas eligibility.", lot);
            lot.currentBid = amount;
            lot.highestBidderFranchiseId = franchiseId;
            var bid = new AuctionBid { lotId = lot.lotId, franchiseId = franchiseId, amount = amount, isHuman = human };
            lot.bidHistory.Add(bid);
            bidEvents.Add(bid);
            return new AuctionBidResult { accepted = true, nextMinimumBid = GetNextMinimumBid(lot), leadingFranchiseId = franchiseId };
        }

        private bool CanRosterAdd(string franchiseId, PlayerRecord player, AuctionLot excludedLot)
        {
            FranchiseRecord team = franchises.Find(t => t.franchiseId == franchiseId);
            if (team == null || player == null) return false;

            var projectedSquad = new List<PlayerRecord>(squads[franchiseId]);
            foreach (AuctionLot committedLot in openLotsById.Values)
            {
                if (!ReferenceEquals(committedLot, excludedLot) &&
                    committedLot.highestBidderFranchiseId == franchiseId)
                    projectedSquad.Add(committedLot.player);
            }

            if (projectedSquad.Any(p => p != null && p.playerId == player.playerId) ||
                projectedSquad.Count >= MaximumSquadSize) return false;
            projectedSquad.Add(player);
            int overseas = projectedSquad.Count(p => p != null && PlayerEligibilityPolicy.CountsAsOverseas(p.countryCode));
            int associate = projectedSquad.Count(p => p != null && PlayerEligibilityPolicy.IsAssociateCountry(p.countryCode));
            return overseas <= MaximumOverseasPlayers &&
                (overseas < MaximumOverseasPlayers || associate > 0) &&
                projectedSquad.All(p => p != null && PlayerEligibilityPolicy.IsEligible(p.countryCode));
        }

        private long GetAvailablePurse(string franchiseId, AuctionLot excludedLot)
        {
            FranchiseRecord team = franchises.Find(t => t.franchiseId == franchiseId);
            if (team == null || team.finance == null || team.finance.playerPurse <= 0) return 0L;

            long available = team.finance.playerPurse;
            foreach (AuctionLot committedLot in openLotsById.Values)
            {
                if (!ReferenceEquals(committedLot, excludedLot) &&
                    committedLot.highestBidderFranchiseId == franchiseId)
                {
                    if (committedLot.currentBid >= available) return 0L;
                    available -= committedLot.currentBid;
                }
            }
            return available;
        }

        private void ValidateOpenLot(AuctionLot lot)
        {
            if (lot == null || lot.player == null) throw new ArgumentNullException(nameof(lot));
            AuctionLot registered;
            if (lot.status != AuctionLotStatus.Open || string.IsNullOrWhiteSpace(lot.lotId) ||
                !openLotsById.TryGetValue(lot.lotId, out registered) || !ReferenceEquals(registered, lot))
                throw new InvalidOperationException("Auction lot is not open in this auction room.");
        }

        private void ReleaseOpenLot(AuctionLot lot)
        {
            openLotsById.Remove(lot.lotId);
            openLotPlayerIds.Remove(lot.player.playerId);
            // Closed lots are no longer part of a resumable checkpoint; discard their
            // replay events so restoring an active auction never references a closed lot.
            bidEvents.RemoveAll(bid => bid != null && bid.lotId == lot.lotId);
        }

        private static long GetNextMinimumBid(AuctionLot lot)
        {
            if (lot.currentBid == 0) return lot.basePrice;
            return lot.currentBid > long.MaxValue - MinimumBidIncrement
                ? long.MaxValue : lot.currentBid + MinimumBidIncrement;
        }

        private static AuctionBidResult Reject(string message, AuctionLot lot)
        {
            return new AuctionBidResult { accepted = false, error = message,
                nextMinimumBid = GetNextMinimumBid(lot), leadingFranchiseId = lot.highestBidderFranchiseId };
        }

        private static bool Fail(string message, out string error) { error = message; return false; }
    }
}