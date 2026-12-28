using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace PokemonHelper;

internal enum Weather
{
    Clear, Sun, Rain, Hail, Sand, HeavyRain, HarshSun, Winds
}
internal readonly record struct Modifiers(Weather Weather = Weather.Clear, bool Reflect = false, bool LightScreen = false, bool Multi = false, bool Tailwind = false, bool RivalWind = false, int Terrain = 0, bool Critical = false, Aura Auras = Aura.None);

internal static class Gear
{
    static readonly int[] Order = [10, 11, 13, 12, 15, 2, 4, 5, 3, 14, 7, 6, 8, 16, 17, 9, 1];
    static readonly Dictionary<int, int> Evolution = Mon.Rows("evolutions")
        .GroupBy(r => int.Parse(r[0])).ToDictionary(g => g.Key, g => g.Min(r => int.Parse(r[1])));
    public static bool CanEvolve(int species, bool gen7) => Evolution.GetValueOrDefault(species, 99) <= (gen7 ? 7 : 6);
    public static int Plate(int item) => item switch { >= 298 and <= 313 => Order[item - 298], 644 => 18, _ => 0 };
    public static int Boost(int item) => item switch
    {
        251 => 1,
        241 => 2,
        244 => 3,
        245 => 4,
        237 => 5,
        238 or 315 => 6,
        222 => 7,
        247 => 8,
        233 => 9,
        249 => 10,
        243 or 254 or 317 => 11,
        239 or 318 => 12,
        242 => 13,
        248 or 314 => 14,
        246 => 15,
        250 => 16,
        240 => 17,
        _ => Plate(item)
    };
    public static int Resist(int item) => item switch { >= 184 and <= 200 => Order[item - 184], 686 => 18, _ => 0 };
    public static int Gem(int item) => item switch { >= 548 and <= 564 => Order[item - 548], 715 => 18, _ => 0 };
    public static bool Removable(Reader.Member m)
    {
        if (m.Item == 0 || m.ItemName.EndsWith(" Z", StringComparison.Ordinal))
            return false;
        if (m.Species == 493 && Plate(m.Item) > 0 || m.Species == 649 && m.ItemName.EndsWith(" Drive", StringComparison.Ordinal) ||
           m.Species == 773 && m.ItemName.EndsWith(" Memory", StringComparison.Ordinal))
            return false;
        if ((m.Species, m.Item) is (487, 112) or (383, 534) or (382, 535))
            return false;
        int[] stones = [94, 282, 181, 3, 6, 9, 150, 150, 257, 308, 229, 306, 354, 248, 212, 127, 142, 448, 460, 115, 130, 359, 6, 65, 214, 303, 310, 445, 380, 381];
        int[] oras = [260, 254, 302, 334, 475, 531, 376, 319, 80, 208, 18, 362, 719];
        return m.Item switch
        {
            >= 656 and <= 685 => stones[m.Item - 656] != m.Species,
            >= 752 and <= 764 => oras[m.Item - 752] != m.Species,
            767 => m.Species != 323,
            768 => m.Species != 428,
            769 => m.Species != 373,
            770 => m.Species != 15,
            _ => true
        };
    }
}

internal readonly record struct Screens(bool Reflect, bool LightScreen, int? ReflectTurns = null, int? LightScreenTurns = null)
{
    public int Wind
    {
        get; init;
    }
    public bool Rocks
    {
        get; init;
    }
    public int Spikes
    {
        get; init;
    }
    public override string ToString()
    {
        static string Timer(int? turns) => turns is int count ? BattleConditions.Duration(count) : "?";
        if (!Reflect && !LightScreen && Wind == 0 && !Rocks && Spikes == 0)
            return "–";
        var labels = new List<string>();
        if (Wind > 0)
            labels.Add($"Tailwind {Timer(Wind)}");
        if (Rocks)
            labels.Add("Rocks");
        if (Spikes > 0)
            labels.Add($"Spikes ×{Spikes}");
        if (Reflect)
            labels.Add($"Reflect {Timer(ReflectTurns)}");
        if (LightScreen)
            labels.Add($"Light Screen {Timer(LightScreenTurns)}");
        return string.Join(" · ", labels);
    }
}
internal readonly record struct BattleConditions(Weather? Sky, int Turns, Screens? Player, Screens? Rival)
{
    public static string Duration(int turns) => turns == 1 ? "1 turn" : $"{turns} turns";

    public string WeatherLabel(Weather? manual)
    {
        var current = manual ?? Sky;
        if (current == null)
            return "Weather ?";
        if (current is Weather.Clear or Weather.HeavyRain or Weather.HarshSun or Weather.Winds)
            return current.ToString()!;
        return current == Sky && Turns > 0 ? $"{current} · {Duration(Turns)}" : $"{current} ?";
    }
}
internal sealed partial class Reader
{
    uint battleModule;
    public BattleConditions Conditions
    {
        get; private set;
    }
    public List<Member> EnemyTeam { get; } = new();

    // In X 1.0 the side-effect lookup loads the current table from a
    // relocated literal. Reject any build whose lookup differs.
    internal static uint ScreenTable(byte[] lookup)
    {
        uint[] expected = [0xe59f2014, 0xe0800200, 0xe0820200, 0xe7900201, 0xe3500000, 0x13a00001, 0xe12fff1e];
        if (lookup.Length != 32)
            return 0;
        for (int i = 0; i < 7; i++)
            if (BitConverter.ToUInt32(lookup, i * 4) != expected[i])
                return 0;
        uint table = BitConverter.ToUInt32(lookup, 28);
        return table >= 0x08000000 && table < 0x3ffffde0 && table % 4 == 0 ? table : 0;
    }
    // TeamEffectKind entries 0 and 1 are Reflect and Light Screen.
    internal static Screens ParseSide(byte[] data, int start)
    {
        // Gen6 Studio battle/constant/status_data.h and AddTeamEffectMutation.
        // Only turn-based durations have a countdown in bits 3 through 8.
        static int? Turns(uint status)
        {
            int kind = (int)(status & 7);
            int remaining = (int)((status >> 3) & 63);
            return kind is 0 or 3 && remaining is >= 1 and <= 8 ? remaining : null;
        }
        uint reflect = BitConverter.ToUInt32(data, start);
        uint light = BitConverter.ToUInt32(data, start + 16);
        return new(reflect != 0, light != 0, Turns(reflect), Turns(light));
    }
    internal static (Weather?, int) ReadSky(byte[] window, int manager)
    {
        // Server team block + 0xE8. The adjacent client block mirrors the
        // weather id but its duration can lag behind the server clock.
        int offset = manager + ClientBlock + ServerStride + 0xE8;
        if (offset + 8 > window.Length || window[offset + 1] > 7 ||
            window[offset + 1] != window[offset - ServerStride + 1])
            return (null, 0);
        int turns = BitConverter.ToInt32(window, offset + 4);
        var sky = (Weather)window[offset + 1];
        bool timed = sky is Weather.Sun or Weather.Rain or Weather.Hail or Weather.Sand;
        return (sky, timed && turns is > 0 and <= 8 ? turns : 0);
    }
    static int TurnsLeft(uint value) => (value & 7) is 0 or 3 && ((value >> 3) & 63) is > 0 and <= 4 ? (int)((value >> 3) & 63) : 0;
    async Task<BattleConditions> ReadConditions(byte[] window, int? manager)
    {
        var (sky, turns) = manager is int offset ? ReadSky(window, offset) : (null, 0);
        if (battleModule != 0)
        {
            uint table = ScreenTable(await Read(battleModule + 0xACEe8, 32));
            if (table != 0)
            {
                var data = await Read(table, 0x1A0);
                Screens Side(int start) => ParseSide(data, start) with
                {
                    Wind = TurnsLeft(BitConverter.ToUInt32(data, start + 4 * 16)),
                    Rocks = BitConverter.ToUInt32(data, start + 8 * 16) != 0,
                    Spikes = BitConverter.ToUInt32(data, start + 6 * 16) != 0 ? 1 : 0
                };
                return new(sky, turns, Side(0), Side(17 * 16));
            }
        }
        return new(sky, turns, null, null);
    }
}

partial class PanelWindow
{
    BattleConditions conditions;
    Reader.Member[] enemyTeam = [];
    bool showField;
    Weather? manualWeather;
    internal readonly record struct ScreenOverrides(bool? Reflect, bool? LightScreen)
    {
        public Screens? Apply(Screens? live)
        {
            if (live == null && this == default)
                return null;
            return new Screens(Reflect ?? live?.Reflect ?? false, LightScreen ?? live?.LightScreen ?? false,
                Reflect != false ? live?.ReflectTurns : null,
                LightScreen != false ? live?.LightScreenTurns : null)
            {
                Wind = live?.Wind ?? 0,
                Rocks = live?.Rocks ?? false,
                Spikes = live?.Spikes ?? 0
            };
        }
    }
    ScreenOverrides manualPlayer, manualRival;
    Screens? Home => manualPlayer.Apply(conditions.Player);
    Screens? Away => manualRival.Apply(conditions.Rival);
    IEnumerable<Reader.Member> ActiveMembers => party.Where(m => ours.Contains(m.Personality))
        .Concat(roster.Where(m => theirs.Contains(m.Personality))).Where(m => m.Hp > 0 && !m.Egg);
    Weather Sky => ActiveMembers.Any(m => m.Ability is 13 or 76) ? Weather.Clear : manualWeather ?? conditions.Sky ?? Weather.Clear;
    Modifiers Effects(bool incoming, Reader.Member? user = null, Reader.Member? defender = null)
    {
        var side = (incoming ? Home : Away) ?? default;
        var player = incoming ? defender : user;
        // A switch preview replaces the selected active slot, or the lead if viewing the bench.
        uint? outgoing = null;
        if (player != null && !ours.Contains(player.Personality) && ours.Count > 0)
            outgoing = picked.HasValue && ours.Contains(picked.Value) ? picked : ours[0];
        var extra = Aura.None;
        foreach (var m in ActiveMembers)
            if (m.Personality != outgoing && m.Personality != user?.Personality && m.Personality != defender?.Personality)
                extra |= Damage.AuraOf(m.Ability);
        return new(Sky, side.Reflect, side.LightScreen, format > 1, Wind(incoming), Wind(!incoming), terrain, Auras: extra);
    }
    void ConditionsBar()
    {
        string sky = conditions.WeatherLabel(manualWeather);
        if (Sky == Weather.Clear && (manualWeather ?? conditions.Sky) > Weather.Clear)
            sky += " (blocked)";
        var home = Home;
        var away = Away;
        bool custom = manualWeather != null || manualPlayer != default || manualRival != default;
        var summary = new StackPanel();
        summary.Children.Add(Center((showField ? "▾ " : "▸ ") + (custom ? "Manual · " : "") + sky));
        void AddSide(string name, Screens? side, string color)
        {
            var text = T($"{name}   {side?.ToString() ?? "?"}", 11, color, true);
            text.TextWrapping = TextWrapping.Wrap;
            summary.Children.Add(text);
        }
        if (home != default(Screens) || away != default(Screens))
        {
            AddSide("You", home, Blue);
            AddSide("Foe", away, Pink);
        }
        foreach (var mon in party.Where(p => ours.Contains(p.Personality)).Concat(ActiveOpponents()).Where(m => m.Confused))
            summary.Children.Add(T(Get(mon).Name + " · confused", 11, Gold));
        if (ExtraSummary() != "")
            AddExtra();
        void AddExtra()
        {
            var text = T(ExtraSummary(), 11, Gold);
            text.TextWrapping = TextWrapping.Wrap;
            summary.Children.Add(text);
        }
        var button = Click(summary, () => { showField = !showField; Render(); }, custom ? "#413562" : "#25252F");
        button.ToolTip = "Turns remaining · ? means no verified timer. Click to adjust.";
        page.Children.Add(button);
        if (!showField)
            return;
        page.Children.Add(Button("Weather · " + sky + "  ›", () =>
        {
            var next = (Weather)(((int)(manualWeather ?? conditions.Sky ?? Weather.Clear) + 1) % 8);
            manualWeather = next == conditions.Sky ? null : next;
            Render();
        }));
        void Toggles(string title, Screens? live, ScreenOverrides overrides, Action<ScreenOverrides> change)
        {
            var on = overrides.Apply(live) ?? default;
            static bool? Toggle(bool active, bool? actual) => !active == actual ? null : !active;
            var line = new UniformGrid { Columns = 2 };
            line.Children.Add(Button(title + " Reflect", () => { change(overrides with { Reflect = Toggle(on.Reflect, live?.Reflect) }); Render(); }, on.Reflect));
            line.Children.Add(Button(title + " Light Screen", () => { change(overrides with { LightScreen = Toggle(on.LightScreen, live?.LightScreen) }); Render(); }, on.LightScreen));
            page.Children.Add(line);
        }
        Toggles("My", conditions.Player, manualPlayer, v => manualPlayer = v);
        Toggles("Foe", conditions.Rival, manualRival, v => manualRival = v);
        FieldOptions();
        page.Children.Add(Button("Reset to live conditions", () => { ResetExtras(); manualPlayer = manualRival = default; manualWeather = null; Render(); }));
        Note("Unknown effects (?) are omitted. Tap weather to cycle. Overrides reset after battle.");
    }

    uint? inspecting;
    void EnemyStrip()
    {
        if (enemyTeam.Length == 0)
            return;
        var strip = new UniformGrid { Columns = Math.Min(6, Math.Max(3, enemyTeam.Length)), Margin = M(2) };
        page.Children.Add(T("OPPOSING TEAM", 10, Pink, true));
        foreach (var p in enemyTeam)
        {
            bool active = theirs.Contains(p.Personality);
            var stack = new StackPanel();
            stack.Children.Add(PartyPortrait(p));
            stack.Children.Add(Hp(p));
            if (StatusBadge(p) is { } badge)
                stack.Children.Add(badge);
            else
                stack.Children.Add(Center(active ? "IN" : p.Item > 0 ? "Item" : "–", active ? Pink : Muted, 9));
            var tile = Click(stack, () =>
            {
                inspecting = inspecting == p.Personality ? null : p.Personality;
                if (active)
                    FocusFoe(p);
                else
                    Render();
            }, active ? "#382133" : Surface, 2);
            tile.BorderBrush = B(foe?.Personality == p.Personality ? Pink : "#41354A");
            tile.BorderThickness = new Thickness(1);
            tile.Margin = new Thickness(1);
            if (p.Hp == 0)
                tile.Opacity = .5;
            tile.ToolTip = Get(p).Name + $" · {p.Hp}/{p.MaxHp} HP\n{p.ItemName} · {p.AbilityName}";
            strip.Children.Add(tile);
        }
        page.Children.Add(strip);
        if (enemyTeam.FirstOrDefault(p => p.Personality == inspecting) is { } chosen)
        {
            var details = new WrapPanel();
            details.Children.Add(T(Get(chosen).Name + "  ", 11, Pink, true));
            var item = T(chosen.ItemName + "  ", 11, Gold);
            var ability = T(chosen.AbilityName, 11, Blue);
            Describe(item, chosen, false);
            Describe(ability, chosen, true);
            details.Children.Add(item);
            details.Children.Add(ability);
            page.Children.Add(details);
            Note(string.Join(" · ", chosen.Moves.Where(m => m > 0).Select(Damage.MoveName)));
        }
    }
}
