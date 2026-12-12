using Domain.Quran;
using Domain.Revision;

namespace Application.Revision;

/// <summary>
/// Sample revision history for demo accounts (Juz 29–30, 10 minutes a day, a few days of past revisions),
/// so someone trying the app sees a real queue and strength map straight away.
/// </summary>
public static class SampleHifz
{
    public const int DailyMinutes = 10;
    public static readonly IReadOnlyList<int> Juz = [29, 30];

    // A mix of past ratings; the last few pages are left as not yet revised.
    private static readonly RevisionRating[] Pattern =
        [RevisionRating.Strong, RevisionRating.Strong, RevisionRating.Okay, RevisionRating.Weak, RevisionRating.Strong, RevisionRating.Okay];

    public static (HifzProfile Profile, IReadOnlyList<RevisionPage> Pages) Build(Guid userId, DateOnly today, DateTimeOffset now)
    {
        var profile = HifzProfile.Create(userId, DailyMinutes, now);
        var pageNumbers = Juz.SelectMany(MushafPages.PagesInJuz).Order().ToList();
        var pages = new List<RevisionPage>();

        for (var i = 0; i < pageNumbers.Count; i++)
        {
            var notYetRevised = i >= pageNumbers.Count - 6;
            var page = RevisionPage.Create(userId, pageNumbers[i], notYetRevised ? today.AddDays(i % 3) : today);
            if (!notYetRevised) page.Rate(Pattern[i % Pattern.Length], today.AddDays(-(i % 3) - 1));
            pages.Add(page);
        }

        return (profile, pages);
    }
}
