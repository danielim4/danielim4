using System.Net;
using System.Text.Json;
using System.Xml.Linq;

static class Tests
{
    class Stub(params int[] statuses) : HttpMessageHandler
    {
        public int Calls;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var status = statuses[Calls++];
            return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent("{}") });
        }
    }

    static void Check(bool condition)
    {
        if (!condition) throw new Exception("Test failed");
    }

    public static async Task Run()
    {
        Console.WriteLine("Synthetic fixtures only");
        foreach (int[] codes in new int[][] { [503, 502, 200], [500, 500, 500], [429], [403], [404] })
        {
            var stub = new Stub(codes);
            using var http = new HttpClient(stub);
            bool ok = false;
            try
            {
                await Api.Read(http, "https://example.invalid/", delayMs: 0);
                ok = true;
            }
            catch (Exception e) when (e is InvalidOperationException or HttpRequestException) { }
            Check(ok == (codes[^1] == 200) && stub.Calls == codes.Length);
        }
        foreach (var invalid in new[] { """{"errors":[{}]}""", """{"data":{"user":{"contributionsCollection":{"contributionCalendar":{"weeks":[]}}}}}""" })
        {
            try { Api.Calendar(JsonSerializer.Deserialize<JsonElement>(invalid)); throw new Exception("Invalid input accepted"); }
            catch (InvalidDataException) { }
        }
        var days = Enumerable.Range(0,365).Select(i => new Day(new DateOnly(2024,1,1).AddDays(i), 0)).ToArray();
        Check(Cards.Streak(days) == (0,0));
        XDocument.Parse(Cards.Activity(days));
        XDocument.Parse(Snake.Render(days, false));
        days[1] = days[1] with { Count = 2 };
        days[2] = days[2] with { Count = 1 };
        days[^1] = days[^1] with { Count = 3 };
        Check(Cards.Streak(days) == (1,2));
        days[^1] = days[^1] with { Count = 0 };
        days[^2] = days[^2] with { Count = 1 };
        Check(Cards.Streak(days) == (1,2));
        XDocument.Parse(Cards.Activity(days, true));
        XDocument.Parse(Snake.Render(days, true));
        Check(Cards.Repos(0,0,0,0,new()).Contains("No language data"));
        XDocument.Parse(Cards.Repos(1,0,1,2,new() { ["A&B"] = 5, ["<Lang>"] = 8 }));
        const string start = "<span class='vcard-username'>danielim4</span>";
        const string end = "js-pinned-items-reorder-container";
        const string badge = """<img data-hovercard-type="achievement" data-hovercard-url="/users/danielim4/achievements/test/detail" alt="Achievement: Test &amp; check">""";
        Check(!Achievements.Render(start + end).Contains("★"));
        var rendered = Achievements.Render(start + badge + badge + end);
        Check(rendered.Count(c => c == '★') == 1 && rendered.Contains("Test &amp; check"));
        XDocument.Parse(rendered);
        foreach (var html in new[] { "<html>Error</html>", start + "tab=achievements" + end })
        {
            try { Achievements.Render(html); throw new Exception("Unrecognized profile accepted"); }
            catch (InvalidDataException) { }
        }
        Console.WriteLine("All tests passed");
    }
}
