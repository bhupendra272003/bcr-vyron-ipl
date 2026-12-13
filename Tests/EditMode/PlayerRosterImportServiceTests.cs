using NUnit.Framework;
using IPLLegends.Players;

namespace IPLLegends.Tests
{
    public sealed class PlayerRosterImportServiceTests
    {
        private const string Header = "displayName,countryCode,countryName,age,role,basePrice";

        [Test]
        public void ImportsQuotedPlayerNamesAndRetainsSourceProvenance()
        {
            string csv = Header + "\n\"Singh, Junior\",IND,India,24,Batter,2500000";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                csv, "Official squad list", "https://example.org/roster", "2026");

            Assert.IsTrue(batch.IsSuccess, string.Join(" ", batch.errors));
            Assert.AreEqual(1, batch.entries.Count);
            Assert.AreEqual("Singh, Junior", batch.entries[0].player.displayName);
            Assert.AreEqual(2500000L, batch.entries[0].basePrice);
            Assert.AreEqual("Official squad list", batch.entries[0].player.rosterProvenance.sourceName);
            Assert.AreEqual("2026", batch.entries[0].player.rosterProvenance.season);
            Assert.AreEqual(PlayerRosterVerificationStatus.SourceCited,
                batch.entries[0].player.rosterProvenance.verificationStatus);
        }

        [Test]
        public void ImportsUserProvidedDataWithoutClaimingItIsVerified()
        {
            string csv = Header + "\nPlayer One,IND,India,24,WicketKeeperBatter,1000000";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(csv, "User supplied file", "", "2026");

            Assert.IsTrue(batch.IsSuccess, string.Join(" ", batch.errors));
            Assert.AreEqual(PlayerRosterVerificationStatus.UserProvided,
                batch.entries[0].player.rosterProvenance.verificationStatus);
        }

        [Test]
        public void RejectsMissingSourceNameOrSeason()
        {
            string csv = Header + "\nPlayer One,IND,India,24,Batter,1000000";

            PlayerRosterImportBatch noSource = PlayerRosterImportService.ImportCsv(csv, "", "", "2026");
            PlayerRosterImportBatch noSeason = PlayerRosterImportService.ImportCsv(csv, "Source", "", "");

            Assert.IsFalse(noSource.IsSuccess);
            Assert.IsFalse(noSeason.IsSuccess);
        }

        [Test]
        public void RejectsBlockedNationalityAndInvalidPlayerFields()
        {
            string csv = Header + "\nBlocked Player,PAK,Pakistan,24,Batter,1000000\nBad Age,IND,India,12,Batter,1000000";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(csv, "Source", "", "2026");

            Assert.IsFalse(batch.IsSuccess);
            Assert.AreEqual(0, batch.entries.Count);
            Assert.AreEqual(2, batch.errors.Count);
        }

        [Test]
        public void RejectsDuplicatePlayersAndMalformedQuotedCsv()
        {
            string duplicateCsv = Header +
                "\nPlayer One,IND,India,24,Batter,1000000" +
                "\nPlayer One,IND,India,25,Bowler,2000000";
            PlayerRosterImportBatch duplicate = PlayerRosterImportService.ImportCsv(
                duplicateCsv, "Source", "", "2026");
            PlayerRosterImportBatch malformed = PlayerRosterImportService.ImportCsv(
                Header + "\n\"Player One,IND,India,24,Batter,1000000", "Source", "", "2026");

            Assert.IsFalse(duplicate.IsSuccess);
            Assert.AreEqual(1, duplicate.errors.Count);
            Assert.IsFalse(malformed.IsSuccess);
            StringAssert.Contains("unterminated", malformed.errors[0]);
        }

        [Test]
        public void RejectsNonHttpSourceUrl()
        {
            string csv = Header + "\nPlayer One,IND,India,24,Batter,1000000";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                csv, "Source", "file:///local/roster.csv", "2026");

            Assert.IsFalse(batch.IsSuccess);
            StringAssert.Contains("HTTP", batch.errors[0]);
        }
    }
}