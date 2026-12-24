using System.Security;

static class Cards
{
    const string Gold = "#FFD700", Light = "#eee", Muted = "#c5c5c5";

    static string Text(int x, int y, string text, int size = 16, string color = Light,
        string anchor = "start", int weight = 500) =>
        $"<text x='{x}' y='{y}' font-size='{size}' font-weight='{weight}' fill='{color}' text-anchor='{anchor}'>{SecurityElement.Escape(text)}</text>";

    static string Svg(int w, int h, string title, string content) =>
        $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {w} {h}' font-family='Arial,sans-serif'><title>{title}</title>{content}</svg>\n";

    static string Panel(int x, int y, int width, int height, string title, string content) =>
        $"<g transform='translate({x} {y})'><rect x='1' y='1' width='{width-2}' height='{height-2}' rx='15' fill='#101010' stroke='#806000'/>"
        + Text(23,34,title,20,Gold,"start",700) + content + "</g>";

    public static string Repos(int count, int stars, int followers, int following, Dictionary<string,long> bytes, bool compact = false)
    {
        const int width = 404, height = 188, gap = 12;
        var metrics = new[] { ("Public repos",count), ("Stars",stars), ("Followers",followers), ("Following",following) };
        var stats = "<path d='M202 55V166M23 110H381' stroke='#32302b'/>";
        for (int i=0; i<metrics.Length; i++)
        {
            var (label,value) = metrics[i];
            int x = 101 + 202*(i%2), y = 77 + 64*(i/2);
            stats += Text(x,y,value.ToString("N0"),26,Light,"middle",700)
                + Text(x,y+20,label,15,Muted,"middle");
        }

        var languages = "";
        var total = bytes.Values.Sum();
        if (total == 0) languages = Text(202,110,"No language data",16,Muted,"middle");
        else
        {
            string[] palette = [Gold, "#ff9f43", "#d0ad64", "#a3a3a3"];
            var entries = bytes.OrderByDescending(k => k.Value).ThenBy(k => k.Key).Take(4).ToArray();
            var offset = 0.0;
            languages = "<circle cx='84' cy='111' r='45' stroke='#333' stroke-width='12' fill='none'/>";
            for (int i=0; i<entries.Length; i++)
            {
                var (name,value) = entries[i];
                double percent = 100.0 * value / total;
                int y = 116 - (entries.Length-1)*14 + i*28;
                languages += $"<circle cx='84' cy='111' r='45' pathLength='100' transform='rotate(-90 84 111)' stroke='{palette[i]}' stroke-width='12' fill='none' stroke-dasharray='{percent:F5} 100' stroke-dashoffset='{-offset:F5}'/>"
                    + $"<circle cx='172' cy='{y-5}' r='5' fill='{palette[i]}'/>"
                    + Text(186,y,name.Length > 16 ? name[..15]+"…" : name,15)
                    + Text(381,y,$"{percent:0.#}%",15,Muted,"end");
                offset += percent;
            }
            languages += Text(84,119,"</>",22,Gold,"middle",700);
        }
        return Svg(compact ? width : width*2+gap, compact ? height*2+gap : height, "GitHub Stats · Most Used Languages",
            Panel(0,0,width,height,"GitHub Stats",stats) +
            Panel(compact ? 0 : width+gap,compact ? height+gap : 0,width,height,"Most Used Languages",languages));
    }

    public static (int Current, int Best) Streak(Day[] days)
    {
        int best = 0, current = 0;
        for (int i=0; i<days.Length; i++)
        {
            if (i == days.Length-1 && days[i].Count == 0) break; // Today is still open.
            current = days[i].Count > 0 ? current+1 : 0;
            best = Math.Max(best,current);
        }
        return (current,best);
    }

    public static string Activity(Day[] days, bool compact = false)
    {
        int w = compact ? 404 : 820;
        var (current,best) = Streak(days);
        var metrics = new[] { ("Contributions",days.Sum(d => d.Count)), ("Current streak",current), ("Longest streak",best) };
        var streak = Text(w-22,33,"Last 365 days",14,Muted,"end");
        for (int i=0; i<3; i++)
        {
            int x = (2*i+1)*w/6;
            if (i>0) streak += $"<path d='M{i*w/3} 54v48' stroke='#413b2a'/>";
            var (label,value) = metrics[i];
            streak += Text(x,79,$"{value:N0}"+(i==0 ? "" : "d"),27,i==1 ? Gold : Light,"middle",700)
                + Text(x,103,label,compact ? 14 : 16,Muted,"middle");
        }

        var recent = days[^31..];
        int peak = Math.Max(1,recent.Max(d => d.Count));
        var graph = Text(w-22,33,"Last 31 days",14,Muted,"end")
            + "<defs><linearGradient id='fade' x2='0' y2='1'><stop stop-color='#ffd700' stop-opacity='.45'/><stop offset='1' stop-color='#ffd700' stop-opacity='.03'/></linearGradient></defs>";
        int left = 42, right = w-32;
        for (int j=0; j<=Math.Min(peak,3); j++)
        {
            int tick = (int)Math.Round(j*peak/(double)Math.Min(peak,3));
            double y = 141 - 84.0*tick/peak;
            graph += $"<path d='M{left} {y:F2}H{right}' stroke='#4a4434' stroke-dasharray='3 5'/>"
                + Text(30,(int)y+5,tick.ToString(),13,Muted,"end");
        }
        var points = "";
        var dots = "";
        for (int i=0; i<recent.Length; i++)
        {
            var day = recent[i];
            double x = left + (right-left)*i/30.0, y = 141 - 84.0*day.Count/peak;
            points += $"{x:F2},{y:F2} ";
            dots += $"<circle cx='{x:F2}' cy='{y:F2}' r='{(day.Count>0 ? 4 : 2)}' fill='{Gold}'><title>{day.Date:yyyy-MM-dd} · {day.Count}</title></circle>";
            if (i% (compact ? 10 : 5) == 0)
                graph += Text((int)x,168,$"{day.Date:MMM dd}",13,Muted,"middle");
        }
        graph += $"<polygon points='{left},141 {points}{right},141' fill='url(#fade)'/><polyline points='{points}' fill='none' stroke='{Gold}' stroke-width='2.3' stroke-linejoin='round'/>" + dots;
        return Svg(w,322,"Contribution Streak · Daily Activity",
            Panel(0,0,w,126,"Contribution Streak",streak) + Panel(0,138,w,184,"Contribution Activity",graph));
    }
}
