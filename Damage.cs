using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PokemonHelper;

internal enum Ailment
{
    None, Paralysis, Sleep, Freeze, Burn, Poison, Toxic
}

internal record Stats(int Level, int Atk, int Def, int SpA, int SpD, int Friendship = 0, Ailment Status = Ailment.None, int Speed = 0)
{
    public bool Valid => Level is >= 1 and <= 100 && Atk is > 0 and <= 4000 && Def is > 0 and <= 4000
        && SpA is > 0 and <= 4000 && SpD is > 0 and <= 4000;
    public int StageCode
    {
        get; init;
    }
    public bool Afflicted => Status != Ailment.None;
    public int Stage(int index) => StageCode == 0 ? 0 : ((StageCode >> (index * 4)) & 15) - 6;
    public Stats? BaseStats
    {
        get; init;
    }
    static int Scale(int stat, int index) => Math.Clamp(stat * (2 + Math.Max(index - 6, 0)) / (2 + Math.Max(6 - index, 0)), 1, 4000);
    public Stats Adjust(ReadOnlySpan<byte> stages)
    {
        if (!Valid || stages.IndexOfAnyExcept((byte)0) < 0 || stages.IndexOfAnyInRange((byte)13, byte.MaxValue) >= 0)
            return this;
        int code = 1 << 20;
        for (int i = 0; i < 5; i++)
            code |= stages[i] << (4 * i);
        return this with
        {
            BaseStats = this,
            StageCode = code,
            Atk = Scale(Atk, stages[0]),
            Def = Scale(Def, stages[1]),
            SpA = Scale(SpA, stages[2]),
            SpD = Scale(SpD, stages[3]),
            Speed = Speed > 0 ? Scale(Speed, stages[4]) : 0
        };
    }
}

internal record Estimate(string Name, string Detail, int Low = 0, int High = 0, double Chance = 0)
{
    public string? Screen
    {
        get; init;
    }
    public int MinUses
    {
        get; init;
    }
    public int MaxUses
    {
        get; init;
    }
    public static Estimate FromRolls(string name, int hp, int[] rolls, int[]? later = null)
    {
        int lo = rolls.Min(), hi = rolls.Max();
        if (hi == 0)
            return new(name, "Immune");
        later ??= rolls;
        int min = 1 + (int)Math.Ceiling(Math.Max(0, hp - hi) / (double)later.Max());
        int max = 1 + (int)Math.Ceiling(Math.Max(0, hp - lo) / (double)later.Min());
        double chance = (double)rolls.Count(x => x >= hp) / rolls.Length;
        string uses = min == max ? (min == 1 ? "1 use" : $"{min} uses") : $"{min}–{max} uses";
        string odds = chance == 1 ? "100%" : chance == 0 ? "0%" : $"{chance * 100:0.##}%";
        return new(name, $"{lo}–{hi} HP  ·  {uses}\n{odds} KO in one use", lo, hi, chance)
        {
            MinUses = min,
            MaxUses = max
        };
    }
}

[Flags]
internal enum Aura
{
    None = 0, Dark = 1, Fairy = 2, Break = 4
}

internal static class Damage
{
    record Move(string Name, int Type, int Category, int Six, int Seven, int Hits);
    static readonly Dictionary<int, Move> moves = Mon.Rows("damage").ToDictionary(r => int.Parse(r[0]),
        r => new Move(CultureInfo.InvariantCulture.TextInfo.ToTitleCase(r[1].Replace('-', ' ')),
            int.Parse(r[2]), int.Parse(r[3]), int.Parse(r[4]), int.Parse(r[5]), int.Parse(r[6])));

    public static int MoveType(int id) => moves.TryGetValue(id, out var m) ? m.Type : 0;
    public static string MoveName(int id) => moves.TryGetValue(id, out var m) ? m.Name : "Unknown move";
    static readonly HashSet<(int, int)> flags = Mon.Rows("flags").Select(r => (int.Parse(r[0]), int.Parse(r[1]))).ToHashSet();
    static bool Has(int id, int flag) => flags.Contains((id, flag));
    static int Mod(int value, int multiplier) => Math.Max(1, (int)(((long)value * multiplier + 2047) / 4096));
    public static int AttackType(Reader.Member user, int id, Weather sky = Weather.Clear)
    {
        int type = id == 237 ? user.HiddenType : MoveType(id);
        if (id == 311)
            return sky switch
            {
                Weather.Sun or Weather.HarshSun => 10,
                Weather.Rain or Weather.HeavyRain => 11,
                Weather.Hail => 15,
                Weather.Sand => 6,
                _ => 1
            };
        if (id == 449)
            return Gear.Plate(user.Equipped) is > 0 and var plate ? plate : 1;
        if (user.Ability == 204 && Has(id, 9))
            return 11;
        if (id is 237 or 311 or 363 or 449 or 546 or 718 or 165 || type == 0)
            return type;
        if (user.Ability == 96)
            return 1;
        if (type != 1)
            return type;
        return user.Ability switch
        {
            174 => 15,
            182 => 18,
            184 => 3,
            206 => 13,
            _ => type
        };
    }
    public static double Stab(Reader.Member user, int id, Weather sky = Weather.Clear)
    {
        if (!moves.TryGetValue(id, out var m) || m.Category == 1 || id is 49 or 69 or 82 or 101 or 165)
            return 1;
        if (user.Ability == 168)
            return 1.5;
        return user.Current().Types.Contains(AttackType(user, id, sky)) ? (user.Ability == 91 ? 2 : 1.5) : 1;
    }
    static int DefenseAbility(Reader.Member user, int ability) =>
        (user.Ability is 104 or 163 or 164 && ability is not (231 or 232)) ? 0 : ability;
    public static double Effectiveness(Reader.Member user, Mon target, int ability, int id, Weather sky = Weather.Clear, int item = 0)
    {
        int type = AttackType(user, id, sky), def = DefenseAbility(user, ability);
        if ((type == 5 && item == 541 && id != 614) || (sky == Weather.HarshSun && type == 11) || (sky == Weather.HeavyRain && type == 10))
            return 0;
        if (user.Ability == 113 && type is 1 or 2)
            target = target with
            {
                Types = target.Types.Where(t => t != 8).ToArray()
            };
        if (id == 614)
            target = target with
            {
                Types = target.Types.Where(t => t != 3).ToArray()
            };
        double factor = target.Factor(type);
        if (sky == Weather.Winds && target.Types.Contains(3) && type is 6 or 13 or 15)
            factor /= 2;
        if (id == 573 && target.Types.Contains(11))
            factor *= 4;
        if (id == 560)
            factor *= target.Factor(3);
        bool immune = def switch
        {
            10 or 31 or 78 => type == 13,
            11 or 87 or 114 => type == 11,
            18 => type == 10,
            25 => factor <= 1,
            26 => type == 5 && id != 614,
            43 => Has(id, 9),
            157 => type == 12,
            171 => Has(id, 18),
            _ => false
        };
        return immune ? 0 : factor;
    }
    internal static Aura AuraOf(int ability) => ability switch
    {
        186 => Aura.Dark,
        187 => Aura.Fairy,
        188 => Aura.Break,
        _ => Aura.None
    };

    // Combine fixed-point modifiers before rounding the move's base power.
    static int Chain(int first, int second) => (first * second + 2048) / 4096;

    static int AbilityPowerModifier(int id, int power, int type, int ability, int def, bool gen7)
    {
        int mod = ability switch
        {
            101 when power <= 60 => 6144,
            89 when Has(id, 8) => 4915,
            173 when Has(id, 16) => 6144,
            178 when Has(id, 17) => 6144,
            181 when Has(id, 1) => 5325,
            174 or 182 or 184 or 206 when MoveType(id) == 1 && type != 1 => gen7 ? 4915 : 5325,
            96 when gen7 && type == 1 => 4915,
            _ => 4096
        };
        if (type == 10 && def == 85)
            mod /= 2;
        if (type == 10 && def == 87)
            mod = mod * 5 / 4;
        return mod;
    }
    // PokeAPI target 9 includes adjacent allies. Target 11 hits opponents only.
    static readonly HashSet<int> Nearby = [57, 89, 120, 153, 222, 435, 436, 482, 485, 523, 545, 570, 572, 586, 664, 693, 720];
    static readonly HashSet<int> AllFoes = [13, 51, 59, 75, 129, 145, 157, 181, 196, 239, 257, 284, 304, 314, 323, 330, 510, 522, 527, 547, 549, 555, 574, 591, 605, 614, 615, 616, 618, 619, 687, 691, 704, 728];
    public static bool HitsAllies(int id) => Nearby.Contains(id);
    public static bool Spread(int id, int enemies, int allies) => AllFoes.Contains(id) ? enemies > 1 : Nearby.Contains(id) && enemies + allies > 2;
    internal static Stats WeatherStats(Reader.Member member, Stats stats, Weather sky, bool gen7, int terrain = 0)
    {
        bool sun = sky is Weather.Sun or Weather.HarshSun;
        bool doubleSpeed = member.Ability switch
        {
            207 => terrain == 13,
            33 => sky is Weather.Rain or Weather.HeavyRain, // Swift Swim
            34 => sun, // Chlorophyll
            146 => sky == Weather.Sand, // Sand Rush
            202 => gen7 && sky == Weather.Hail, // Slush Rush
            _ => false
        };
        bool rockBoost = sky == Weather.Sand && member.Current().Types.Contains(6);
        return stats with
        {
            Speed = doubleSpeed ? stats.Speed * 2 : stats.Speed,
            SpA = sun && member.Ability == 94 ? Mod(stats.SpA, 6144) : stats.SpA,
            SpD = rockBoost ? Mod(stats.SpD, 6144) : stats.SpD
        };
    }

    internal static double SpeedItemMultiplier(Reader.Member member) => member.Equipped switch
    {
        287 => 1.5, // Choice Scarf
        215 or 278 or >= 289 and <= 294 => 0.5, // Macho Brace, Iron Ball, Power items
        _ => 1
    };

    internal static double StatusSpeedMultiplier(Reader.Member member, bool gen7)
    {
        if (member.Stats is not { Afflicted: true } stats)
            return 1;
        if (member.Ability == 95) // Quick Feet replaces the paralysis penalty.
            return 1.5;
        return stats.Status == Ailment.Paralysis ? (gen7 ? 0.5 : 0.25) : 1;
    }

    internal static int EffectiveSpeed(Reader.Member member, Stats adjusted, bool gen7)
    {
        if (adjusted.Speed <= 0)
            return 0;
        double status = StatusSpeedMultiplier(member, gen7);
        double speed = adjusted.Speed * SpeedItemMultiplier(member);
        // Quick Feet and item modifiers round together, then paralysis rounds down.
        int modified = (int)Math.Ceiling(speed * Math.Max(1, status) - 0.5);
        return Math.Max(1, (int)(modified * Math.Min(1, status)));
    }

    static int SpeedPower(int move, int attacker, int defender)
    {
        if (attacker <= 0 || defender <= 0)
            return 0;
        if (move == 360)
            return Math.Min(150, 25 * defender / attacker + 1);
        return (attacker / defender) switch
        {
            >= 4 => 150,
            3 => 120,
            2 => 80,
            1 => 60,
            _ => 40
        };
    }

    public static bool Grounded(Reader.Member m) => m.Equipped == 278 || (m.Ability != 26 && m.Equipped != 541 && !m.Current().Types.Contains(3));
    public static Estimate Calculate(Reader.Member user, Reader.Member foe, int id, bool gen7, bool spread = false, Modifiers field = default)
    {
        if (!moves.TryGetValue(id, out var m))
            return new("Unknown move", "Unavailable");
        if (m.Category == 1)
            return new(m.Name, "Status move");
        if (user.Stats is not { Valid: true } a || foe.Stats is not { Valid: true } d || foe.Hp <= 0)
            return new(m.Name, "Stats unavailable");
        var target = foe.Current();
        var sky = user.Ability is 13 or 76 || foe.Ability is 13 or 76 ? Weather.Clear : field.Weather;
        bool sun = sky is Weather.Sun or Weather.HarshSun, rain = sky is Weather.Rain or Weather.HeavyRain;
        int type = AttackType(user, id, sky), ability = user.Ability, def = DefenseAbility(user, foe.Ability);
        int item = user.Equipped, held = foe.Equipped;
        bool sash = (def == 5 || held == 275) && foe.Hp == foe.MaxHp;
        int power = id switch
        {
            360 or 486 => SpeedPower(id, EffectiveSpeed(user, WeatherStats(user, a, sky, gen7, field.Terrain), gen7) * (field.Tailwind ? 2 : 1),
                EffectiveSpeed(foe, WeatherStats(foe, d, sky, gen7, field.Terrain), gen7) * (field.RivalWind ? 2 : 1)),
            237 => 60,
            216 => Math.Max(1, a.Friendship * 2 / 5),
            218 => Math.Max(1, (255 - a.Friendship) * 2 / 5),
            284 or 323 => Math.Max(1, 150 * user.Hp / user.MaxHp),
            311 => sun || rain || sky is Weather.Hail or Weather.Sand ? 100 : 50,
            _ => gen7 ? m.Seven : m.Six
        };
        double factor = Effectiveness(user, target, foe.Ability, id, sky, held);
        int fixedDamage = id switch
        {
            49 => 20,
            82 => 40,
            69 or 101 => a.Level,
            _ => 0
        };
        if (fixedDamage > 0)
            return Estimate.FromRolls(m.Name, foe.Hp,
            [factor == 0 ? 0 : sash ? Math.Min(foe.Hp - 1, fixedDamage) : fixedDamage], [fixedDamage]);
        if (m.Hits is not (1 or 2) || power < 1 || id is 363 or 546 or 718
            or 206 or 610 or 497)
            return new(m.Name, "Conditional move · no estimate");
        if (factor == 0)
            return new(m.Name, "Immune");
        bool physical = m.Category == 2;
        var offense = WeatherStats(user, def == 109 ? a.BaseStats ?? a : a, sky, gen7);
        var guard = WeatherStats(foe, ability == 109 ? d.BaseStats ?? d : d, sky, gen7);
        int attack = id == 492 ? d.Atk : physical ? offense.Atk : offense.SpA;
        bool hitsDefense = physical || id is 473 or 540 or 548;
        int defense = hitsDefense ? guard.Def : guard.SpD;
        bool critical = (field.Critical || id is 480 or 524 || ability == 196 && d.Status is Ailment.Poison or Ailment.Toxic) && def is not (4 or 75);
        if (critical && id != 492 && a.BaseStats is { } original)
        {
            var baseOffense = WeatherStats(user, original, sky, gen7);
            attack = Math.Max(attack, physical ? baseOffense.Atk : baseOffense.SpA);
        }
        if (critical && d.BaseStats is { } initial)
        {
            var baseGuard = WeatherStats(foe, initial, sky, gen7);
            defense = Math.Min(defense, hitsDefense ? baseGuard.Def : baseGuard.SpD);
        }
        if (field.Terrain == type && type is 12 or 13 or 14 && Grounded(user))
            power = Mod(power, 6144);
        if (Grounded(foe) && ((field.Terrain == 18 && type == 16) || (field.Terrain == 12 && id is 89 or 222 or 523)))
            power = Mod(power, 2048);
        if (id == 263 && a.Status is Ailment.Burn or Ailment.Paralysis or Ailment.Poison or Ailment.Toxic)
            power *= 2;
        if (id == 512 && user.Item == 0)
            power *= 2;
        if (id == 282 && Gear.Removable(foe))
            power = Mod(power, 6144);
        var auras = field.Auras | AuraOf(ability) | AuraOf(foe.Ability);
        var matching = type switch
        {
            17 => Aura.Dark,
            18 => Aura.Fairy,
            _ => Aura.None
        };
        int auraMod = (matching & auras) == 0 ? 4096 : (auras & Aura.Break) != 0 ? 3072 : 5448;
        int itemMod = Gear.Boost(item) == type ? 4915 :
            Gear.Gem(item) == type ? 5325 : item == (physical ? 266 : 267) ? 4505 : 4096;
        int powerMod = AbilityPowerModifier(id, power, type, ability, def, gen7);
        if (id is 76 or 669 && (rain || sky is Weather.Hail or Weather.Sand))
            powerMod = Chain(powerMod, 2048);
        if ((ability == 138 && a.Status == Ailment.Burn && !physical) || (ability == 137 && a.Status is Ailment.Poison or Ailment.Toxic && physical))
            powerMod = Chain(powerMod, 6144);
        if (ability == 159 && sky == Weather.Sand && type is 5 or 6 or 9)
            powerMod = Chain(powerMod, 5325);
        power = Mod(power, Chain(Chain(powerMod, auraMod), itemMod));
        bool pinch = user.Hp * 3 <= user.MaxHp && (ability, type) is (65, 12) or (66, 10) or (67, 11) or (68, 7);
        int attackMod = ability switch
        {
            37 or 74 when physical => 8192,
            55 when physical => 6144,
            62 when physical && a.Afflicted => 6144,
            129 when user.Hp * 2 <= user.MaxHp => 2048,
            199 when type == 11 => 8192,
            200 when type == 9 => 6144,
            _ => pinch ? 6144 : 4096
        };
        if ((def == 47 && type is 10 or 15) || (def == 199 && type == 10))
            attackMod /= 2;
        attack = Mod(attack, attackMod);
        if (item == (physical ? 220 : 297))
            attack = Mod(attack, 6144);
        if ((item == 236 && user.Species == 25) || (item == 258 && physical && user.Species is 104 or 105) ||
            (item == 226 && !physical && user.Species == 366))
            attack *= 2;
        if ((held == 538 && Gear.CanEvolve(foe.Species, gen7)) || (held == 640 && !hitsDefense))
            defense = Mod(defense, 6144);
        if (held == 227 && !hitsDefense && foe.Species == 366)
            defense *= 2;
        if (def == 179 && hitsDefense && field.Terrain == 12)
            defense = Mod(defense, 6144);
        if (def == 169 && hitsDefense)
            defense *= 2;
        if (def == 63 && hitsDefense && d.Afflicted)
            defense = Mod(defense, 6144);
        int basic = (int)((2L * a.Level / 5 + 2) * power * attack / defense / 50) + 2;
        if (spread)
            basic = (basic * 3 + 1) / 4; // nearest integer, half rounds down
        if ((sun && type == 10) || (rain && type == 11))
            basic = Mod(basic, 6144);
        if ((sun && type == 11) || (rain && type == 10))
            basic = Mod(basic, 2048);
        if (critical)
            basic = basic * 3 / 2;
        double stab = Stab(user, id, sky);
        int final = 4096;
        if (def is 111 or 116 or 232 && factor > 1)
            final = 3072;
        if (def == 218)
        {
            if (Has(id, 1) && ability != 203)
                final /= 2;
            if (type == 10)
                final *= 2;
        }
        if (ability == 110 && factor < 1)
            final *= 2;
        if (ability == 233 && factor > 1)
            final = final * 5 / 4;
        if (item == 270)
            final = Mod(final, 5324);
        if (item == 268 && factor > 1)
            final = Mod(final, 4915);
        if (critical && ability == 97)
            final = Mod(final, 6144);
        bool screened = !critical && (physical ? field.Reflect : field.LightScreen) && ability != 151 && id is not (280 or 706);
        if (screened)
            final = Mod(final, field.Multi ? 2732 : 2048);
        // Each landed strike has 16 equally likely rolls. Round down after
        // the random factor, STAB, type effectiveness and burn separately.
        bool burnPenalty = physical && a.Status == Ailment.Burn && ability != 62 && id != 263;
        int Roll(int percent)
        {
            int n = basic * percent / 100;
            n = (int)(n * stab);
            n = (int)(n * factor);
            if (burnPenalty)
                n /= 2;
            n = Mod(n, final);
            return Math.Max(1, n);
        }
        var rolls = Enumerable.Range(85, 16).Select(Roll).ToArray();
        int First(int n)
        {
            if (Gear.Resist(held) == type && (factor > 1 || held == 200) && ability != 127)
                n = Mod(n, def == 247 ? 1024 : 2048);
            if (foe.Hp != foe.MaxHp)
                return n;
            if (def is 136 or 231)
                return Mod(n, 2048);
            return sash ? Math.Min(n, foe.Hp - 1) : n;
        }
        var first = m.Hits == 2 ? (from x in rolls from y in rolls select First(x) + y).ToArray() : rolls.Select(First).ToArray();
        var estimate = Estimate.FromRolls(m.Name, foe.Hp, first, [rolls.Min() * m.Hits, rolls.Max() * m.Hits]);
        if (auraMod != 4096)
        {
            string source = matching + " Aura" + (auraMod == 3072 ? " + Aura Break" : "");
            estimate = estimate with
            {
                Detail = estimate.Detail + $"\n{source} · move power ×{auraMod / 4096d:0.##}"
            };
        }
        if (itemMod != 4096)
            estimate = estimate with
            {
                Detail = estimate.Detail + $"\n{user.ItemName} · move power ×{itemMod / 4096d:0.##}"
            };
        if (burnPenalty)
            estimate = estimate with
            {
                Detail = estimate.Detail + "\nBurn · physical damage ×0.5"
            };
        if (!screened)
            return estimate;
        string screen = physical ? "Reflect" : "Light Screen";
        string reduction = field.Multi ? "⅓" : "½";
        return estimate with
        {
            Screen = screen,
            Detail = $"{estimate.Detail}\n{screen} · damage reduced by {reduction}"
        };
    }
}



