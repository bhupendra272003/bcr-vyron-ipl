using System;
using IPLLegends.Players;

namespace IPLLegends.Players
{
    /// <summary>
    /// Records an explicit human review of an imported player's identity against its cited source.
    /// A URL alone is only SourceCited; it never promotes a record to ManuallyReviewed.
    /// </summary>
    public static class PlayerRosterReviewService
    {
        public static void MarkManuallyReviewed(PlayerRecord player, string reviewerName, string reviewNotes)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (player.rosterProvenance == null)
                throw new InvalidOperationException("Player has no roster source provenance.");
            if (string.IsNullOrWhiteSpace(player.displayName) ||
                string.IsNullOrWhiteSpace(player.countryCode) ||
                string.IsNullOrWhiteSpace(player.countryName))
                throw new InvalidOperationException("Player identity must be complete before review.");
            if (string.IsNullOrWhiteSpace(reviewerName))
                throw new ArgumentException("Reviewer name is required.", nameof(reviewerName));
            if (string.IsNullOrWhiteSpace(reviewNotes))
                throw new ArgumentException("Review notes are required.", nameof(reviewNotes));

            Uri source;
            string sourceUrl = player.rosterProvenance.sourceUrl;
            if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out source) ||
                (source.Scheme != Uri.UriSchemeHttp && source.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException("A valid HTTP or HTTPS source URL is required before manual review.");

            player.rosterProvenance.reviewedBy = reviewerName.Trim();
            player.rosterProvenance.reviewNotes = reviewNotes.Trim();
            player.rosterProvenance.reviewedUtcTicks = DateTime.UtcNow.Ticks;
            player.rosterProvenance.verificationStatus = PlayerRosterVerificationStatus.ManuallyReviewed;
        }

        public static bool IsManuallyReviewed(PlayerRecord player)
        {
            if (player == null || player.rosterProvenance == null) return false;
            PlayerRosterProvenance provenance = player.rosterProvenance;
            Uri source;
            return provenance.verificationStatus == PlayerRosterVerificationStatus.ManuallyReviewed &&
                !string.IsNullOrWhiteSpace(provenance.sourceName) &&
                !string.IsNullOrWhiteSpace(provenance.season) &&
                !string.IsNullOrWhiteSpace(provenance.reviewedBy) &&
                !string.IsNullOrWhiteSpace(provenance.reviewNotes) &&
                provenance.reviewedUtcTicks > 0 &&
                Uri.TryCreate(provenance.sourceUrl, UriKind.Absolute, out source) &&
                (source.Scheme == Uri.UriSchemeHttp || source.Scheme == Uri.UriSchemeHttps);
        }
    }
}