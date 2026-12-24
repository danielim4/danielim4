using System.Security;
using System.Text;

static class Cards
{
    const string Gold = "#FFD700";
    static string Text(int x, int y, string text, int size = 20, string color = "#eee", string anchor = "start") =>
        $"<text x='{x}' y='{y}' font-size='{size}' fill='{color}' text-anchor='{anchor}'>{SecurityElement.Escape(text)}</text>";

    static string Panel(int height, string title, string body, int width = 900) =>
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {width} {height}' font-family='Arial,sans-serif' font-weight='600'>" +
        $"<title>{title}</title><rect width='{width}' height='{height}' rx='10' fill='#101010'/>{body}</svg>\n";

    public static string Repos(int count, int stars, Dictionary<string,long> bytes, bool compact = false)
    {
        int w = compact ? 360 : 690;
        var body = "<g fill='none' stroke='#ffd700' stroke-width='1.6' stroke-linejoin='round'>" +
            "<path d='M21 19h13v17H21a2 2 0 0 1-2-2V21q0-2 2-2M19 33h15M23 22v7'/>" +
            "<path transform='translate(166 27)' d='M0-9 3-3 10-2 5 3 6 10 0 6-6 10-5 3-10-2-3-3Z'/></g>" +
            Text(44,33,$"{count:N0} repos",16) + Text(185,33,$"{stars:N0} stars",16);
        int x = compact ? 20 : 324;
        int y = compact ? 74 : 33;
        body += compact ? "<path d='M20 51H340' stroke='#343434'/>" : "<path d='M291 14V40' stroke='#404040'/>";
        long total = bytes.Values.Sum();
        if (total == 0) body += Text(x,y,"No language data",15);
        string[] palette = [Gold,"#dfa340","#e0d4a2"];
        int index = 0;
        foreach (var (lang,value) in bytes.OrderByDescending(p=>p.Value).ThenBy(p=>p.Key).Take(3))
        {
            var share = (double)value / total;
            int end = w-22;
            body += $"<circle cx='{x+4}' cy='{y-5}' r='4' fill='{palette[index++]}'/>"
                + Text(x+17,y,lang.Length > 16 ? lang[..15]+"…" : lang,15)
                + $"<rect x='{end-144}' y='{y-8}' width='78' height='5' rx='2' fill='#333'/>"
                + $"<rect x='{end-144}' y='{y-8}' width='{78*share:F2}' height='5' rx='2' fill='{Gold}'/>"
                + Text(end,y,$"{100*share:0.#}%",14,"#ddd","end");
            y += 23;
        }
        return Panel(y-2, "GitHub Stats · Most Used Languages", body, w);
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
        int w = compact ? 360 : 690;
        var (current, best) = Streak(days);
        var body = Text(20,29,$"{days.Sum(d => d.Count):N0} contributions",16,Gold)
            + Text(w-20,29,$"{days[0].Date:MMM yyyy} – {days[^1].Date:MMM yyyy}",13,"#ccc","end");
        var weeks = days.Chunk(7).Select(week => week.Sum(d => d.Count)).ToArray();
        int peak = Math.Max(1,weeks.Max());
        double step = (w-40.0)/weeks.Length;
        for (int i=0; i<weeks.Length; i++)
        {
            var h = Math.Ceiling(weeks[i]*43.0/peak);
            body += $"<rect x='{20+i*step:F2}' y='{88-h}' width='{step*.65:F2}' height='{h+3}' rx='1.5' fill='{(h>0 ? Gold : "#554924")}'/>";
        }
        body += Text(20,119,$"Current streak   {current}d",14,"#ddd")
            + Text(w-20,119,$"Longest streak   {best}d",14,"#ddd","end");
        return Panel(135,"GitHub Streak · Weekly Activity Graph",body,w);
    }

    public static string Snake(Day[] days)
    {
        var cells = new StringBuilder();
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
        return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 61 900 125'><title>Contribution Snake</title>" +
            "<style>@media(prefers-color-scheme:light){rect[fill='#252525']{fill:#e1e4e8}}</style>" + cells + "</svg>\n";
    }
}
