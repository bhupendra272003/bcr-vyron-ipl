using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace IPLLegends.Players
{
    [Serializable]
    public sealed class PlayerRosterImportEntry
    {
        public PlayerRecord player;
        public long basePrice;
        public int sourceRow;
    }

    [Serializable]
    public sealed class PlayerRosterImportBatch
    {
        public string sourceName;
        public string sourceUrl;
        public string season;
        public List<PlayerRosterImportEntry> entries = new List<PlayerRosterImportEntry>();
        public List<string> errors = new List<string>();
        public bool IsSuccess => errors.Count == 0 && entries.Count > 0;
    }

    /// <summary>
    /// Imports user-supplied roster CSV. It validates identity and source metadata but
    /// does not fetch, certify, or invent external player records or statistics.
    /// Required columns: displayName,countryCode,countryName,age,role,basePrice.
    /// </summary>
    public static class PlayerRosterImportService
    {
        private static readonly string[] RequiredHeaders =
        {
            "displayname", "countrycode", "countryname", "age", "role", "baseprice"
        };

        public static PlayerRosterImportBatch ImportCsv(string csv, string sourceName,
            string sourceUrl, string season)
        {
            var batch = new PlayerRosterImportBatch
            {
                sourceName = sourceName == null ? string.Empty : sourceName.Trim(),
                sourceUrl = sourceUrl == null ? string.Empty : sourceUrl.Trim(),
                season = season == null ? string.Empty : season.Trim()
            };

            if (string.IsNullOrWhiteSpace(csv))
            {
                batch.errors.Add("CSV content is empty.");
                return batch;
            }
            if (string.IsNullOrWhiteSpace(batch.sourceName) || string.IsNullOrWhiteSpace(batch.season))
            {
                batch.errors.Add("Source name and season are required for roster provenance.");
                return batch;
            }
            if (!string.IsNullOrWhiteSpace(batch.sourceUrl))
            {
                Uri parsed;
                if (!Uri.TryCreate(batch.sourceUrl, UriKind.Absolute, out parsed) ||
                    (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                {
                    batch.errors.Add("Source URL must be a valid HTTP or HTTPS URL.");
                    return batch;
                }
            }

            List<List<string>> rows;
            try { rows = ParseCsv(csv); }
            catch (FormatException ex)
            {
                batch.errors.Add(ex.Message);
                return batch;
            }
            if (rows.Count < 2)
            {
                batch.errors.Add("CSV must contain a header and at least one player row.");
                return batch;
            }

            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < rows[0].Count; i++)
            {
                string header = rows[0][i].Trim().ToLowerInvariant();
                if (headers.ContainsKey(header))
                    batch.errors.Add("Duplicate CSV header: " + header);
                else
                    headers.Add(header, i);
            }
            foreach (string required in RequiredHeaders)
                if (!headers.ContainsKey(required))
                    batch.errors.Add("Missing required CSV column: " + required);
            if (batch.errors.Count > 0) return batch;

            var seenPlayers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int rowIndex = 1; rowIndex < rows.Count; rowIndex++)
            {
                List<string> row = rows[rowIndex];
                if (IsBlankRow(row)) continue;
                int sourceRow = rowIndex + 1;
                try
                {
                    string name = Cell(row, headers["displayname"]);
                    string countryCode = Cell(row, headers["countrycode"]).ToUpperInvariant();
                    string countryName = Cell(row, headers["countryname"]);
                    int age;
                    long basePrice;
                    PlayerRole role;

                    if (string.IsNullOrWhiteSpace(name)) throw new FormatException("Player name is required.");
                    if (countryCode.Length != 3) throw new FormatException("Country code must contain exactly three letters.");
                    for (int i = 0; i < countryCode.Length; i++)
                        if (!char.IsLetter(countryCode[i])) throw new FormatException("Country code must contain exactly three letters.");
                    if (string.IsNullOrWhiteSpace(countryName)) throw new FormatException("Country name is required.");
                    if (!int.TryParse(Cell(row, headers["age"]), NumberStyles.None, CultureInfo.InvariantCulture, out age) ||
                        age < 16 || age > 50) throw new FormatException("Age must be a whole number between 16 and 50.");
                    if (!Enum.TryParse(Cell(row, headers["role"]), true, out role) ||
                        !Enum.IsDefined(typeof(PlayerRole), role)) throw new FormatException("Role must be Batter, WicketKeeperBatter, AllRounder, BowlingAllRounder or Bowler.");
                    if (!long.TryParse(Cell(row, headers["baseprice"]), NumberStyles.None, CultureInfo.InvariantCulture, out basePrice) ||
                        basePrice <= 0) throw new FormatException("Base price must be a positive whole-number amount.");
                    if (!PlayerEligibilityPolicy.IsEligible(countryCode))
                        throw new FormatException("This nationality is not eligible under the game's current eligibility policy.");

                    string duplicateKey = countryCode + "|" + name.Trim();
                    if (!seenPlayers.Add(duplicateKey))
                        throw new FormatException("Duplicate player name and country in this CSV.");

                    PlayerRecord player = PlayerRecord.Create(name, countryCode, countryName, age, role);
                    player.rosterProvenance = new PlayerRosterProvenance
                    {
                        sourceName = batch.sourceName,
                        sourceUrl = batch.sourceUrl,
                        season = batch.season,
                        importedUtcTicks = DateTime.UtcNow.Ticks,
                        verificationStatus = string.IsNullOrWhiteSpace(batch.sourceUrl)
                            ? PlayerRosterVerificationStatus.UserProvided
                            : PlayerRosterVerificationStatus.SourceCited
                    };
                    batch.entries.Add(new PlayerRosterImportEntry
                    {
                        player = player,
                        basePrice = basePrice,
                        sourceRow = sourceRow
                    });
                }
                catch (FormatException ex)
                {
                    batch.errors.Add("Row " + sourceRow + ": " + ex.Message);
                }
            }

            if (batch.entries.Count == 0 && batch.errors.Count == 0)
                batch.errors.Add("No player rows were found in the CSV.");
            return batch;
        }

        private static string Cell(List<string> row, int index)
        {
            return index < row.Count && row[index] != null ? row[index].Trim() : string.Empty;
        }

        private static bool IsBlankRow(List<string> row)
        {
            for (int i = 0; i < row.Count; i++)
                if (!string.IsNullOrWhiteSpace(row[i])) return false;
            return true;
        }

        private static List<List<string>> ParseCsv(string csv)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            bool closedQuote = false;
            string input = csv.TrimStart('\uFEFF');

            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (quoted)
                {
                    if (c == '"')
                    {
                        if (i + 1 < input.Length && input[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            quoted = false;
                            closedQuote = true;
                        }
                    }
                    else cell.Append(c);
                    continue;
                }

                if (closedQuote && c != ',' && c != '\r' && c != '\n' && !char.IsWhiteSpace(c))
                    throw new FormatException("CSV contains characters after a closing quote.");
                if (c == '"' && cell.Length == 0 && !closedQuote)
                {
                    quoted = true;
                    continue;
                }
                if (c == ',')
                {
                    row.Add(cell.ToString());
                    cell.Length = 0;
                    closedQuote = false;
                }
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < input.Length && input[i + 1] == '\n') i++;
                    row.Add(cell.ToString());
                    rows.Add(row);
                    row = new List<string>();
                    cell.Length = 0;
                    closedQuote = false;
                }
                else
                {
                    if (closedQuote && char.IsWhiteSpace(c)) continue;
                    cell.Append(c);
                }
            }

            if (quoted) throw new FormatException("CSV contains an unterminated quoted field.");
            if (cell.Length > 0 || row.Count > 0 || closedQuote)
            {
                row.Add(cell.ToString());
                rows.Add(row);
            }
            return rows;
        }
    }
}