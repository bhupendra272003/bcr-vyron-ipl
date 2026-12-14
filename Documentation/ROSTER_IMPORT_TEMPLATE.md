# Player roster import contract (M140)

## Purpose
This is the intake contract for sourced player identities. It is not itself a roster and contains no invented player names. Import only records whose source document has been checked by a human.

## CSV columns
The importer currently requires these six semantic columns (header matching is case-insensitive; additional columns are ignored):

| Column | Required | Meaning |
|---|---:|---|
| displayName | yes | Player's name exactly as printed by the source |
| countryCode | yes | Three-letter country code |
| countryName | yes | Country name |
| age | yes | Whole number, 16–50; omit a row if the source does not provide age |
| role | yes | Batter, WicketKeeperBatter, AllRounder, BowlingAllRounder, or Bowler |
| basePrice | yes | Positive whole-number game amount; use only when the source publishes a reserve price |

Do not fill unknown fields with guesses. For source types that do not publish a reserve price, extend the importer schema before importing those records; do not invent a base price.

## Provenance fields
For every import, pass sourceName (exact publisher/document title), sourceUrl (direct HTTP(S) URL; optional only for explicitly user-provided data), and season. Record publication date and checked date in the source register.

SourceCited means a URL was attached; it does not mean independently verified. ManuallyReviewed must be set only after a human checks the source document and imported rows. UserProvided must not be described as official or verified.

## Current 2027 source window (checked 14 Dec 2026)
- Official IPL 2027 retention advisory (18 Nov 2026): https://www.iplt20.com/news/article/tata-ipl-2027-player-retentions-announced
- Official IPL 2027 final auction list advisory (3 Dec 2026): https://www.iplt20.com/news/article/tata-ipl-2027-player-auction-list-announced
- Official auction-list PDF (3 Dec 2026): https://www.iplt20.com/cms/files/jot2qw8s50z1/1C2rzkzPKzoAooxX6DUxJ2/98f575a1549feb25c4834476e1cfd4cb/TATA_IPL_2027_Auction_List_3rd_December.pdf

The auction is scheduled for 16 Dec 2026. Until official results are published, do not assign auction-pool players to a final 2027 franchise squad or claim a sold price/team. Official IPL franchise retention lists do not map directly onto the game's custom Rajputana Royals or Assam Guardians.

## Data integrity rules
- Keep source facts (name, nationality, age, role, reserve price) separate from game-generated attributes/ratings.
- Do not claim ratings, potential, or AI valuations are official player data.
- Bangladesh/Pakistan exclusion is a custom game eligibility rule, not an official IPL rule.
- The final auction pool has only two Associate-nation players; it cannot by itself guarantee one Associate player in each of ten squads. Do not silently fabricate the shortage away.
- A cited URL is not proof that every row was transcribed correctly. Record manual review separately.
