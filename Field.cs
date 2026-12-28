using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Member = PokemonHelper.Reader.Member;

namespace PokemonHelper;

partial class PanelWindow
{
    const string Red = "#FF8699";
    Member[] roster = [];
    readonly List<uint> ours = [], theirs = [];
    int format = 1;
    uint? pinned, marker;
    bool singleTarget;
    record Risk(bool Danger, bool Unknown, string Summary);
    readonly Dictionary<uint, Risk> risks = new();

    bool automatic;
    uint? lastChoosing;
    bool? wild;
    void SyncField(Member[] records, Member? marked, int species, Reader.Lineup? field = null)
    {
        roster = records;
        wild = field?.Wild;
        dusk = field?.Dusk ?? default;
        if (field != null && (wild != true || !theirs.SequenceEqual(field.Enemies)))
            duskOverride = null;
        if (field is { Wild: true, Enemies.Length: 1 })
            throws.Observe(field.Enemies[0], field.BallsLeft);
        else if (field is { Wild: false })
            throws.Observe(null, null);
        if (field != null)
        {
            bool enemyChanged = !automatic || !theirs.SequenceEqual(field.Enemies);
            bool changed = !automatic || !ours.SequenceEqual(field.Allies);
            bool validSelection = party.Any(p => p.Personality == picked && p.Hp > 0 && !p.Egg);
            // Follow command changes, but leave a manual preview alone between polls.
            if (field.Choosing is uint choosing && field.Allies.Contains(choosing) &&
                party.Any(p => p.Personality == choosing && p.Hp > 0 && !p.Egg))
            {
                if (choosing != lastChoosing || changed || enemyChanged || !validSelection)
                    picked = choosing;
                lastChoosing = choosing;
            }
            else if (changed || enemyChanged || !validSelection)
            {
                lastChoosing = null;
                // Prefer a newly switched-in teammate, skipping an NPC partner.
                picked = field.Allies
                    .Where(id => party.Any(p => p.Personality == id && p.Hp > 0 && !p.Egg))
                    .OrderBy(id => ours.Contains(id))
                    .Select(id => (uint?)id)
                    .FirstOrDefault();
            }
            if (enemyChanged)
            {
                pinned = field.Enemies.OrderBy(id => theirs.Contains(id)).Select(id => (uint?)id).FirstOrDefault();
                move = 0;
            }
            if (changed || enemyChanged)
                singleTarget = false;
            automatic = true;
            format = field.Count;
            ours.Clear();
            ours.AddRange(field.Allies);
            theirs.Clear();
            theirs.AddRange(field.Enemies);
            foe = records.FirstOrDefault(m => m.Personality == pinned) ?? records.FirstOrDefault();
            target = foe == null ? null : Get(foe);
            return;
        }
        if (automatic || target == null && species > 0)
        {
            picked = null;
            ours.Clear();
        }
        lastChoosing = null;
        automatic = false;
        if (records.Length == 0)
        {
            ResetExtras();
            manualWeather = null;
            manualPlayer = manualRival = default;
            inspecting = null;

            picked = pinned = marker = null;
            theirs.Clear();
            ours.Clear();
            move = 0;
            format = 1;
            singleTarget = false;
        }
        if (marker != marked?.Personality && format == 1)
            pinned = null;
        marker = marked?.Personality;
        if (!records.Any(p => p.Personality == pinned))
            pinned = null;
        var next = records.FirstOrDefault(p => p.Personality == pinned) ?? marked ??
            records.FirstOrDefault(p => p.Species == species) ??
            (format > 1 ? records.FirstOrDefault(p => theirs.Contains(p.Personality)) ?? records.FirstOrDefault() : null);
        if (foe?.Personality != next?.Personality)
            move = 0;
        foe = next;
        target = next == null ? Mon.All.FirstOrDefault(m => m.Id == species) : Get(next);
        if (format == 1)
            theirs.Clear();
        Fill();
    }
    void Fill()
    {
        var eligible = party.Where(p => p.Hp > 0 && !p.Egg).Select(p => p.Personality).ToArray();
        ours.RemoveAll(id => !eligible.Contains(id));
        theirs.RemoveAll(id => !roster.Any(p => p.Personality == id));
        if (foe != null && !theirs.Contains(foe.Personality))
            Replace(theirs, foe.Personality);
        if (format > 1)
            foreach (var id in eligible)
                if (ours.Count < format && !ours.Contains(id))
                    ours.Add(id);
        foreach (var p in roster)
            if (theirs.Count < format && !theirs.Contains(p.Personality))
                theirs.Add(p.Personality);
    }
    void Replace(List<uint> side, uint id)
    {
        if (side.Contains(id))
            return;
        if (side.Count >= format)
            side.RemoveAt(0);
        side.Add(id);
    }
    void SetFormat(int count)
    {
        format = count;
        ours.Clear();
        theirs.Clear();
        singleTarget = false;
        if (count == 1 && roster.FirstOrDefault(p => p.Personality == marker) is { } marked)
        {
            pinned = null;
            foe = marked;
            target = Get(marked);
            move = 0;
        }
        Fill();
        Render();
    }
    void FocusFoe(Member p)
    {
        if (!theirs.Contains(p.Personality) && foe != null)
            theirs.Remove(foe.Personality);
        Replace(theirs, p.Personality);
        pinned = p.Personality;
        foe = p;
        target = Get(p);
        move = 0;
        Render();
    }
    bool IsSpread(int id, bool enemy) => format > 1 && !singleTarget &&
        Damage.Spread(id, enemy ? ours.Count : theirs.Count, enemy ? theirs.Count : ours.Count);
    Estimate Hit(Member user, Member defender, int id, bool enemy) =>
        Damage.Calculate(user, defender, id, gen7, IsSpread(id, enemy), Effects(enemy, user, defender));

    void EvaluateThreats()
    {
        risks.Clear();
        foreach (var p in party.Where(p => p.Hp > 0 && !p.Egg))
        {
            int total = 0;
            bool unknown = false;
            var notes = new List<string>();
            foreach (var rival in roster.Where(m => theirs.Contains(m.Personality)))
            {
                var hits = rival.Moves.Where(id => id > 0).Select(id => Hit(rival, p, id, true)).ToArray();
                unknown |= hits.Length == 0 || hits.Any(h => h.High == 0 && h.Detail is not ("Immune" or "Status move"));
                var strongest = hits.MaxBy(h => h.High);
                if (strongest == null || strongest.High == 0)
                    continue;
                total += strongest.High;
                notes.Add($"{Get(rival).Name} · {strongest.Name} ≤ {strongest.High} HP");
            }
            notes.Add($"Combined maximum {total} / {p.Hp} HP" + (unknown ? " · incomplete" : ""));
            risks[p.Personality] = new(total >= p.Hp, unknown, string.Join("\n", notes));
        }
    }


    // Keep field order stable when the user focuses a different foe for Switch or Types.
    Member[] ActiveOpponents() => theirs
        .Select(id => roster.FirstOrDefault(m => m.Personality == id))
        .OfType<Member>().ToArray();

    void DoubleBattle(Member ally, Member[] opponents)
    {
        var summary = new StackPanel();
        summary.Children.Add(T($"YOUR PICK   ·   Lv. {ally.Stats?.Level}", 10, Blue, true));
        summary.Children.Add(Portrait(ally, Blue, compact: true));
        if (ally.Stats is { Valid: true } stats)
            summary.Children.Add(StatGrid(ally, stats));
        page.Children.Add(Box(summary, Surface, 4));

        foreach (var rival in opponents)
        {
            bool selected = rival.Personality == foe?.Personality;
            var card = new StackPanel();
            var header = Click(Portrait(rival, Pink, compact: true), () => FocusFoe(rival),
                selected ? "#382133" : Surface, 2);
            header.ToolTip = $"Lv. {rival.Stats?.Level} · Focus for party highlights, Switch and Types";
            card.Children.Add(header);
            card.Children.Add(MoveTable(ally, rival, enemy: false, compact: true));
            var box = Box(card, Surface, 3);
            box.BorderBrush = B(selected ? Pink : "#424257");
            box.BorderThickness = new Thickness(1);
            box.Margin = new Thickness(0, 4, 0, 0);
            page.Children.Add(box);
        }

        var incoming = T($"DAMAGE TO {Get(ally).Name.ToUpperInvariant()}", 10, Pink, true);
        incoming.Margin = M(5);
        page.Children.Add(incoming);
        foreach (var rival in opponents)
        {
            var moves = new StackPanel();
            moves.Children.Add(MoveTable(rival, ally, enemy: true, compact: true));
            if (!compactMode && rival.Stats is { Valid: true } defense)
                moves.Children.Add(StatGrid(rival, defense));
            var panel = Box(moves, Surface, 4);
            panel.Margin = M(2);
            page.Children.Add(panel);
        }
    }

    void FieldControls()
    {
        EvaluateThreats();
        var modes = new UniformGrid { Rows = 1, Columns = 3 };
        string[] labels = ["Single", "Double", "Triple"];
        for (int i = 1; i <= 3; i++)
        {
            int count = i;
            modes.Children.Add(Button(labels[i - 1], () => SetFormat(count), format == count));
        }
        if (!automatic)
            page.Children.Add(modes);
        else if (format != 2 && ours.Count > 0)
            page.Children.Add(Button("In battle · " + string.Join(" + ", party.Where(p => ours.Contains(p.Personality)).Select(p => Get(p).Name)), () => { picked = ours[0]; Render(); }));
        bool showChoices = format == 2 && tab == 0
            ? !automatic && roster.Length > theirs.Count
            : (roster.Length > 1 || format > 1) && (!automatic || enemyTeam.Length < 2);
        if (showChoices)
        {
            var tiles = new UniformGrid { Columns = Math.Min(3, roster.Length), Margin = M(2) };
            foreach (var p in roster)
            {
                bool active = theirs.Contains(p.Personality), selected = foe?.Personality == p.Personality;
                var stack = new StackPanel();
                stack.Children.Add(IconFor(p, 33));
                stack.Children.Add(Center(Get(p).Name, selected ? Pink : active ? Ink : Muted, 11));
                stack.Children.Add(Hp(p));
                stack.Children.Add(Center($"{p.Hp}/{p.MaxHp}", Muted, 10));
                var tile = Click(stack, () => FocusFoe(p), selected ? "#472439" : Surface, 3);
                tile.Margin = new Thickness(1);
                tile.BorderBrush = B(selected ? Pink : active ? "#99788F" : "#32323F");
                tile.BorderThickness = new Thickness(1);
                tile.Opacity = active ? 1 : .65;
                tile.ToolTip = Get(p).Name + (active ? " · On field" : " · Click to replace the selected target");
                tiles.Children.Add(tile);
            }
            page.Children.Add(tiles);
        }
        if (format > 1)
        {
            var field = party.Where(p => ours.Contains(p.Personality)).Select(p => Get(p).Name);
            var line = T("In: " + string.Join(", ", field), 10, Muted);
            line.ToolTip = line.Text + "\nRight-click a party sprite to replace the oldest field selection.";
            if (!automatic)
                page.Children.Add(line);
            var spread = Button(singleTarget ? "Spread ×1" : "Spread ×0.75", () =>
            {
                singleTarget = !singleTarget;
                Render();
            }, singleTarget);
            spread.ToolTip = "Toggle between one and multiple targets for spread moves.";
            spread.Padding = new Thickness(4, 2, 4, 2);
            if (format == 2 && automatic)
            {
                var names = T(string.Join(" + ", field), 11, Blue, true);
                names.TextWrapping = TextWrapping.Wrap;
                names.ToolTip = names.Text;
                page.Children.Add(Line(names, spread));
            }
            else
                page.Children.Add(spread);
        }
        if (format == 2)
            return;
        var legend = T("Gold · OHKO    Green · 2× / 4×    Red · KO risk", 10, Muted);
        legend.TextWrapping = TextWrapping.Wrap;
        legend.ToolTip = "Gold indicates a guaranteed one-hit KO on hit. Green indicates a super-effective move. Red assumes each marked foe lands its strongest rated move. Check field selections after switches.";
        page.Children.Add(legend);
    }
}


