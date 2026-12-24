using System.Net.Http.Json;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Xml.Linq;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
if (args is ["test", ..])
{
    await Tests.Run();
    return;
}
if (args is not ["repos" or "calendar" or "achievements", _, ..] || args.Length > 3)
    throw new ArgumentException("Usage: repos|calendar|achievements OUTPUT [FIXTURES] or test");

using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
{
    BaseAddress = new Uri("https://api.github.com/"), Timeout = TimeSpan.FromSeconds(35)
};
client.DefaultRequestHeaders.UserAgent.ParseAdd("danielim4-profile/1");
if (args.Length == 2 && args[0] != "achievements")
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
        Environment.GetEnvironmentVariable("GITHUB_TOKEN") ?? throw new InvalidOperationException("Missing GITHUB_TOKEN"));
else if (args.Length == 3)
    Console.WriteLine("Offline input: " + args[2]);

async Task<JsonElement> Load(string key, string path, string? query = null) =>
    args.Length == 3 ? JsonSerializer.Deserialize<JsonElement>(await File.ReadAllTextAsync(Path.Combine(args[2], key + ".json")))
                     : await Api.Read(client, path, query);

void Save(string name, string svg)
{
    var root = XDocument.Parse(svg).Root!;
    if (root.Name != XName.Get("svg", "http://www.w3.org/2000/svg")) throw new InvalidDataException();
    Directory.CreateDirectory(args[1]);
    var file = Path.Combine(args[1], name + ".svg");
    File.WriteAllText(file + ".tmp", svg);
    File.Move(file + ".tmp", file, true);
    Console.WriteLine($"Validated {file}");
}

if (args[0] == "achievements")
{
    var html = args.Length == 3 ? await File.ReadAllTextAsync(Path.Combine(args[2], "profile.html"))
        : await Api.Fetch(client, "https://github.com/danielim4", null, 1000, content => content.ReadAsStringAsync());
    Save("achievements", Achievements.Render(html));
}
else if (args[0] == "repos")
{
    var user = await Load("user", "users/danielim4");
    int followers = user.GetProperty("followers").GetInt32();
    int following = user.GetProperty("following").GetInt32();
    int count = 0, stars = 0;
    var bytes = new Dictionary<string,long>();
    for (int page = 1; ; page++)
    {
        var repos = await Load(page.ToString(), $"users/danielim4/repos?type=owner&per_page=100&page={page}");
        foreach (var repo in repos.EnumerateArray())
        {
            if (repo.GetProperty("fork").GetBoolean() || repo.GetProperty("private").GetBoolean()) continue;
            count++;
            stars += repo.GetProperty("stargazers_count").GetInt32();
            var name = repo.GetProperty("name").GetString()!;
            if (name == "danielim4") continue;
            var languages = await Load(name, $"repos/danielim4/{Uri.EscapeDataString(name)}/languages");
            foreach (var lang in languages.EnumerateObject())
                bytes[lang.Name] = bytes.GetValueOrDefault(lang.Name) + lang.Value.GetInt64();
        }
        if (repos.GetArrayLength() < 100) break;
    }
    Save("repos-mobile", Cards.Repos(count, stars, followers, following, bytes, true));
    Save("repos", Cards.Repos(count, stars, followers, following, bytes));
}
else
{
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var query = $$"""
        query { user(login:"danielim4") {
          contributionsCollection(from:"{{today.AddDays(-364):yyyy-MM-dd}}T00:00:00Z",to:"{{today:yyyy-MM-dd}}T23:59:59Z") {
            contributionCalendar { weeks { contributionDays { date contributionCount } } }
          }
        } }
        """;
    var json = await Load("calendar", "graphql", query);
    var days = Api.Calendar(json);
    if (args.Length == 2 && days[^1].Date != today) throw new InvalidDataException("Stale calendar");
    Save("activity-mobile", Cards.Activity(days, true));
    Save("activity", Cards.Activity(days));
    Save("snake", Snake.Render(days, false));
    Save("snake-dark", Snake.Render(days, true));
}

record Day(DateOnly Date, int Count);

static class Api
{
    public static Day[] Calendar(JsonElement json)
    {
        if (json.TryGetProperty("errors", out _)) throw new InvalidDataException("GraphQL reported errors");
        var weeks = json.GetProperty("data").GetProperty("user").GetProperty("contributionsCollection")
            .GetProperty("contributionCalendar").GetProperty("weeks");
        var days = weeks.EnumerateArray().SelectMany(w => w.GetProperty("contributionDays").EnumerateArray())
            .Select(d => new Day(d.GetProperty("date").Deserialize<DateOnly>(), d.GetProperty("contributionCount").GetInt32()))
            .OrderBy(d => d.Date).ToArray();
        if (days.Length != 365 || days.Where((d,i) => d.Count < 0 || d.Date != days[0].Date.AddDays(i)).Any())
            throw new InvalidDataException("Incomplete calendar");
        return days;
    }

    public static Task<JsonElement> Read(HttpClient http, string path, string? query = null, int delayMs = 1000) =>
        Fetch(http, path, query, delayMs, content => content.ReadFromJsonAsync<JsonElement>());

    public static async Task<T> Fetch<T>(HttpClient http, string path, string? query, int delayMs, Func<HttpContent,Task<T>> parse)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                using var response = query == null ? await http.GetAsync(path)
                    : await http.PostAsJsonAsync(path, new { query });
                var status = (int)response.StatusCode;
                if (status is 403 or 429 || (!response.IsSuccessStatusCode && response.Headers.RetryAfter != null))
                    throw new InvalidOperationException($"Access or rate limit ({status}). Retry later. {response.Headers.RetryAfter}");
                if (status >= 400 && status < 500 && status != 408)
                    throw new InvalidOperationException($"GitHub returned {status} on {path}");
                response.EnsureSuccessStatusCode();
                return await parse(response.Content);
            }
            catch (Exception e) when (attempt < 3 && e is HttpRequestException or TaskCanceledException or JsonException)
            {
                Console.Error.WriteLine($"{path}: {e.GetType().Name}, retry {attempt}/2");
                await Task.Delay(attempt * delayMs);
            }
        }
    }
}
