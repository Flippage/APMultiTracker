using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace APMultiTracker;

/// <summary>A multiworld's whole feed, kept until it's deleted: %APPDATA%\APMultiTracker\feeds\{id}.jsonl. One line per
/// message, only ever added to. What happened while the tracker wasn't connected is merged in afterwards
/// (<see cref="TrackerStore"/>); the room doesn't know when that was, only that it was between two times.</summary>
public sealed class FeedLog
{
    private readonly string _path;
    private readonly List<string> _unsaved = new();
    /// <summary>Messages about something that happens once (an item found, a goal) or can be looked up (a hint).</summary>
    private readonly Dictionary<string, FeedMessage> _byKey = new();

    public List<FeedMessage> Messages { get; private set; } = new();
    /// <summary>Until when nothing was missed (null: never connected).</summary>
    public DateTime? Until { get; private set; }
    public Task Loaded { get; }

    public FeedLog(string worldId, Action loaded)
    {
        _path = PathOf(worldId);
        Loaded = ConfigStore.ReadOnly || !File.Exists(_path) ? Task.CompletedTask : LoadAsync(loaded);
    }

    private static string PathOf(string worldId) => Path.Combine(ConfigStore.Dir, "feeds", worldId + ".jsonl");

    public static void Delete(string worldId)
    {
        if (ConfigStore.ReadOnly) return;
        try { if (File.Exists(PathOf(worldId))) File.Delete(PathOf(worldId)); }
        catch (Exception ex) { Log.Warn("feed", "Couldn't delete a feed: " + ex.Message); }
    }

    private async Task LoadAsync(Action loaded)
    {
        var (messages, until) = await Task.Run(() => Read(_path));
        // Messages can arrive while this is loading
        var early = Messages;
        Messages = new();
        _byKey.Clear();
        if (until > Until || Until == null) Until = until;
        Merge(messages, save: false);
        Merge(early, save: false);
        loaded();
    }

    private static (List<FeedMessage>, DateTime?) Read(string path)
    {
        var messages = new List<FeedMessage>();
        DateTime? until = null;
        try
        {
            foreach (string line in File.ReadLines(path))
            {
                try
                {
                    if (JsonNode.Parse(line) is not JsonObject o) continue;
                    if (o["until"] != null) { until = Time(o["until"]!); continue; }
                    var m = new FeedMessage(string.Intern(o["k"]!.GetValue<string>()), Time(o["t"]!),
                        o["s"]!.AsArray().Select(s => new FeedSegment(string.Intern(s![0]!.GetValue<string>()), string.Intern(s[1]!.GetValue<string>()))).ToList(),
                        o["p"]!.AsArray().Select(p => p!.GetValue<int>()).ToList())
                    {
                        Key = o["key"]?.GetValue<string>(), Missed = o["missed"] != null, MissedFrom = o["from"] is { } f ? Time(f) : null,
                    };
                    messages.Add(m);
                    if (!m.Missed && !(m.Time < until)) until = m.Time;   // the app can be closed without saying so
                }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException or NullReferenceException or ArgumentOutOfRangeException) { }   // cut off mid-line
            }
        }
        catch (IOException ex) { Log.Warn("feed", "Couldn't read a saved feed: " + ex.Message); }
        return (messages, until);
    }

    private static DateTime Time(JsonNode ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms.GetValue<long>()).LocalDateTime;
    private static long Ms(DateTime t) => new DateTimeOffset(t).ToUnixTimeMilliseconds();

    public bool Has(string key) => _byKey.ContainsKey(key);

    /// <summary>Added (false: already here). Replaced: it took the place of its "missed" copy.</summary>
    public bool Add(FeedMessage m, out bool replaced)
    {
        int before = Messages.Count;
        bool added = Merge(new[] { m }) > 0;
        replaced = added && Messages.Count == before;
        return added;
    }

    /// <summary>Adds messages at their place in time, leaving out what's already here. Returns how many were new.</summary>
    public int Merge(IReadOnlyList<FeedMessage> messages, bool save = true)
    {
        var added = new List<FeedMessage>();
        var replaced = new HashSet<FeedMessage>(ReferenceEqualityComparer.Instance);
        foreach (var m in messages)
        {
            if (m.Key != null)
            {
                if (_byKey.TryGetValue(m.Key, out var old))
                {
                    if (m.Missed || (!old.Missed && !m.IsHint)) continue;   // a hint can be asked for again
                    if (old.Missed) replaced.Add(old);   // now it's known when
                }
                _byKey[m.Key] = m;
            }
            added.Add(m);
        }
        if (added.Count == 0) return 0;
        if (replaced.Count > 0) { Messages.RemoveAll(replaced.Contains); added.RemoveAll(replaced.Contains); }
        if (Messages.Count == 0 || added.Min(m => m.Time) >= Messages[^1].Time) Messages.AddRange(added.OrderBy(m => m.Time));
        else Messages = Messages.Concat(added).OrderBy(m => m.Time).ToList();   // stable: same time = same order
        if (save && !ConfigStore.ReadOnly) _unsaved.AddRange(added.Select(Line));
        return added.Count;
    }

    private static string Line(FeedMessage m)
    {
        var o = new JsonObject
        {
            ["k"] = m.Kind, ["t"] = Ms(m.Time),
            ["s"] = new JsonArray(m.Segments.Select(s => (JsonNode)new JsonArray(s.Text, s.Color)).ToArray()),
            ["p"] = new JsonArray(m.Players.Select(p => (JsonNode)p).ToArray()),
        };
        if (m.Key != null) o["key"] = m.Key;
        if (m.Missed) o["missed"] = true;
        if (m.MissedFrom is { } from) o["from"] = Ms(from);
        return o.ToJsonString();
    }

    /// <summary>Self-test: what was missed lands before what came after it, nothing is listed twice, and a message seen
    /// live replaces its guess.</summary>
    internal static void SelfTest()
    {
        var t = new DateTime(2026, 1, 1, 12, 0, 0);
        static FeedMessage M(string text, DateTime time, string? key, bool missed = false) =>
            new("ItemSend", time, new[] { new FeedSegment(text, "") }, Array.Empty<int>()) { Key = key, Missed = missed };
        var log = new FeedLog("selftest", () => { });
        log.Add(M("a", t, "1"), out _);
        log.Add(M("c", t.AddHours(2), "3"), out _);
        int added = log.Merge(new[] { M("a2", t.AddHours(1), "1", true), M("b", t.AddHours(1), "2", true), M("d", t.AddHours(1), "4", true) });
        bool isNew = log.Add(M("D", t.AddHours(3), "4"), out bool replaced);
        string got = string.Join(",", log.Messages.Select(m => m.Text));
        if (added != 2 || got != "a,b,c,D" || !isNew || !replaced)
            throw new InvalidOperationException($"Missed feed messages merged wrongly: {added}, {got}, {isNew}, {replaced}.");
        log.Add(M("e", t.AddHours(4), "5"), out replaced);
        if (replaced) throw new InvalidOperationException("A new feed message was taken for a replacement.");
    }

    /// <summary>No longer connected: anything after this is missed.</summary>
    public void Stop(DateTime when)
    {
        Until = when;
        if (!ConfigStore.ReadOnly) _unsaved.Add(new JsonObject { ["until"] = Ms(when) }.ToJsonString());
        Flush();
    }

    public void Flush()
    {
        if (_unsaved.Count == 0 || ConfigStore.ReadOnly) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.AppendAllText(_path, string.Join('\n', _unsaved) + "\n", new UTF8Encoding(false));
            _unsaved.Clear();
        }
        catch (Exception ex) { Log.Warn("feed", "Couldn't save the feed (trying again): " + ex.Message); }
    }
}
