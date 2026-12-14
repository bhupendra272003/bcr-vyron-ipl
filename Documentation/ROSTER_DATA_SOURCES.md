# BCR's IPL — roster source register

Last checked: 14 December 2026 (IST)

## Authoritative sources

1. **Official IPL 2027 retained-player advisory (18 November 2026)**
   - https://www.iplt20.com/news/article/tata-ipl-2027-player-retentions-announced
   - Records the 10 real IPL franchise retention lists, 184 retained players (55 overseas), 89 released players and pre-auction purse/slot information.
2. **Official IPL 2027 final auction list advisory (3 December 2026)**
   - https://www.iplt20.com/news/article/tata-ipl-2027-player-auction-list-announced
   - States that the final auction pool contains 282 players (208 Indian, 74 overseas), for the auction scheduled on 16 December 2026.
3. **Official IPL 2027 auction-list PDF**
   - https://www.iplt20.com/cms/files/jot2qw8s50z1/1C2rzkzPKzoAooxX6DUxJ2/98f575a1549feb25c4834476e1cfd4cb/TATA_IPL_2027_Auction_List_3rd_December.pdf
   - Use for player identity, nationality, age, specialism, bowling style, 2026 IPL team and reserve price.

## Data cut-off and limitations

- As of this check, the 2027 player auction is scheduled for 16 December 2026. Auction purchases and post-auction final squads are therefore not yet available and must not be fabricated.
- The official IPL has ten real franchises, but BCR's game uses the user's custom ten-team universe: Rajputana Royals (RR) and Assam Guardians (AG) are custom game franchises; there is no Rajasthan Royals or Lucknow Super Giants in the playable catalog.
- Official Rajasthan Royals retention data may only be used as a clearly labelled source pool for the custom Rajputana Royals, never as evidence that Rajputana Royals is an official IPL franchise.
- The official released-player and auction lists are separate datasets. A released player is not automatically eligible for the final auction unless present in the official final auction list.
- The final auction pool contains only two Associate-nation players. Do not silently claim that the official auction list alone can supply one Associate player to every one of ten squads. The game must either use an explicitly sourced wider Associate player pool or disclose a data shortfall and block completion.
- Bangladesh and Pakistan are excluded by the game's requested eligibility policy even if an official source lists players from those countries.
- Ratings, hidden attributes, player potential, AI valuation and generated performance statistics are game balance values, not official facts. Keep them separate from sourced biographical/roster fields and label them as game-generated.

## Import requirements

Every imported player record must retain:
- canonical player name and country;
- source season and source category (retained, released, final auction list, or separately sourced Associate pool);
- source URL and source publication date;
- age and role/specialism only where the source provides them;
- reserve price only for auction-list records;
- an explicit verification state.

Never present fictional seed names as real players. Do not infer a franchise's final 2027 squad before the 16 December auction has concluded and official results are published.


## Direct Tournament safety gate (M144)

- Fresh Direct Tournament saves are blocked until a complete, source-verified roster has been imported for each selected franchise.
- The previous deterministic name generator produced fictional names and synthetic player attributes. That seed path has been removed; it must never be presented as a real-player squad.
- Existing Direct Tournament saves with at least 20 players remain subject to composition and Playing XI validation. This change does not certify the provenance of legacy saves; those require a separate audit before being described as verified.
- The importer template is a schema, not a populated official roster. Do not populate it with guessed player names, ages, roles, or reserve prices.
- The current auction list is not sufficient to fill ten custom squads with one Associate player each. Completion remains blocked until a separately sourced Associate pool is reviewed or the user explicitly changes that rule.


## Explicit review gate (M145)

- Importing a row with a URL records `SourceCited`; it does not certify the player's identity.
- Direct Tournament now requires every player in every selected squad to be `ManuallyReviewed`, with reviewer identity, review notes, review timestamp, source name, season, and a valid HTTP(S) source URL.
- The review service records this human attestation explicitly. It does not independently verify that the cited page is authoritative; the reviewer must compare the player identity and nationality against the cited source.
- All selected franchises are preflighted before any career save is changed, preventing a later missing/under-reviewed squad from leaving a partially provisioned tournament.
- Roster-to-career import/provisioning UI is still a separate integration task; the CSV importer currently validates and returns a batch but does not automatically create ten franchise careers.
