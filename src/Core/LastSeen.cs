using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;

namespace APMultiTracker;

/// <summary>What every game looked like when it was last connected: %APPDATA%\APMultiTracker\last-seen.json. Shown at the
/// next start while Archipelago loads and the rooms connect, and for multiworlds that aren't connected.</summary>
public static class LastSeen
{
    private static string FilePath => Path.Combine(ConfigStore.Dir, "last-seen.json");

    private static JsonObject? _all;
    private static JsonObject All
    {
        get
        {
            if (_all != null) return _all;
            try { if (!ConfigStore.ReadOnly && File.Exists(FilePath)) _all = JsonNode.Parse(File.ReadAllText(FilePath)) as JsonObject; }
            catch (Exception ex) { Log.Warn("tracker", "Couldn't read the last session's games: " + ex.Message); }
            return _all ??= new JsonObject();
        }
    }

    /// <summary>Updates these multiworlds' games; the others keep what was saved, until they're deleted.</summary>
    public static void Save(IEnumerable<LiveWorld> worlds)
    {
        if (ConfigStore.ReadOnly) return;
        try
        {
            foreach (var live in worlds)
                foreach (var s in live.Slots)
                {
                    if (s.Snapshot == null) continue;
                    All[s.Ref.Id] = new JsonObject
                    {
                        ["server"] = live.World.Server, ["name"] = s.SlotName, ["locked"] = s.Locked,
                        ["when"] = (s.LastSeen ?? DateTime.Now).ToString("O", CultureInfo.InvariantCulture),
                        ["data"] = WithoutArea(s.Snapshot),
                    };
                }
            var known = App.Config.Multiworlds.SelectMany(m => m.Slots).Select(s => s.Id).ToHashSet();
            foreach (string id in All.Select(p => p.Key).Where(id => !known.Contains(id)).ToList()) All.Remove(id);

            string tmp = FilePath + ".tmp";
            Directory.CreateDirectory(ConfigStore.Dir);
            File.WriteAllText(tmp, All.ToJsonString());
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch (Exception ex) { Log.Warn("tracker", "Couldn't save what the games looked like: " + ex.Message); }
    }

    /// <summary>You won't be standing there any more.</summary>
    internal static JsonObject WithoutArea(JsonObject snapshot)
    {
        var m = (JsonObject)snapshot.DeepClone();
        m.Remove("area");
        return m;
    }

    /// <summary>Only for the same slot in the same room: another room means another game.</summary>
    private static JsonObject? Find(Multiworld mw, SlotRef slot) =>
        All[slot.Id] is JsonObject o && o["data"] is JsonObject
        && o["server"]?.GetValue<string>() == mw.Server && o["name"]?.GetValue<string>() == slot.Name ? o : null;

    public static bool Has(Multiworld mw) => mw.Slots.Any(s => Find(mw, s) != null);

    public static void Restore(LiveWorld live)
    {
        foreach (var s in live.Slots)
        {
            if (Find(live.World, s.Ref) is not { } o) continue;
            try
            {
                var when = DateTime.Parse(o["when"]!.GetValue<string>(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                s.ShowLastSeen((JsonObject)o["data"]!.DeepClone(), o["locked"]?.GetValue<bool>() ?? false, when);
            }
            catch (Exception ex) { Log.Warn("tracker", $"Couldn't show the last session of {s.SlotName}: " + ex.Message); }
        }
    }
}
