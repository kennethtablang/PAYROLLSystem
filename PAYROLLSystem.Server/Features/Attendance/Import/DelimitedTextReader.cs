using System.Text;

namespace PAYROLLSystem.Server.Features.Attendance.Import;

/// <summary>
/// A small RFC 4180 reader. Biometric exports are usually comma or tab separated and
/// often quote fields containing the delimiter, so quoting has to be handled properly
/// rather than by splitting on the separator.
/// </summary>
public static class DelimitedTextReader
{
    /// <summary>Delimiters tried when the caller does not specify one, most likely first.</summary>
    private static readonly char[] Candidates = [',', '\t', ';', '|'];

    public static List<string[]> Read(string content, char? delimiter = null)
    {
        var separator = delimiter ?? Sniff(content);
        var rows = new List<string[]>();
        var field = new StringBuilder();
        var row = new List<string>();

        var inQuotes = false;
        var index = 0;

        while (index < content.Length)
        {
            var character = content[index];

            if (inQuotes)
            {
                if (character == '"')
                {
                    // A doubled quote inside a quoted field is a literal quote.
                    if (index + 1 < content.Length && content[index + 1] == '"')
                    {
                        field.Append('"');
                        index += 2;
                        continue;
                    }

                    inQuotes = false;
                    index++;
                    continue;
                }

                field.Append(character);
                index++;
                continue;
            }

            switch (character)
            {
                case '"':
                    inQuotes = true;
                    index++;
                    continue;

                case '\r':
                    index++;
                    continue;

                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add([.. row]);
                    row.Clear();
                    index++;
                    continue;
            }

            if (character == separator)
            {
                row.Add(field.ToString());
                field.Clear();
                index++;
                continue;
            }

            field.Append(character);
            index++;
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add([.. row]);
        }

        // Drop trailing blank lines, which most exports end with.
        while (rows.Count > 0 && rows[^1].All(string.IsNullOrWhiteSpace))
        {
            rows.RemoveAt(rows.Count - 1);
        }

        return rows;
    }

    /// <summary>
    /// Picks the delimiter that yields the most consistent column count across the
    /// first few lines — more reliable than counting occurrences, because names and
    /// remarks fields often contain stray commas.
    /// </summary>
    private static char Sniff(string content)
    {
        var sample = content
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Take(10)
            .Select(line => line.TrimEnd('\r'))
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        if (sample.Count == 0)
        {
            return ',';
        }

        var best = ',';
        var bestScore = -1;

        foreach (var candidate in Candidates)
        {
            var counts = sample.Select(line => line.Count(c => c == candidate)).ToList();

            if (counts[0] == 0)
            {
                continue;
            }

            var consistent = counts.Count(count => count == counts[0]);
            var score = (consistent * 100) + counts[0];

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }
}
