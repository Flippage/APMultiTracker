using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace APMultiTracker;

/// <summary>Searches for games with box art: Steam for PC games, and the libretro thumbnails on GitHub for console games
/// (their names come with the app, see tools/build_art_index.py). Neither needs an account or a key.</summary>
public static class ArtSearch
{
    private static readonly HttpClient Http = CreateHttp();

    public static HttpClient CreateHttp(bool redirects = true)
    {
        var c = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = redirects, AutomaticDecompression = System.Net.DecompressionMethods.All })
            { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd($"APMultiTracker/{App.VersionTag.TrimStart('v')}");
        return c;
    }

    /// <summary>Best matches first. Steam failing is fine as long as something else was found.</summary>
    public static async Task<List<CategoryRef>> SearchAsync(string query, CancellationToken ct)
    {
        var consoles = Task.Run(() => Consoles(query), ct);
        var steam = SteamAsync(query, ct);
        var named = NamedAsync(query, ct);
        try { await Task.WhenAll(consoles, steam, named); }
        catch when (!ct.IsCancellationRequested && consoles.IsCompletedSuccessfully
                    && (consoles.Result.Count > 0 || steam.IsCompletedSuccessfully)) { }
        ct.ThrowIfCancellationRequested();
        var all = new List<CategoryRef>();
        if (named.IsCompletedSuccessfully && named.Result is { } exact) all.Add(exact);
        if (steam.IsCompletedSuccessfully) all.AddRange(steam.Result);
        all.AddRange(consoles.Result);
        string want = Key(query);
        return all.OrderBy(r => Rank(Key(r.Name), want)).ToList();   // stable
    }

    /// <summary>By exact name, which is case-sensitive: "minecraft" is tried as "Minecraft" too.</summary>
    private static async Task<CategoryRef?> NamedAsync(string query, CancellationToken ct)
    {
        foreach (string name in new[] { query, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(query) }.Distinct())
            if (await BoxArt.ByNameAsync(name, ct) is string url) return new CategoryRef { Name = name, Detail = "Found by name", BoxArtUrl = url };
        return null;
    }

    private static int Rank(string key, string want) => key == want ? 0 : key.StartsWith(want, StringComparison.Ordinal) ? 1 : 2;

    private sealed record Cover(string Title, string Key, string Console, string Url);

    private static readonly Lazy<List<Cover>> Index = new(() =>
    {
        var list = new List<Cover>();
        using var gz = new GZipStream(typeof(ArtSearch).Assembly.GetManifestResourceStream("console-art.txt.gz")!, CompressionMode.Decompress);
        using var reader = new StreamReader(gz);
        string repo = "", console = "";
        while (reader.ReadLine() is string line)
        {
            if (line.StartsWith('=')) { var p = line[1..].Split('|'); (repo, console) = (p[0], p[1]); continue; }
            string title = Title(line);
            list.Add(new Cover(title, Key(title), console,
                $"https://raw.githubusercontent.com/libretro-thumbnails/{repo}/master/Named_Boxarts/{Uri.EscapeDataString(line)}.png"));
        }
        return list;
    });

    /// <summary>"Legend of Zelda, The - Ocarina of Time (USA)" is "The Legend of Zelda: Ocarina of Time".</summary>
    private static string Title(string file)
    {
        string t = Regex.Replace(file, @"\s*[(\[].*", "").Replace(" _ ", " & ");
        t = Regex.Replace(t, @"^(.+?), (The|A|An)(?= - |$)", "$2 $1");
        int dash = t.IndexOf(" - ", StringComparison.Ordinal);
        return dash < 0 ? t : t[..dash] + ": " + t[(dash + 3)..];
    }

    private static List<CategoryRef> Consoles(string query)
    {
        string want = Key(query);
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Key).Where(w => w.Length > 0).ToArray();
        if (words.Length == 0) return new();
        return Index.Value.Where(c => words.All(w => c.Key.Contains(w, StringComparison.Ordinal)))
            .OrderBy(c => Rank(c.Key, want)).ThenBy(c => c.Key.Length).Take(20)
            .Select(c => new CategoryRef { Name = c.Title, Detail = c.Console, BoxArtUrl = c.Url }).ToList();
    }

    /// <summary>For comparing titles: "Librarian: Tidy Up the Arcane Library!" = "Librarian Tidy Up the Arcane Library".</summary>
    public static string Key(string title)
    {
        var sb = new StringBuilder();
        title = Regex.Replace(title.Replace("&", "and"), @"\bversion$", "", RegexOptions.IgnoreCase);
        foreach (char c in title.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c)) sb.Append(char.ToLowerInvariant(c));
        return sb.ToString();
    }

    private static async Task<JsonDocument> GetAsync(string url, CancellationToken ct) =>
        JsonDocument.Parse(await Http.GetStringAsync(url, ct));

    private static async Task<List<CategoryRef>> SteamAsync(string query, CancellationToken ct)
    {
        using var found = await GetAsync("https://store.steampowered.com/api/storesearch/?l=english&cc=US&term=" + Uri.EscapeDataString(query), ct);
        var ids = found.RootElement.GetProperty("items").EnumerateArray().Select(i => new { appid = i.GetProperty("id").GetInt32() }).ToList();
        if (ids.Count == 0) return new();
        string input = JsonSerializer.Serialize(new
        {
            ids, context = new { language = "english", country_code = "US" }, data_request = new { include_assets = true },
        });
        using var details = await GetAsync("https://api.steampowered.com/IStoreBrowseService/GetItems/v1?input_json=" + Uri.EscapeDataString(input), ct);
        var list = new List<CategoryRef>();
        foreach (var item in details.RootElement.GetProperty("response").GetProperty("store_items").EnumerateArray())
        {
            // Type 0 is a game (the rest: soundtracks, DLC, mods...)
            if (!item.TryGetProperty("type", out var type) || type.GetInt32() != 0 || !item.TryGetProperty("name", out var name)
                || !item.TryGetProperty("assets", out var assets) || !assets.TryGetProperty("library_capsule", out var cover)
                || !assets.TryGetProperty("asset_url_format", out var format)) continue;
            list.Add(new CategoryRef
            {
                Name = name.GetString() ?? "", Detail = "Steam",
                BoxArtUrl = "https://shared.steamstatic.com/store_item_assets/" + format.GetString()!.Replace("${FILENAME}", cover.GetString()),
            });
        }
        return list;
    }
}
