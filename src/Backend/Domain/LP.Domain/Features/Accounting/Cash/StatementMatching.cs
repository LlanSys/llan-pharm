namespace LP.Domain.Features.Accounting.Cash;

/// <summary>
/// Suggests which ledger line a statement line belongs to. The amounts are always equal. A shared reference (a cheque, transfer
/// or M-Pesa number) is trusted over a long gap; without one, a pair is suggested only when neither side has another candidate.
/// A person accepts every suggestion.
/// </summary>
public static class StatementMatching
{
    private const int MinReferenceLength = 4;
    private const int MinNumberLength = 6;

    public static IReadOnlyList<MatchSuggestion> Suggest(IReadOnlyList<MatchCandidate> statement, IReadOnlyList<MatchCandidate> ledger)
    {
        ArgumentNullException.ThrowIfNull(statement);
        ArgumentNullException.ThrowIfNull(ledger);
        var byAmount = ledger.ToLookup(line => line.Amount);
        var references = ledger.Concat(statement).DistinctBy(line => line.Id).ToDictionary(line => line.Id, line => References(line.Text));
        var used = new HashSet<Guid>();
        var suggestions = new List<MatchSuggestion>();
        var remaining = new List<MatchCandidate>();

        foreach (var line in statement)
        {
            var match = byAmount[line.Amount]
                .Where(item => !used.Contains(item.Id) && Near(line, item, 10, 190) && references[item.Id].Overlaps(references[line.Id]))
                .OrderBy(item => Math.Abs(line.Date.DayNumber - item.Date.DayNumber)).ThenBy(item => item.Date).FirstOrDefault();

            if (match is null)
            {
                remaining.Add(line);
                continue;
            }

            used.Add(match.Id);
            suggestions.Add(new MatchSuggestion(line.Id, match.Id, true));
        }

        var open = remaining.ToLookup(line => line.Amount);

        foreach (var line in remaining)
        {
            var candidates = byAmount[line.Amount].Where(item => !used.Contains(item.Id) && Near(line, item, 3, 10)).Take(2).ToArray();

            if (candidates.Length == 1 && open[line.Amount].Count(other => Near(other, candidates[0], 3, 10)) == 1)
            {
                suggestions.Add(new MatchSuggestion(line.Id, candidates[0].Id, false));
            }
        }

        return suggestions;
    }

    private static bool Near(MatchCandidate statement, MatchCandidate ledger, int daysBefore, int daysAfter)
    {
        var gap = statement.Date.DayNumber - ledger.Date.DayNumber;
        return gap >= -daysBefore && (gap <= daysAfter || statement.IsBroughtForward);
    }

    /// <summary>
    /// Words with a digit that are long enough to identify something, such as a cheque, transfer or M-Pesa number. Short numbers
    /// and dates are left out because they repeat.
    /// </summary>
    private static HashSet<string> References(string text)
    {
        return text.Split([' ', ',', ';', ':', '(', ')', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => word.Trim('.', '-', '/', '#'))
            .Where(IsReference)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsReference(string word)
    {
        if (!word.Any(char.IsAsciiDigit))
        {
            return false;
        }

        if (word.Any(char.IsAsciiLetter))
        {
            return word.Length >= MinReferenceLength;
        }

        return word.Length >= MinNumberLength && word.All(char.IsAsciiDigit);
    }
}
