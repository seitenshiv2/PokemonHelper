using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Member = PokemonHelper.Reader.Member;

namespace PokemonHelper;

partial class PanelWindow
{
    static readonly ILookup<string, string[]> guide = Mon.Rows("guide").ToLookup(r => r[0] + r[1]);
    bool compactMode, trick, myWind, theirWind, rocks, confused, foeConfused, inspect, capture;
    int terrain, spikes;
    bool Wind(bool enemy) => enemy ? theirWind || Away?.Wind > 0 : myWind || Home?.Wind > 0;
    void ResetExtras()
    {
        trick = myWind = theirWind = rocks = confused = foeConfused = false;
        terrain = spikes = 0;
    }
    void FieldOptions()
    {
        Note("Manual effects · reset after battle");
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
        void Option(string label, bool on, Action apply) => grid.Children.Add(Button(label, () => { apply(); Render(); }, on));
        Option("Trick Room", trick, () => trick = !trick);
        int[] choices = gen7 ? [0, 12, 13, 18, 14] : [0, 12, 13, 18];
        Option(terrain == 0 ? "Terrain ›" : Mon.Labels[terrain] + " terrain", terrain != 0, () => terrain = choices[(Array.IndexOf(choices, terrain) + 1) % choices.Length]);
        Option("My Tailwind", Wind(false), () => myWind = !myWind);
        Option("Foe Tailwind", Wind(true), () => theirWind = !theirWind);
        Option("My rocks", rocks, () => rocks = !rocks);
        Option($"My spikes ×{spikes}", spikes > 0, () => spikes = (spikes + 1) % 4);
        Option("Me confused", confused, () => confused = !confused);
        Option("Foe confused", foeConfused, () => foeConfused = !foeConfused);
        page.Children.Add(grid);
    }
    string ExtraSummary() => string.Join(" · ", new[] { trick ? "Trick Room" : null, terrain > 0 ? Mon.Labels[terrain] + " terrain" : null, myWind ? "My Tailwind" : null, theirWind ? "Foe Tailwind" : null, rocks ? "My rocks" : null, spikes > 0 ? $"Spikes ×{spikes}" : null, confused ? "Me confused" : null, foeConfused ? "Foe confused" : null }.Where(x => x != null));

    int Speed(Member m, bool enemy) => m.Stats is { } s ? Damage.EffectiveSpeed(m, Damage.WeatherStats(m, s, Sky, gen7, terrain), gen7) * (Wind(enemy) ? 2 : 1) : 0;
    Border SpeedPill(Member m, Member other, bool enemy)
    {
        int a = Speed(m, enemy), b = Speed(other, !enemy);
        bool first = (a > b) != trick;
        bool tie = a == b, unknown = a == 0 || b == 0;
        string text = unknown ? "SPE ?" : tie ? "Tie" : trick ? first ? "↑ First" : "↓ Last" : first ? "▲ Faster" : "▼ Slower";
        var pill = Box(T(text, 10, unknown ? Muted : tie ? Gold : first ? Green : Red, true), tie ? Bg : first ? "#163A32" : "#492634", 2, 4);
        pill.Margin = new Thickness(5, 0, 0, 0);
        pill.ToolTip = $"{a} vs {b} Speed · equal priority" + (trick ? " · Trick Room" : "");
        return pill;
    }
    static string Priority(Member m, int id, bool seven)
    {
        var row = guide["M" + id].FirstOrDefault();
        if (row == null)
            return "";
        int n = int.Parse(row[2]);
        if (id == 117)
            n = 1;
        if (m.Ability == 158 && row[4] == "1")
            n++;
        if (m.Ability == 177 && Damage.MoveType(id) == 3 && (!seven || m.Hp == m.MaxHp))
            n++;
        if (seven && m.Ability == 205 && id is 105 or 135 or 156 or 208 or 234 or 235 or 236 or 303 or 355 or 456 or 659)
            n += 3;
        return n > 0 ? $" ↑ +{n}" : n < 0 ? $" ↓ {n}" : "";
    }

    readonly Dictionary<uint, List<Grid>> bars = new();
    Grid TrackHp(Member m)
    {
        var bar = Hp(m);
        if (!bars.TryGetValue(m.Personality, out var list))
            bars[m.Personality] = list = [];
        list.Add(bar);
        return bar;
    }
    void PreviewHit(Member user, Member target, int id, bool enemy, bool show)
    {
        var victims = new List<Member> { target };
        if (IsSpread(id, enemy))
        {
            victims.AddRange(enemy ? party.Where(p => ours.Contains(p.Personality)) : ActiveOpponents());
            if (Damage.HitsAllies(id))
                victims.AddRange(enemy ? ActiveOpponents() : party.Where(p => ours.Contains(p.Personality)));
        }
        foreach (var m in victims.DistinctBy(p => p.Personality))
        {
            if (m.Personality == user.Personality || !bars.TryGetValue(m.Personality, out var list))
                continue;
            bool friendly = (enemy ? theirs : ours).Contains(m.Personality);
            var hit = friendly ? Damage.Calculate(user, m, id, gen7, true, Effects(!enemy) with
            {
                Tailwind = Wind(enemy),
                RivalWind = Wind(enemy)
            }) : Hit(user, m, id, enemy);
            if (hit.High <= 0)
                continue;
            int low = Math.Max(0, m.Hp - hit.High), high = Math.Max(0, m.Hp - hit.Low);
            foreach (var bar in list)
            {
                if (!show)
                {
                    for (int i = bar.Children.Count - 1; i > 0; i--)
                        bar.Children.RemoveAt(i);
                    bar.Children[0].Visibility = Visibility.Visible;
                    continue;
                }
                bar.Children[0].Visibility = Visibility.Hidden;
                var overlay = new Grid();
                foreach (var (width, color) in new[] { (low, Green), (high - low, Gold), (m.Hp - high, Red) })
                {
                    overlay.ColumnDefinitions.Add(new()
                    {
                        Width = new GridLength(width, GridUnitType.Star)
                    });
                    var part = new Border { Background = B(color) };
                    Grid.SetColumn(part, overlay.ColumnDefinitions.Count - 1);
                    overlay.Children.Add(part);
                }
                bar.Children.Add(overlay);
            }
        }
    }
    string Critical(Member m, Member d, int id, bool enemy)
    {
        if (id is 49 or 69 or 82 or 101)
            return "";
        var hit = Damage.Calculate(m, d, id, gen7, IsSpread(id, enemy), Effects(enemy, m, d) with
        {
            Critical = true
        });
        if (hit.High <= 0)
            return "";
        if (d.Ability is 4 or 75 && m.Ability is not (104 or 163 or 164))
            return "\nCritical hits blocked";
        var stage = int.Parse(guide["M" + id].FirstOrDefault()?[3] ?? "0") + (m.Ability == 105 ? 1 : 0) + (m.Equipped is 232 or 326 ? 1 : 0);
        double odds = id is 480 or 524 || m.Ability == 196 && d.Stats?.Status is Ailment.Poison or Ailment.Toxic ? 1 : stage switch
        {
            0 => 1d / (gen7 ? 24 : 16),
            1 => .125,
            2 => .5,
            _ => 1
        };
        return $"\nCrit per strike {odds * 100:0.#}% · {hit.Low}–{hit.High} HP" + (hit.High >= d.Hp ? " · KO risk" : "");
    }

    int Entry(Member m)
    {
        if (m.Ability == 98)
            return 0;
        int loss = 0;
        if (rocks || Home?.Rocks == true)
            loss = Math.Max(1, (int)(m.MaxHp * m.Current().Factor(6) / 8));
        int layers = Math.Max(spikes, Home?.Spikes ?? 0);
        if (layers > 0 && Damage.Grounded(m))
            loss += Math.Max(1, m.MaxHp / (layers == 1 ? 8 : layers == 2 ? 6 : 4));
        return loss;
    }
    int Residual(Member m)
    {
        int tick = Math.Max(1, m.MaxHp / 16), net = m.Equipped == 234 ? tick : 0;
        var types = m.Current().Types;
        if (m.Equipped == 281)
            net += types.Contains(4) ? tick : m.Ability == 98 ? 0 : -Math.Max(1, m.MaxHp / 8);
        if (terrain == 12 && Damage.Grounded(m))
            net += tick;
        if (m.Ability == 98)
            return net;
        if (m.Stats?.Status == Ailment.Burn)
            net -= Math.Max(1, m.MaxHp / (gen7 ? 16 : 8) / (m.Ability == 85 ? 2 : 1));
        if (m.Stats?.Status is Ailment.Poison or Ailment.Toxic)
            net += m.Ability == 90 ? Math.Max(1, m.MaxHp / 8) : m.Stats.Status == Ailment.Toxic ? -tick : -Math.Max(1, m.MaxHp / 8);
        if (m.Ability is not (142 or 98) && m.Equipped != 650)
        {
            if (Sky == Weather.Sand && !types.Any(t => t is 5 or 6 or 9) && m.Ability is not (8 or 146 or 159))
                net -= tick;
            if (Sky == Weather.Hail && !types.Contains(15) && m.Ability is not (81 or 115 or 202))
                net -= tick;
        }
        if (Sky == Weather.Hail && m.Ability == 115 || Sky is Weather.Rain or Weather.HeavyRain && m.Ability == 44)
            net += tick;
        return net;
    }
    void Recommend(Member target)
    {
        if (ours.Count == 0)
        {
            Note("Mark your active Pokémon to compare reserves.");
            return;
        }
        var options = new List<(Member M, int Left, int Loss, int End, double Score, bool Partial)>();
        foreach (var m in party.Where(p => !p.Egg && p.Hp > 0 && !ours.Contains(p.Personality)))
        {
            int loss = Entry(m);
            if (loss >= m.Hp)
                continue;
            var fresh = m with
            {
                Hp = m.Hp - loss
            };
            int cost = 0;
            bool partial = false;
            foreach (var rival in ActiveOpponents().DefaultIfEmpty(target))
            {
                var hits = rival.Moves.Where(id => id > 0 && (rival != target || move == 0 || id == move)).Select(id => Hit(rival, fresh, id, true)).ToArray();
                partial |= hits.Length == 0 || hits.Any(h => h.High == 0 && h.Detail is not ("Status move" or "Immune"));
                cost += hits.Select(h => h.High).DefaultIfEmpty().Max();
            }
            int end = Residual(fresh);
            int left = fresh.Hp - cost;
            if (left <= 0 || left + end <= 0)
                continue;
            double reply = m.Moves.Where(x => x > 0).Select(x => Hit(fresh, target, x, false).Low).DefaultIfEmpty().Max();
            options.Add((m, left, loss, end, (double)Math.Min(m.MaxHp, left + end) / m.MaxHp + .25 * Math.Min(1, reply / Math.Max(1, target.Hp)), partial));
        }
        var pick = options.Where(o => !o.Partial).OrderByDescending(o => o.Score).FirstOrDefault();
        if (pick.M == null)
        {
            Note("No reserve has a verified survival estimate for this matchup.");
            return;
        }
        var card = new StackPanel();
        card.Children.Add(T("Suggested · " + Get(pick.M).Name, 13, Green, true));
        var detail = T($"Entry {-pick.Loss} HP · ≥{pick.Left} HP after rated hits · end turn {pick.End:+0;-0;0} HP", 11);
        detail.TextWrapping = TextWrapping.Wrap;
        card.Children.Add(detail);
        var box = Box(card, "#153630");
        box.ToolTip = "Survival first, then remaining HP and return damage. Assumes all active foes connect without crits. Toxic uses its first tick.";
        page.Children.Add(box);
    }

    enum EventKind
    {
        Start, End, Turn, Entry, Exit, Move, Health, Status, Field
    }
    record LogEvent(EventKind Kind, string Text, string Name = "", bool Rival = false, string Detail = "", int Delta = 0)
    {
        public string Time { get; } = DateTime.Now.ToString("HH:mm:ss");
    }
    readonly List<LogEvent> log = [];
    Dictionary<uint, Member> previous = new();
    HashSet<uint> previousRivals = [];
    string previousField = "";
    readonly Reader.TurnClock clock = new();
    int? loggedTurn;
    void ReadLog(Reader reader, int species)
    {
        if (reader.BetweenReads)
            return;
        if (species == 0 && reader.Field == null)
        {
            if (connection.Contains("Waiting for battle") || connection.StartsWith("Waiting for a Gen"))
            {
                clock.Reset();
                loggedTurn = null;
                Observe();
            }
            return;
        }
        if (!gen7 && reader.Field is { } field)
        {
            var battlers = party.Concat(roster).Where(m => field.Allies.Contains(m.Personality) || field.Enemies.Contains(m.Personality));
            Observe(clock.Update(battlers, enemyTeam.Length == 1));
        }
        else if (gen7 || clock.Current == null)
            Observe();
    }
    bool showPP;
    void Record(LogEvent entry)
    {
        log.Add(entry);
        if (log.Count > 250)
            log.RemoveAt(0);
    }

    string TurnTitle(int number) => clock.Relative ? $"Turn {number} · estimated" : $"Turn {number}";
    void Observe(int? turn = null)
    {
        if (foe == null && !automatic)
        {
            if (previousField != "")
                Record(new(EventKind.End, "Battle signal ended"));
            previous.Clear();
            previousRivals.Clear();
            previousField = "";
            return;
        }
        var active = party.Where(p => ours.Contains(p.Personality)).Concat(ActiveOpponents())
            .DistinctBy(m => m.Personality).ToDictionary(m => m.Personality);
        if (previousField == "")
        {
            loggedTurn = null;
            Record(new(EventKind.Start, "Battle started!"));
        }
        if (turn is int current && loggedTurn == null)
        {
            Record(new(EventKind.Turn, TurnTitle(current)));
            loggedTurn = current;
        }
        var fainted = new List<LogEvent>();
        foreach (var old in previous.Values.Where(m => !active.ContainsKey(m.Personality)))
        {
            var now = party.Concat(enemyTeam).FirstOrDefault(p => p.Personality == old.Personality);
            if (now?.Hp == 0)
                fainted.Add(new(EventKind.Exit, " fainted!", Get(old).Name, previousRivals.Contains(old.Personality)));
            else
                Record(new(EventKind.Exit, " left the field.", Get(old).Name, previousRivals.Contains(old.Personality)));
        }
        // Group simultaneous observations without guessing an exact turn or attributing HP loss to a move.
        var actions = new List<LogEvent>();
        var effects = new List<LogEvent>();
        foreach (var (key, m) in active)
        {
            string name = Get(m).Name;
            bool rival = theirs.Contains(key);
            if (!previous.TryGetValue(key, out var old))
            {
                Record(new(EventKind.Entry, rival ? " appeared!" : "!", name, rival, $"{m.Hp}/{m.MaxHp} HP"));
                continue;
            }
            if (m.Hp != old.Hp)
            {
                int change = m.Hp - old.Hp;
                effects.Add(new(EventKind.Health, change < 0 ? " lost " : " restored ", name, rival,
                    $"{Math.Abs(change) * 100d / m.MaxHp:0.#}% · {change:+0;-0} HP · {m.Hp}/{m.MaxHp}", change));
            }
            if (m.Stats?.Status != old.Stats?.Status)
            {
                string status = m.Stats?.Status switch
                {
                    Ailment.Paralysis => " was paralyzed!",
                    Ailment.Burn => " was burned!",
                    Ailment.Freeze => " was frozen solid!",
                    Ailment.Sleep => " fell asleep!",
                    Ailment.Toxic => " was badly poisoned!",
                    Ailment.Poison => " was poisoned!",
                    _ => " recovered from its status!"
                };
                effects.Add(new(EventKind.Status, status, name, rival));
            }
            if (m.Confused != old.Confused)
                effects.Add(new(EventKind.Status, m.Confused ? " became confused!" : " snapped out of confusion!", name, rival));
            if (!m.LiveMoves || !old.LiveMoves)
                continue;
            for (int i = 0; i < 4; i++)
                if (old.Moves[i] > 0 && (m.Moves[i] == old.Moves[i] || m.Moves[i] == 0) && m.Points(i) < old.Points(i))
                    actions.Add(new(EventKind.Move, Damage.MoveName(old.Moves[i]), name, rival, $"{m.Points(i)} PP left"));
        }
        foreach (var action in actions)
            Record(action);
        foreach (var exit in fainted)
            Record(exit);
        foreach (var effect in effects)
            Record(effect);
        var state = $"{conditions.WeatherLabel(null)} · You {conditions.Player?.ToString() ?? "?"} · Foe {conditions.Rival?.ToString() ?? "?"}";
        if (state != previousField)
            Record(new(EventKind.Field, state));
        // A fast-forward read can include both the last move and the new
        // command menu. Finish the prior turn before opening the next one.
        if (turn is int next && next != loggedTurn)
        {
            Record(new(EventKind.Turn, TurnTitle(next)));
            loggedTurn = next;
        }
        previousField = state;
        previousRivals = theirs.ToHashSet();
        previous = active;
    }

    void BattleLog()
    {
        var controls = new StackPanel { Orientation = Orientation.Horizontal };
        controls.Children.Add(Button("PP", () => { showPP = !showPP; Render(); }, showPP));
        controls.Children.Add(Button("Clear", () => { log.Clear(); loggedTurn = null; Render(); }));
        page.Children.Add(Line(T("Battle log", 14, Ink, true), controls));
        Note("* Move inferred from PP. HP is the net change between reads." + (gen7 ? " Turn counter unavailable in Gen 7." : ""));
        if (showPP)
            foreach (var m in previous.Values)
            {
                page.Children.Add(T(Get(m).Name, 12, previousRivals.Contains(m.Personality) ? Pink : Blue, true));
                Note(string.Join(" · ", Enumerable.Range(0, 4).Where(i => m.Moves[i] > 0).Select(i => $"{Damage.MoveName(m.Moves[i])} {m.Points(i)} PP")));
            }
        if (log.Count == 0)
            Note("Waiting for battle events.");
        foreach (var e in log)
        {
            if (e.Kind is EventKind.Start or EventKind.Turn)
            {
                var header = Box(Line(T(e.Text, 12, Ink, true), T(e.Time, 10, Muted)), e.Kind == EventKind.Start ? "#49396F" : "#28283A", 5, 3);
                header.Margin = new Thickness(0, 7, 0, 3);
                page.Children.Add(header);
                continue;
            }
            var line = T("", 12);
            line.TextWrapping = TextWrapping.Wrap;
            line.TextTrimming = TextTrimming.None;
            line.Margin = new Thickness(4, 3, 3, 3);
            line.ToolTip = e.Time;
            void Run(string content, string color, bool strong = false) => line.Inlines.Add(new System.Windows.Documents.Run(content)
            {
                Foreground = B(color),
                FontWeight = strong ? FontWeights.Bold : FontWeights.Normal
            });
            if (e.Name != "")
            {
                if (e.Rival)
                    Run("The opposing ", Muted);
                else if (e.Kind == EventKind.Entry)
                    Run("Go! ", Ink);
                Run(e.Name, e.Rival ? Pink : Blue, true);
            }
            switch (e.Kind)
            {
                case EventKind.Move:
                    Run(" used ", Ink);
                    Run(e.Text + "!", Ink, true);
                    Run(" *", Gold, true);
                    Run("  " + e.Detail, Muted);
                    break;
                case EventKind.Health:
                    Run(e.Text, Muted);
                    var parts = e.Detail.Split(" · ");
                    Run(parts[0], e.Delta < 0 ? Red : Green, true);
                    Run(" of its HP.", Muted);
                    line.ToolTip = e.Time + " · " + e.Detail;
                    break;
                case EventKind.Field:
                case EventKind.End:
                    line.FontStyle = FontStyles.Italic;
                    line.FontSize = 11;
                    Run(e.Text, Muted);
                    break;
                default:
                    Run(e.Text, e.Kind == EventKind.Status ? Gold : Ink);
                    if (e.Detail != "")
                        Run("  " + e.Detail, Muted);
                    break;
            }
            page.Children.Add(line);
        }
    }

    int versionGroup = 15;
    void Inspect(Member m)
    {
        page.Children.Add(T(Get(m).Name + " · " + m.Nature, 13, Blue, true));
        Note($"HP / Atk / Def / Spe / SpA / SpD\nIV   {string.Join(" / ", Enumerable.Range(0, 6).Select(i => (m.IV >> (5 * i)) & 31))}\nEV  {m.EV}\nFriendship {m.Stats?.Friendship} · Hidden Power {Mon.Labels[m.HiddenType]}");
        int area = versionGroup == 18 ? 17 : versionGroup;
        var paths = guide["E" + m.Species].Where(r => int.Parse(r[2]) <= versionGroup && (!new[] { 82, 299, 737 }.Contains(m.Species) && !r[3].StartsWith("leafeon") && !r[3].StartsWith("glaceon") || int.Parse(r[2]) == area)).Select(r => r[3].Replace("friendship 160", "friendship 220")).Distinct();
        foreach (var path in paths)
            Note("Evolves into " + path);
        var learn = guide["L" + m.Species].Where(r => int.Parse(r[2]) == versionGroup && int.Parse(r[3]) > m.Stats?.Level).OrderBy(r => int.Parse(r[3])).Take(5);
        foreach (var r in learn)
            Note($"Lv. {r[3]} · {Damage.MoveName(int.Parse(r[4]))}");
        Note("Base species data · special form, location and version restrictions may apply.");
    }
    static double CatchOdds(Member m, int rate, double multiplier)
    {
        double status = m.Stats?.Status switch
        {
            Ailment.Sleep or Ailment.Freeze => 2.5,
            Ailment.Paralysis or Ailment.Burn or Ailment.Poison or Ailment.Toxic => 1.5,
            _ => 1
        };
        double a = (3d * m.MaxHp - 2 * m.Hp) / (3 * m.MaxHp) * rate * multiplier * status;
        return Math.Pow(Math.Clamp(a / 255, 0, 1), .75);
    }
    void Catch(Member m)
    {
        if (guide["C" + m.Species].FirstOrDefault() is not { } data)
            return;
        int rate = int.Parse(data[2]);
        Note("Wild targets only · approximate standard catches. Excludes critical captures, special encounters and powers.");
        var types = m.Current().Types;
        bool beast = gen7 && m.Species is (>= 793 and <= 799 or >= 803 and <= 806);
        if (gen7)
        {
            var player = Ally?.Stats?.Level ?? 0;
            var enemy = m.Stats?.Level ?? 100;
            int levelBall = player >= 4 * enemy ? 8 : player >= 2 * enemy ? 4 : player > enemy ? 2 : 1;
            void Ball(string label, double bonus, int? adjusted = null) => page.Children.Add(Line(T(label, 11), T($"{CatchOdds(m, adjusted ?? rate, beast && label != "Beast" ? .1 : bonus) * 100:0.#}%", 11, Green, true)));
            Ball("Beast", beast ? 5 : .1);
            Ball("Level", levelBall);
            Ball("Friend", 1);
            Ball("Lure · fishing", 5);
            Ball("Love · same species, opposite sex", 8);
            Ball("Fast · base Speed ≥100", 4);
            Ball("Moon · Moon Stone family", 4);
            int weight = int.Parse(data[3]);
            int adjust = weight < 1000 ? -20 : weight < 2000 ? 0 : weight < 3000 ? 20 : 30;
            Ball("Heavy", 1, Math.Clamp(rate + adjust, versionGroup == 17 ? 0 : 1, 255));
        }
        foreach (var (name, mult) in new (string, double)[] { ("Poké / Premier / Luxury / Heal", 1), ("Great", 1.5), ("Ultra", 2), ("Quick · first turn", 5), ("Dusk · dark", gen7 ? 3 : 3.5), ("Repeat · caught", gen7 ? 3.5 : 3), ("Net", types.Any(t => t is 7 or 11) ? gen7 ? 3.5 : 3 : 1), ("Dive · fishing / surfing", 3.5), ("Timer · turn 11+", 4), ("Nest", Math.Max(1, (41 - (m.Stats?.Level ?? 100)) / 10d)), ("Master", 255) })
            page.Children.Add(Line(T(name, 11), T(name == "Master" ? "100%" : $"{CatchOdds(m, rate, beast ? .1 : mult) * 100:0.#}%", 11, Green, true)));
    }


    bool CheckTools(Member target)
    {
        var m = Ally!;
        if (!Priority(m, 98, false).Contains("+1") || Speed(m, false) != 50 || !guide["L657"].Any())
            return false;
        var original = party;
        var partner = m with
        {
            Personality = 9999,
            Ability = 187
        };
        var reserve = m with
        {
            Personality = 9998,
            Ability = 0
        };
        party = [.. party, partner, reserve];
        int baseline = Hit(m, target, 585, false).High;
        ours.Add(partner.Personality);
        int boosted = Hit(m, target, 585, false).High;
        ours.Remove(partner.Personality);
        party = party.Select(p => p.Personality == m.Personality ? p with { Ability = 187 } : p).ToArray();
        bool cleared = Effects(false, reserve, target).Auras == Aura.None && Effects(true, target, reserve).Auras == Aura.None;
        party = original;
        if (!cleared || boosted <= baseline || baseline != Hit(m, target, 585, false).High)
            return false;
        var normal = Hit(m, target, 352, false);
        var critical = Damage.Calculate(m, target, 352, false, field: Effects(false) with
        {
            Critical = true
        });
        if (critical.High <= normal.High || CatchOdds(target, 45, 1) >= CatchOdds(target, 45, 2))
            return false;
        myWind = true;
        spikes = 1;
        if (Speed(m, false) != 100 || Entry(m) == 0)
            return false;
        ResetExtras();
        PreviewHit(m, target, 352, false, true);
        if (!bars.TryGetValue(target.Personality, out var affected) || affected.Any(b => b.Children.Count != 2))
            return false;
        PreviewHit(m, target, 352, false, false);
        if (affected.Any(b => b.Children.Count != 1))
            return false;
        var old = party[2];
        party[2] = old with
        {
            PP = 4
        };
        Observe(1);
        party[2] = old with
        {
            PP = 3,
            Hp = old.Hp - 4
        };
        Observe();
        int entries = log.Count;
        Observe();
        if (log.Count != entries)
            return false;
        var opponent = target with
        {
            PP = 0x0A000000,
            Hp = target.Hp - 20
        };
        roster = [opponent];
        Observe();
        roster = [opponent with { PP = 0x09000000 }];
        party[2] = old with
        {
            PP = 3,
            Hp = old.Hp - 19
        };
        Observe();
        if (!log.Any(x => x.Kind == EventKind.Move && x.Rival && x.Text == "Psybeam"))
            return false;
        Observe(2);
        Observe(2);
        if (!log.Where(e => e.Kind == EventKind.Turn).Select(e => e.Text).SequenceEqual(new[] { "Turn 1", "Turn 2" }) ||
            log.Last().Kind != EventKind.Turn)
            return false;
        roster = [target];
        Choose(3);
        if (!log.Any(x => x.Kind == EventKind.Move && x.Text == "Round") || !log.Any(x => x.Kind == EventKind.Health && x.Delta == -4))
            return false;
        party[2] = old;
        inspect = capture = compactMode = true;
        Choose(0);
        if (!LabelsIn(page).Any(t => t.Text == "Inspect Drowzee") || LabelsIn(page).Any(t => t.Text == "Inspect Frogadier"))
            return false;
        inspectedAlly = m.Personality;
        Render();
        if (!LabelsIn(page).Any(t => t.Text.StartsWith("Frogadier ·")))
            return false;
        inspectedAlly = null;
        inspect = capture = compactMode = false;
        return true;
    }

    void Utilities(Member? you, Member? enemy)
    {
        if ((enemy ?? you) is { } subject)
        {
            page.Children.Add(Button("Inspect " + Get(subject).Name, () => { inspect = !inspect; Render(); }, inspect));
            if (inspect)
                Inspect(subject);
        }
        if (enemy != null)
        {
            page.Children.Add(Button("Wild catch odds", () => { capture = !capture; Render(); }, capture));
            if (capture)
                Catch(enemy);
        }
    }
}
