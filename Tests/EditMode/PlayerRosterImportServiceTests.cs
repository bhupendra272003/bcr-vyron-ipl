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

        
        [Test]
        public void ImportsBomReorderedHeadersCrLfAndEscapedMultilineNames()
        {
            string csv = "\uFEFFage,displayName,basePrice,role,countryName,countryCode\r\n" +
                "24,\"O\"\"Neil,\r\n Junior\",2500000,Batter,India,IND\r\n";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                csv, "Reviewed roster", "https://example.org/roster", "2026");

            Assert.IsTrue(batch.IsSuccess, string.Join(" ", batch.errors));
            Assert.AreEqual(1, batch.entries.Count);
            Assert.AreEqual("O\"Neil,\r\n Junior", batch.entries[0].player.displayName);
            Assert.AreEqual(2, batch.entries[0].sourceRow);
        }

        [Test]
        public void RejectsDuplicateHeadersBeforeReadingPlayerRows()
        {
            string csv = "displayName,countryCode,countryName,age,role,basePrice,AGE\n" +
                "Player One,IND,India,24,Batter,1000000,24";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                csv, "Source", "", "2026");

            Assert.IsFalse(batch.IsSuccess);
            Assert.AreEqual(0, batch.entries.Count);
            StringAssert.Contains("Duplicate CSV header", batch.errors[0]);
        }

        [Test]
        public void MixedValidAndInvalidRowsNeverReportBatchSuccess()
        {
            string csv = Header +
                "\nValid Player,IND,India,24,Batter,1000000" +
                "\nInvalid Player,IND,India,15,Bowler,1000000";
            PlayerRosterImportBatch batch = PlayerRosterImportService.ImportCsv(
                csv, "Source", "", "2026");

            Assert.IsFalse(batch.IsSuccess);
            Assert.AreEqual(1, batch.entries.Count);
            Assert.AreEqual(1, batch.errors.Count);
            StringAssert.Contains("Row 3", batch.errors[0]);
        }

        [Test]
        public void ManualReviewRequiresCitedHttpSourceReviewerAndNotes()
        {
            PlayerRecord player = PlayerRosterImportService.ImportCsv(
                Header + "\\nReview Candidate,IND,India,24,Batter,1000000",
                "Official source", "https://example.org/roster", "2027").entries[0].player;

            Assert.IsFalse(PlayerRosterReviewService.IsManuallyReviewed(player));
            Assert.Throws<System.ArgumentException>(() =>
                PlayerRosterReviewService.MarkManuallyReviewed(player, "", "Checked identity"));
            Assert.Throws<System.ArgumentException>(() =>
                PlayerRosterReviewService.MarkManuallyReviewed(player, "Reviewer", ""));
            Assert.IsFalse(PlayerRosterReviewService.IsManuallyReviewed(player));

            PlayerRosterReviewService.MarkManuallyReviewed(
                player, "BCR roster reviewer", "Matched player name and nationality against cited official roster.");

            Assert.AreEqual(PlayerRosterVerificationStatus.ManuallyReviewed,
                player.rosterProvenance.verificationStatus);
            Assert.IsTrue(PlayerRosterReviewService.IsManuallyReviewed(player));
            Assert.Greater(player.rosterProvenance.reviewedUtcTicks, 0);
        }

        [Test]
        public void SourceCitedOrUserProvidedRecordsCannotPassManualReviewGate()
        {
            PlayerRosterImportBatch cited = PlayerRosterImportService.ImportCsv(
                Header + "\\nCited Player,IND,India,24,Batter,1000000",
                "Source", "https://example.org/roster", "2027");
            PlayerRosterImportBatch supplied = PlayerRosterImportService.ImportCsv(
                Header + "\\nSupplied Player,IND,India,24,Batter,1000000",
                "User file", "", "2027");

            Assert.IsFalse(PlayerRosterReviewService.IsManuallyReviewed(cited.entries[0].player));
            Assert.IsFalse(PlayerRosterReviewService.IsManuallyReviewed(supplied.entries[0].player));
        }

        [Test]
        public void ManualReviewRejectsMissingOrInvalidSourceUrl()
        {
            PlayerRecord player = PlayerRosterImportService.ImportCsv(
                Header + "\\nLocal Player,IND,India,24,Batter,1000000",
                "User file", "", "2027").entries[0].player;

            Assert.Throws<System.InvalidOperationException>(() =>
                PlayerRosterReviewService.MarkManuallyReviewed(
                    player, "Reviewer", "Checked identity against an official source."));
            Assert.IsFalse(PlayerRosterReviewService.IsManuallyReviewed(player));
        }
    }
}
