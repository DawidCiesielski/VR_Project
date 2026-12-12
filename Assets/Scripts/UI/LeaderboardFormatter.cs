using System.Collections.Generic;
using System.Text;
using EndlessRunner.Core;

namespace EndlessRunner.UI
{
    /// <summary>Renders the leaderboard as a column-aligned TextMeshPro rich-text table.</summary>
    public static class LeaderboardFormatter
    {
        private const string HighlightColor = "#FFD54A";
        private const string Header = "<b><pos=0%>#<pos=10%>Wynik<pos=34%>Monety<pos=52%>Dystans<pos=72%>Czas<pos=86%>Data</b>";

        public static string Format(IReadOnlyList<LeaderboardEntry> entries, int highlightIndex = -1)
        {
            if (entries.Count == 0)
                return "Brak wyników – zagraj pierwszą rundę!";

            var builder = new StringBuilder(Header);
            for (int i = 0; i < entries.Count; i++)
            {
                LeaderboardEntry entry = entries[i];
                builder.Append('\n');
                if (i == highlightIndex)
                    builder.Append("<color=").Append(HighlightColor).Append('>');

                builder.Append("<pos=0%>").Append(i + 1)
                    .Append("<pos=10%>").Append(entry.score.ToString("N0"))
                    .Append("<pos=34%>").Append(entry.coins)
                    .Append("<pos=52%>").Append(entry.distance.ToString("0")).Append(" m")
                    .Append("<pos=72%>").Append(FormatTime(entry.duration))
                    .Append("<pos=86%>").Append(ShortDate(entry.date));

                if (i == highlightIndex)
                    builder.Append("</color>");
            }
            return builder.ToString();
        }

        public static string FormatTime(float seconds)
        {
            int total = (int)seconds;
            return $"{total / 60}:{total % 60:00}";
        }

        private static string ShortDate(string date) =>
            !string.IsNullOrEmpty(date) && date.Length >= 10 ? date.Substring(5, 5) : date;
    }
}
