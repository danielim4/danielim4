using System.Security;
using System.Text;

static class Cards
{
    const string Gold = "#FFD700";
    static string Text(int x, int y, string text, int size = 20, string color = "#eee", string anchor = "start") =>
        $"<text x='{x}' y='{y}' font-size='{size}' fill='{color}' text-anchor='{anchor}'>{SecurityElement.Escape(text)}</text>";

    static string Panel(int height, string title, string body, int width = 900) =>
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {width} {height}' font-family='Arial,sans-serif' font-weight='600'>" +
        $"<title>{title}</title><rect width='{width}' height='{height}' rx='18' fill='#101010'/>{body}</svg>\n";

    public static string Repos(int count, int stars, Dictionary<string,long> bytes, bool compact = false)
    {
        var stats = Text(32, 44, "GitHub Stats", 26, Gold)
            + Text(32, 100, "Public repos") + Text(340, 100, $"{count:N0}", 26, "#eee", "end")
            + Text(32, 153, "Stars earned") + Text(340, 153, $"{stars:N0}", 26, "#eee", "end");
        var body = Text(419, 44, "Most Used Languages", 26, Gold);
        var total = bytes.Values.Sum();
        if (total == 0) body += Text(419, 112, "No language data");
        else
        {
            int y = 87;
            foreach (var (name, value) in bytes.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(3))
            {
                var ratio = (double)value / total;
                body += Text(419, y, name.Length > 18 ? name[..17] + "…" : name, 18)
                    + $"<rect x='630' y='{y-12}' width='148' height='10' rx='5' fill='#333'/>"
                    + $"<rect x='630' y='{y-12}' width='{148*ratio:F2}' height='10' rx='5' fill='{Gold}'/>"
                    + Text(870, y, $"{100*ratio:F1}%", 18, "#eee", "end");
                y += 39;
            }
        }
        return compact
            ? Panel(398, "GitHub Stats · Most Used Languages", $"<g transform='scale(1.13)'>{stats}</g><g transform='translate(-387 198)'>{body}</g>", 520)
            : Panel(200, "GitHub Stats · Most Used Languages", stats + "<path d='M380 28V171' stroke='#554517'/>" + body);
    }

    public static (int Current, int Best) Streak(Day[] days)
    {
        int best = 0, current = 0;
        foreach (var day in days)
        {
            current = day.Count > 0 ? current + 1 : 0;
            best = Math.Max(best, current);
        }
        return (current, best);
    }

    public static string Activity(Day[] days, bool compact = false)
    {
        var (current, best) = Streak(days);
        var streak = Text(32, 46, "GitHub Streak", 26, Gold)
            + Text(32, 98, $"Current   ·   {current}d", 23) + Text(32, 139, $"Longest   ·   {best}d", 23);
        var body = Text(419, 46, "GitHub Trophies", 26, Gold);
        var records = new[] { ("Total", days.Sum(d => d.Count)), ("Active days", days.Count(d => d.Count > 0)), ("Best day", days.Max(d => d.Count)) };
        int x = 475;
        foreach (var (label, number) in records)
        {
            body += $"<g transform='translate({x-38} 74)' fill='{(number > 0 ? Gold : "#888")}'>" +
                "<path d='M0 0H24Q24 17 14 19V24H21V27H3V24H10V19Q0 17 0 0'/><path d='M1 3H-5Q-5 14 6 14M23 3H29Q29 14 18 14' fill='none' stroke='inherit' stroke-width='2' style='stroke:currentColor' color='#D4A017'/></g>"
                + Text(x+4, 98, number.ToString(), 25) + Text(x, 139, label, 18, "#eee", "middle");
            x += 157;
        }
        var period = $"Weekly · {days[0].Date:dd MMM yyyy} – {days[^1].Date:dd MMM yyyy}";
        body = compact
            ? $"<g transform='scale(1.08)'>{streak}</g><g transform='translate(-387 165)'>{body}</g>"
                + Text(32, 370, "Activity Graph", 26, Gold) + Text(32, 405, period, 20)
                + "<g transform='translate(16 295) scale(.55)'>"
            : streak + "<path d='M380 28V154M32 176H868' stroke='#554517'/>" + body
                + Text(32, 220, "Activity Graph", 26, Gold) + Text(868, 219, period, 18, "#ddd", "end");
        var weeks = days.Chunk(7).Select(w => w.Sum(d => d.Count)).ToArray();
        int max = Math.Max(1, weeks.Max());
        for (int i = 0; i < weeks.Length; i++)
        {
            int h = (int)Math.Ceiling(91.0 * weeks[i] / max);
            body += $"<rect x='{32+16*i}' y='{352-h}' width='11' height='{h+3}' rx='2' fill='{(h>0 ? Gold : "#62562c")}'/>";
        }
        for (int i = 0; i < 52; i += compact ? 12 : 8)
            body += Text(32+i*16, 384, $"{days[7*i].Date:MMM}", compact ? 29 : 17, "#ccc");
        return compact ? Panel(536, "GitHub activity", body + "</g>", 520)
            : Panel(408, "GitHub Streak · GitHub Trophies · Activity Graph", body);
    }

    public static string Snake(Day[] days)
    {
        var cells = new StringBuilder(Text(32, 44, "Contribution Snake", 25, Gold));
        int start = (int)days[0].Date.DayOfWeek;
        int peak = Math.Max(1, days.Max(d => d.Count));
        string[] colors = ["#252525","#806000","#b58808","#e8b61a",Gold];
        for (int i = 0; i < days.Length; i++)
        {
            int level = (int)Math.Ceiling(days[i].Count * 4.0 / peak);
            // Match the time at which the head reaches this cell on the zigzag route.
            int row = (i + start) % 7, col = (i + start) / 7;
            double hit = (row * 848 + (row % 2 == 0 ? col : 52 - col) * 16) / 5920.0;
            cells.Append($"<rect x='{22+(i+start)/7*16}' y='{69+(i+start)%7*16}' width='13' height='13' rx='3' fill='{colors[level]}'>");
            if (level > 0 && hit > 0 && hit < .995)
                cells.Append($"<animate attributeName='fill' values='{colors[level]};#252525;{colors[level]}' keyTimes='0;{hit:F6};1' calcMode='discrete' begin='-2s' dur='32s' repeatCount='indefinite'/>");
            cells.Append("</rect>");
        }
        var route = "M28 75H860V91H28V107H860V123H28V139H860V155H28V171H860";
        for (int i = 7; i >= 0; i--)
            cells.Append($"<circle cx='0' cy='0' r='{8-i*.45}' fill='{(i==0 ? "#fffbe0" : Gold)}' opacity='{1-i*.075}'>" +
                $"<animateMotion path='{route}' dur='32s' begin='{-2 + i*.075:F3}s' repeatCount='indefinite'/></circle>");
        return Panel(202, "Contribution Snake", cells.ToString());
    }
}
