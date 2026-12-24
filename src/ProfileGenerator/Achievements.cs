using System.Net;
using System.Security;
using System.Text.RegularExpressions;

static class Achievements
{
    // GitHub exposes badges in the public profile sidebar. Never infer them from counts.
    public static string Render(string html)
    {
        var timeout = TimeSpan.FromSeconds(2);
        var profile = Regex.Match(html, @"vcard-username[^>]*>\s*danielim4\s*</span>(.*?)js-pinned-items-reorder-container",
            RegexOptions.Singleline, timeout);
        if (!profile.Success) throw new InvalidDataException("Public profile markup missing");
        var sidebar = profile.Groups[1].Value;
        var names = new List<string>();
        foreach (Match image in Regex.Matches(sidebar, """<img\b[^>]*data-hovercard-type="achievement"[^>]*>""", RegexOptions.None, timeout))
        {
            var label = Regex.Match(image.Value, "alt=\"Achievement: ([^\"]+)\"", RegexOptions.None, timeout);
            if (!label.Success || !image.Value.Contains("/users/danielim4/achievements/"))
                throw new InvalidDataException("Unrecognized achievement");
            var name = WebUtility.HtmlDecode(label.Groups[1].Value);
            if (!names.Contains(name)) names.Add(name);
        }
        if (names.Count == 0 && sidebar.Contains("tab=achievements"))
            throw new InvalidDataException("Achievements section could not be read");
        Console.WriteLine($"Public achievements: {names.Count}");
        var body = "<path stroke='#98741c' d='M90 20H242M378 20H530'/>" +
            "<text x='310' y='26' font-size='17' letter-spacing='3' fill='#af8717'>GITHUB</text>";
        for (int i=0; i<names.Count; i++)
        {
            int x = i%2 == 0 && i+1 == names.Count ? 310 : 155 + i%2*310;
            int y = 66 + i/2*42;
            body += $"<g transform='translate({x} {y})'><rect x='-145' y='-23' width='290' height='34' rx='17' fill='#171717'/>" +
                $"<text font-size='16' fill='#ffd700'>★  {SecurityElement.Escape(names[i])}</text></g>";
        }
        return $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 620 {40+42*((names.Count+1)/2)}' font-family='Arial,sans-serif' font-weight='600' text-anchor='middle'>{body}</svg>\n";
    }
}
