namespace Application.Study;

/// <summary>A suggested study topic with hand-picked, well-known verses.</summary>
public sealed record CuratedTopic(string Slug, string Title, string Description, IReadOnlyList<string> VerseKeys);

/// <summary>
/// Suggested topics for Topic Study / Khutbah Prep. Their verses are chosen by hand,
/// so the suggestions never depend on the AI picking references.
/// </summary>
public static class TopicCatalog
{
    public static readonly IReadOnlyList<CuratedTopic> All =
    [
        new("patience", "Patience (Sabr)", "Holding firm through hardship and trusting Allah's plan.",
            ["2:153", "2:155", "2:156", "2:157", "3:200", "39:10", "103:3"]),
        new("gratitude", "Gratitude (Shukr)", "Recognising Allah's blessings and thanking Him.",
            ["14:7", "2:152", "31:12", "16:18"]),
        new("parents", "Kindness to parents", "Honouring, serving and praying for one's parents.",
            ["17:23", "17:24", "31:14", "46:15"]),
        new("honesty-in-trade", "Honesty in trade", "Fair measure, fair dealing and avoiding cheating.",
            ["83:1", "83:2", "83:3", "17:35", "6:152", "55:9"]),
        new("mercy-and-forgiveness", "Allah's mercy and forgiveness", "Never despairing, and turning back to Allah.",
            ["39:53", "7:156", "3:133", "3:134"]),
        new("trust-in-allah", "Trust in Allah (Tawakkul)", "Doing one's part, then relying on Allah.",
            ["65:3", "3:159", "8:2"]),
        new("prayer", "The prayer (Salah)", "Prayer as remembrance, help and protection.",
            ["2:45", "29:45", "20:14"]),
        new("charity", "Charity and generosity", "Spending for Allah's sake and its reward.",
            ["2:261", "2:274", "64:16"]),
    ];

    public static CuratedTopic? Find(string topic)
    {
        var t = topic.Trim();
        return All.FirstOrDefault(c =>
            string.Equals(c.Slug, t, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(c.Title, t, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Four suggestions that change every week, so "this Friday" feels fresh.</summary>
    public static IReadOnlyList<CuratedTopic> ForWeek(DateOnly today, int count = 4)
    {
        var week = today.DayNumber / 7;
        return Enumerable.Range(0, Math.Min(count, All.Count))
            .Select(i => All[(week + i) % All.Count])
            .ToList();
    }
}
