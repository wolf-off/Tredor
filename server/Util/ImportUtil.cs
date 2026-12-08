using System.Text.RegularExpressions;

namespace SubjectApi.Util;

public static class ImportUtil
{
    // Splits a full name into normalized tokens so that "Иванов Иван" and "Иван Иванов" match.
    public static string[] NameTokens(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Array.Empty<string>();
        }

        return name.ToLowerInvariant()
            .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim(',', '.', ';', ':', '(', ')', '"'))
            .Where(t => t.Length > 0)
            .ToArray();
    }

    // Matches when every token of the query is present in the candidate name (order-insensitive subset).
    public static bool NameMatches(IReadOnlyCollection<string> queryTokens, IReadOnlyCollection<string> nameTokens)
    {
        return queryTokens.Count > 0
            && queryTokens.Count <= nameTokens.Count
            && queryTokens.All(nameTokens.Contains);
    }

    public static List<string[]> ParseRows(string text)
    {
        var rows = new List<string[]>();
        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            rows.Add(line.Split('\t').Select(x => x.Trim()).ToArray());
        }

        return rows;
    }

    // Classifies each column as "email", "full_name", or "other" based on the values.
    public static string[] ClassifyColumns(List<string[]> rows)
    {
        var colCount = rows.Max(r => r.Length);
        var result = new string[colCount];

        for (var c = 0; c < colCount; c++)
        {
            var values = rows.Select(r => c < r.Length ? r[c] : string.Empty)
                .Where(v => v.Length > 0)
                .ToList();

            if (values.Count == 0)
            {
                result[c] = "other";
            }
            else if (values.All(IsEmail))
            {
                result[c] = "email";
            }
            else if (values.All(IsFullName))
            {
                result[c] = "full_name";
            }
            else
            {
                result[c] = "other";
            }
        }

        return result;
    }

    public static bool IsEmail(string v) =>
        Regex.IsMatch(v, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    public static bool IsFullName(string v)
    {
        var words = v.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length >= 2 && words.All(w => w.Length > 0 && char.IsUpper(w[0]));
    }
}
