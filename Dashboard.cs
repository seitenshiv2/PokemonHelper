using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Shell;
using System.Globalization;
using Member = PokemonHelper.Reader.Member;

namespace PokemonHelper;

partial class PanelWindow : Window
{
    const string Gold = "#FFD166";
    const string Bg = "#101015", Surface = "#1C1C24", Ink = "#F4F3FA", Muted = "#ACABBE", Blue = "#71D8F8", Pink = "#F297CD", Green = "#88E7AD";
    static readonly string[] colors = "686878 888991 BD5846 8279C9 994CA4 B78A46 9F873E 799537 6E5FA1 647B96 D86239 437CC7 45955E BD9322 CD5181 388EAA 6556C9 715E59 C86398".Split();
    static SolidColorBrush B(string color) => (SolidColorBrush)new BrushConverter().ConvertFromString(color)!;
    static Thickness M(double y) => new(0, y, 0, y);
    static TextBlock T(string text, double size = 12, string color = Ink, bool bold = false) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = B(color),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
        VerticalAlignment = VerticalAlignment.Center,
        TextTrimming = TextTrimming.CharacterEllipsis
    };
    static Border Box(UIElement child, string color = Surface, int pad = 6, int radius = 6) => new()
    {
        Child = child,
        Background = B(color),
        Padding = new Thickness(pad),
        CornerRadius = new CornerRadius(radius)
    };
    static Border Click(UIElement child, Action action, string color = Surface, int pad = 4)
    {
        var b = Box(child, color, pad, 5);
        b.Cursor = Cursors.Hand;
        b.MouseLeftButtonUp += (_, e) => { e.Handled = true; action(); };
        b.MouseEnter += (_, _) => b.Opacity = .76;
        b.MouseLeave += (_, _) => b.Opacity = 1;
        return b;
    }
    static Border Button(string text, Action click, bool on = false)
    {
        var label = T(text, 11, on ? Ink : Muted, true);
        label.TextAlignment = TextAlignment.Center;
        var b = Click(label, click, on ? "#534487" : "#25252F", 5);
        b.Margin = new Thickness(1);
        return b;
    }
    static DockPanel Line(UIElement left, UIElement right)
    {
        var row = new DockPanel();
        DockPanel.SetDock(right, Dock.Right);
        row.Children.Add(right);
        row.Children.Add(left);
        return row;
    }
    static Mon Get(Member m) => Mon.All.First(x => x.Id == m.Id);
    static Image IconFor(Member m, int width = 40)
    {
        var img = new Image
        {
            Source = File.Exists(Path.Combine(AppContext.BaseDirectory, "party.png")) ? Sprite(m) : Initials(m),
            Width = width,
            Height = width * .75,
            Stretch = Stretch.Uniform
        };
        Sprites.Attach(img, m);
        RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.NearestNeighbor);
        return img;
    }
    static readonly Dictionary<int, BitmapImage?> itemIcons = new();

    static BitmapImage? ItemIcon(int id)
    {
        if (itemIcons.TryGetValue(id, out var cached))
            return cached;

        var path = Path.Combine(AppContext.BaseDirectory, "Items", $"{id}.png");
        try
        {
            using var stream = File.OpenRead(path);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return itemIcons[id] = bitmap;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException)
        {
            return itemIcons[id] = null;
        }
    }

    // PokéAPI flavor text, indexed by the game's item and ability IDs.
    static readonly Dictionary<(string Kind, int Gen, int Id), string> descriptions =
        Mon.Rows("descriptions").ToDictionary(
            row => (row[0], int.Parse(row[1]), int.Parse(row[2])),
            row => string.Join(",", row.Skip(3)));

    void Describe(FrameworkElement target, Member member, bool ability)
    {
        int id = ability ? member.Ability : member.Item;
        if (id == 0)
            return;
        string name = ability ? member.AbilityName : member.ItemName;
        var key = (ability ? "ability" : "item", gen7 ? 7 : 6, id);
        var description = descriptions.GetValueOrDefault(key, "Description unavailable for this generation.");
        var content = new StackPanel { MaxWidth = 245 };
        content.Children.Add(T(name, 13, ability ? Blue : Gold, true));
        var body = T(description, 12);
        body.TextWrapping = TextWrapping.Wrap;
        body.Margin = new Thickness(0, 4, 0, 0);
        content.Children.Add(body);
        target.ToolTip = new ToolTip
        {
            Content = content,
            Background = B(Surface),
            BorderBrush = B("#454556"),
            Padding = new Thickness(10)
        };
        ToolTipService.SetInitialShowDelay(target, 200);
        ToolTipService.SetShowDuration(target, 30000);
    }

    Grid PartyPortrait(Member member)
    {
        var portrait = new Grid();
        var sprite = IconFor(member);
        sprite.Width = double.NaN;
        portrait.Children.Add(sprite);
        if (member.Egg || member.Item == 0)
            return portrait;

        const int badgeSize = 11;
        portrait.Height = sprite.Height;
        sprite.Height = double.NaN;
        portrait.SizeChanged += (_, args) =>
        {
            sprite.Margin = args.NewSize.Width < 36
                ? new Thickness(0, badgeSize, 0, 0)
                : new Thickness(badgeSize, 0, 0, 0);
        };
        var icon = ItemIcon(member.Item);
        FrameworkElement badge = icon == null
            ? T("◆", 9, "#FFDB87")
            : new Image { Source = icon, Width = badgeSize, Height = badgeSize, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(badge, BitmapScalingMode.HighQuality);
        badge.HorizontalAlignment = HorizontalAlignment.Left;
        badge.VerticalAlignment = VerticalAlignment.Top;
        Describe(badge, member, false);
        portrait.Children.Add(badge);
        return portrait;
    }

    static ImageSource Initials(Member member)
    {
        var text = new FormattedText(member.Egg ? "Egg" : Get(member).Name[..3], CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 14, Brushes.White, 1);
        var group = new DrawingGroup();
        using (var dc = group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 40, 30));
            dc.DrawText(text, new Point((40 - text.Width) / 2, 5));
        }
        return new DrawingImage(group);
    }
    static Border Badge(int t)
    {
        var label = T(Mon.Labels[t].ToUpperInvariant(), 9, "#FFFFFF", true);
        var b = Box(label, "#" + colors[t], 0, 3);
        b.Padding = new Thickness(4, 1, 4, 1);
        b.Margin = new Thickness(0, 1, 3, 1);
        return b;
    }
    static Border? StatusBadge(Member member)
    {
        if (member.Egg)
            return null;
        var status = member.Stats?.Status ?? Ailment.None;
        if (member.Hp > 0 && status == Ailment.None)
            return null;
        var (text, color, hint) = member.Hp == 0 ? ("FNT", "#484858", "Fainted") : status switch
        {
            Ailment.Paralysis => ("PAR", "#F8CE52", "Paralyzed"),
            Ailment.Burn => ("BRN", "#FF8A68", "Burned"),
            Ailment.Sleep => ("SLP", "#B3B9DB", "Asleep"),
            Ailment.Freeze => ("FRZ", "#81E3FF", "Frozen"),
            Ailment.Toxic => ("TOX", "#D99AFF", "Badly poisoned"),
            _ => ("PSN", "#E3B0FF", "Poisoned")
        };
        var badge = Box(Center(text, member.Hp == 0 ? Ink : Bg, 9), color, 0, 3);
        badge.Child.IsHitTestVisible = false;
        badge.ToolTip = hint;
        badge.Padding = new Thickness(2, 0, 2, 0);
        return badge;
    }

    static Grid Hp(Member m)
    {
        var g = new Grid { Height = 4, Background = B("#393846"), Margin = M(3) };
        double r = (double)m.Hp / m.MaxHp;
        g.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(r, GridUnitType.Star)
        });
        g.ColumnDefinitions.Add(new()
        {
            Width = new GridLength(1 - r, GridUnitType.Star)
        });
        g.Children.Add(Box(new Grid(), r <= .2 ? "#F27387" : r <= .5 ? "#F0B762" : Green, 0, 2));
        return g;
    }

    readonly TextBlock status = T("Connecting", 11, Blue);
    readonly TextBox query = new()
    {
        Background = B("#25252F"),
        Foreground = B(Ink),
        CaretBrush = Brushes.White,
        FontSize = 12,
        Padding = new Thickness(6, 4, 6, 4),
        BorderThickness = new Thickness(0),
        ToolTip = "Search name or number · Esc returns to live"
    };
    readonly StackPanel page = new();
    readonly UniformGrid tabs = new() { Rows = 1, Columns = 4, Margin = M(4) };
    readonly ScrollViewer scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PokemonHelper", "v2-bounds.txt");
    Member? foe;
    Member? Ally => party.FirstOrDefault(p => p.Personality == picked && !p.Egg && p.Hp > 0) ?? party.FirstOrDefault(p => !p.Egg && p.Hp > 0 && (query.Text.Length > 0 || ours.Contains(p.Personality)));
    Mon? target, manual;
    uint? picked;
    int tab, move;
    bool gen7, closed, rawDamage;
    string last = "";
    public PanelWindow()
    {
        Title = "Pokémon Helper 2";
        Width = 326;
        Height = 768;
        MinWidth = 211;
        MinHeight = 290;
        WindowStyle = WindowStyle.None;
        Topmost = true;
        Background = B(Bg);
        UseLayoutRounding = true;
        FontFamily = new FontFamily("Segoe UI");
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        WindowChrome.SetWindowChrome(this, new()
        {
            CaptionHeight = 0,
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(5),
            CornerRadius = new CornerRadius(0)
        });
        var ico = Path.Combine(AppContext.BaseDirectory, "App.ico");
        if (File.Exists(ico))
            Icon = BitmapFrame.Create(new Uri(ico));
        try
        {
            var r = Rect.Parse(File.ReadAllText(path));
            if (r.Width >= MinWidth && r.Height >= MinHeight && r.Left >= SystemParameters.VirtualScreenLeft && r.Top >= SystemParameters.VirtualScreenTop &&
               r.Right <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth && r.Bottom <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight)
            {
                Left = r.Left;
                Top = r.Top;
                Width = r.Width;
                Height = r.Height;
            }
        }
        catch (Exception e) when (e is IOException or FormatException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { }
        Closed += (_, _) =>
        {
            closed = true;
            ApplyUpdate();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, RestoreBounds.ToString(CultureInfo.InvariantCulture));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        };
        var root = new DockPanel { Margin = new Thickness(9, 7, 9, 7) };
        Content = root;
        var head = new StackPanel();
        DockPanel.SetDock(head, Dock.Top);
        root.Children.Add(head);
        var handle = new DockPanel { Cursor = Cursors.SizeAll, Background = Brushes.Transparent };
        handle.Children.Add(new Image { Source = Icon, Width = 23, Height = 23, Margin = new Thickness(0, 0, 7, 0) });
        handle.Children.Add(T("Pokémon Helper  /  2.9.3", 13, Ink, true));
        handle.ToolTip = "Drag to move";
        handle.MouseLeftButtonDown += (_, _) => DragMove();
        var close = Button("×", Close);
        close.Width = 26;
        var header = Line(handle, close);
        Border animation = null!;
        animation = Button("GIF", () =>
        {
            if (!Sprites.Toggle())
            {
                MessageBox.Show("Unable to save the animation setting.");
                return;
            }
            UpdateAnimationButton();
            Render();
        });
        animation.Width = 36;
        void UpdateAnimationButton()
        {
            animation.Background = B(Sprites.Animated ? "#534487" : "#25252F");
            animation.ToolTip = Sprites.Animated ? "Pause animations" : "Play animations";
        }

        UpdateAnimationButton();
        DockPanel.SetDock(animation, Dock.Right);
        header.Children.Insert(1, animation);
        var updates = Button("\uE896", async () => await CheckUpdate());
        var glyph = (TextBlock)updates.Child;
        glyph.FontFamily = new FontFamily("Segoe MDL2 Assets");
        glyph.FontSize = 12;
        glyph.Foreground = B(Blue);
        updates.Width = 24;
        updates.ToolTip = "Check for updates";
        System.Windows.Automation.AutomationProperties.SetName(updates, "Check for updates");
        DockPanel.SetDock(updates, Dock.Right);
        header.Children.Insert(1, updates);
        var compactButton = Button("↕", () => { compactMode = !compactMode; Render(); });
        compactButton.Width = 22;
        compactButton.ToolTip = "Toggle compact mode";
        DockPanel.SetDock(compactButton, Dock.Right);
        header.Children.Insert(1, compactButton);
        head.Children.Add(header);
        status.Margin = M(3);
        head.Children.Add(status);
        var placeholder = T("Search name or #", 11, Muted);
        placeholder.Margin = new Thickness(8, 0, 0, 0);
        placeholder.IsHitTestVisible = false;
        var field = new Grid();
        field.Children.Add(query);
        field.Children.Add(placeholder);
        var live = Button("Live", () => query.Clear());
        live.Width = 47;
        head.Children.Add(Line(field, live));
        head.Children.Add(tabs);
        scroll.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/PokemonHelper;component/ScrollBar.xaml", UriKind.Relative)
        });
        scroll.Content = page;
        root.Children.Add(scroll);
        query.TextChanged += (_, _) =>
        {
            placeholder.Visibility = query.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
            manual = null;
            Choose(query.Text.Length == 0 ? 0 : 2);
        };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) query.Clear(); };
        Loaded += async (_, _) => await Loop();
        Render();
    }
    string connection = "Connecting to Azahar…";
    async Task Loop()
    {
        using var reader = new Reader();
        while (!closed)
        {
            try
            {
                var result = await reader.Poll();
                if (closed)
                    return;
                party = reader.Party.ToArray();
                versionGroup = reader.VersionGroup;
                gen7 = reader.Gen7;
                conditions = reader.Conditions;
                enemyTeam = reader.EnemyTeam.ToArray();
                // While the client and server are swapping slots, retain only
                // the last confirmed allied positions. No stale foe or bench.
                var field = reader.BetweenReads && automatic
                    ? new Reader.Lineup(format, ours.ToArray(), []) : reader.Field;
                SyncField(reader.Opponents.ToArray(), reader.Opponent, result.Id, field);
                connection = result.Status;
                ReadLog(reader, result.Id);
            }
            catch (Exception e) when (e is OperationCanceledException or System.Net.Sockets.SocketException or InvalidDataException)
            {
                party = [];
                enemyTeam = [];
                conditions = default;
                SyncField([], null, 0);
                connection = e is InvalidDataException ? "Invalid RPC response" : "Offline · Check Azahar RPC";
            }
            static string Key(Member? m) => m == null ? "-" : m + string.Join(',', m.Moves);
            string key = connection + wild + dusk + throws.Count + "|" + throws.Automatic + loggedTurn + conditions + target?.Id + Key(foe) + picked + string.Join(",", ours) + "|" + string.Join(",", theirs) + string.Join(";", party.Concat(roster).Concat(enemyTeam).Select(Key));
            if (last != key && !closed)
            {
                last = key;
                Render();
            }
            await Task.Delay(500);
        }
    }
    void Choose(int index)
    {
        tab = index;
        if (index == 3)
            scroll.ScrollToEnd();
        else
            scroll.ScrollToTop();
        Render();
    }
    static string Normalize(string s) => new(s.ToLowerInvariant().Replace('é', 'e').Where(char.IsLetterOrDigit).ToArray());
    void Note(string message)
    {
        var t = T(message, 11, Muted);
        t.TextWrapping = TextWrapping.Wrap;
        t.Margin = M(5);
        page.Children.Add(t);
    }
    void Render()
    {
        bool follow = tab == 3 && scroll.ScrollableHeight - scroll.VerticalOffset < 3;
        bars.Clear();
        page.Children.Clear();
        tabs.Children.Clear();
        bool searching = query.Text.Length > 0;
        status.Text = searching ? "Manual search · Live to resume" : connection;
        string[] names = ["Battle", "Switch", "Types", "Log"];
        for (int i = 0; i < names.Length; i++)
        {
            int n = i;
            tabs.Children.Add(Button(names[n], () => { if (n != 2) query.Clear(); Choose(n); }, i == tab));
        }
        if (updateStatus != "")
            page.Children.Add(Button(updateStatus, UpdateButton));
        if (tab == 3)
        {
            BattleLog();
            if (follow)
                scroll.ScrollToEnd();
            return;
        }
        Mon? shown = foe?.Current() ?? target;
        if (searching)
        {
            string key = Normalize(query.Text);
            var results = Mon.All.Where(m => Normalize(m.Name).Contains(key) || m.Id.ToString() == key)
                .OrderByDescending(m => Normalize(m.Name) == key || m.Id.ToString() == key).ThenByDescending(m => Normalize(m.Name).StartsWith(key)).Take(30).ToArray();
            shown = manual ?? (results.Length == 1 || results.Length > 0 && (Normalize(results[0].Name) == key || results[0].Id.ToString() == key) ? results[0] : null);
            if (shown == null)
            {
                foreach (var m in results)
                    page.Children.Add(Button(m.Name, () => { manual = m; Render(); }));
                if (results.Length == 0)
                    Note("No matching Pokémon.");
                return;
            }
        }
        var you = Ally;
        var enemy = searching ? null : foe;
        risks.Clear();
        if (!searching && roster.Length > 0)
            FieldControls();
        if (party.Length > 0)
            Strip(shown);
        if (!searching && automatic && enemy == null)
        {
            if (tab == 0 && you != null)
                Side(you, null, false);
            Note(enemyTeam.Length > 0 && enemyTeam.All(m => m.Hp == 0)
                ? "Opposing team defeated." : "Waiting for the next opponent…");
            if (tab == 0 && you != null)
                Utilities(you, null);
            return;
        }
        if (!searching && enemy != null)
        {
            if (enemyTeam.Length > 1 && (format != 2 || tab != 0) && (!compactMode || tab != 0))
                EnemyStrip();
            ConditionsBar();
            if (format > 1 && tab == 0)
            {
                var order = party.Where(p => ours.Contains(p.Personality)).Concat(ActiveOpponents()).Select(p => (Name: Get(p).Name, Speed: Speed(p, theirs.Contains(p.Personality)))).OrderBy(p => trick ? p.Speed : -p.Speed);
                Note("Equal priority · " + string.Join(" → ", order.GroupBy(x => x.Speed).Select(g => $"{string.Join(" = ", g.Select(p => p.Name))} {g.Key}")));
            }
        }
        if (tab == 2)
        {
            Types(shown);
            return;
        }
        if (tab == 1)
        {
            Switch(enemy);
            return;
        }
        if (format == 2 && you != null && enemy != null && ActiveOpponents() is { Length: > 0 } active)
            DoubleBattle(you, active);
        else
        {
            Side(you, enemy, false);
            Side(enemy, you, true);
        }
        if (enemy == null && target != null)
            Types(target);
        Utilities(you, enemy);
        if (enemy != null && !compactMode)
            Note("Hover moves for HP and crit estimates. Blue = STAB · purple = screen. Main ranges exclude crits and residuals.");
    }

    string? Knockout(Member p, Mon? shown)
    {
        if (p.Egg || p.Hp == 0 || foe == null || shown?.Id != foe.Id || query.Text.Length > 0)
            return null;
        return p.Moves.Where(id => id > 0).Select(id => Hit(p, foe, id, false)).FirstOrDefault(h => h.Chance == 1)?.Name;
    }
    uint? inspectedAlly;
    void Strip(Mon? shown)
    {
        bool hasStatus = party.Any(p => !p.Egg && (p.Hp == 0 || p.Stats?.Afflicted == true));
        var strip = new UniformGrid { Columns = 6, Rows = 1, Margin = M(3) };
        foreach (var p in party)
        {
            var score = Coverage.Best(p, shown, query.Text.Length == 0 ? foe : null, Sky);
            var risk = risks.GetValueOrDefault(p.Personality);
            var ko = Knockout(p, shown);
            bool good = score.Factor > 1 || ko != null, bad = risk?.Danger == true;
            var stack = new StackPanel();
            stack.Children.Add(PartyPortrait(p));
            if (!p.Egg)
                stack.Children.Add(TrackHp(p));
            if (StatusBadge(p) is { } statusBadge)
                stack.Children.Add(statusBadge);
            else if (hasStatus)
                stack.Children.Add(Center("", Muted, 9));
            if (shown != null || risks.Count > 0)
            {
                var caption = Center(good ? (ko != null ? "KO" : $"{score.Factor}×") + (bad ? " !" : "") : bad ? "KO!" : ours.Contains(p.Personality) ? "IN" : risk?.Unknown == true ? "?" : "–", bad ? "#FFFFFF" : ko != null ? Gold : good ? Green : Muted, 10);
                stack.Children.Add(Box(caption, bad ? "#A02643" : "#00000000", 0, 2));
            }
            var tile = Click(stack, () => { if (p.Hp > 0 && !p.Egg) { picked = p.Personality; Render(); } }, ko != null ? "#594019" : good ? "#12563D" : bad ? "#682338" : Surface, 1);
            tile.BorderBrush = B(p == Ally && (automatic || picked != null) ? Blue : ko != null ? Gold : good ? Green : bad ? Red : "#30303B");
            tile.BorderThickness = new Thickness(1);
            tile.Margin = new Thickness(1);
            if (good)
                tile.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 7, Opacity = .7, Color = ko != null ? Colors.Gold : Colors.SpringGreen };
            tile.MouseRightButtonUp += (_, e) =>
            {
                if (p.Egg)
                    return;
                if (automatic || roster.Length == 0)
                    inspectedAlly = inspectedAlly == p.Personality ? null : p.Personality;
                else if (p.Hp > 0)
                    Replace(ours, p.Personality);
                e.Handled = true;
                Render();
            };
            tile.ToolTip = p.Egg ? "Egg" : Get(p).Name + $" · {p.Hp}/{p.MaxHp} HP\n{p.ItemName} · {p.AbilityName}" + (score.Move == null ? "" : $"\n{score.Move} · {score.Factor}×");
            if (!p.Egg && (automatic || roster.Length == 0))
                tile.ToolTip += "\nRight-click to inspect";
            if (ko != null)
                tile.ToolTip += $"\n{ko} · guaranteed KO on hit";
            if (risk != null)
                tile.ToolTip += $"\n{risk.Summary}" + (automatic ? "" : "\nRight-click to mark on field");
            if (p.Hp == 0 || p.Egg)
                tile.Opacity = .45;
            strip.Children.Add(tile);
        }
        page.Children.Add(strip);
        if ((automatic || roster.Length == 0) && party.FirstOrDefault(p => p.Personality == inspectedAlly && !p.Egg) is { } teammate)
        {
            page.Children.Add(Button("Close party details", () => { inspectedAlly = null; Render(); }));
            Inspect(teammate);
        }
    }
    static Grid Row(UIElement a, UIElement b, UIElement c)
    {
        var g = new Grid { Margin = M(2) };
        foreach (double width in new[] { 42d, 36d, 22d })
            g.ColumnDefinitions.Add(new()
            {
                Width = new GridLength(width, GridUnitType.Star)
            });
        Grid.SetColumn(b, 1);
        Grid.SetColumn(c, 2);
        g.Children.Add(a);
        g.Children.Add(b);
        g.Children.Add(c);
        return g;
    }
    static Viewbox FitCell(UIElement content) => new()
    {
        Child = content,
        Stretch = Stretch.Uniform,
        StretchDirection = StretchDirection.DownOnly,
        HorizontalAlignment = content is Border ? HorizontalAlignment.Left : HorizontalAlignment.Center
    };

    static TextBlock Center(string s, string color = Muted, int size = 11)
    {
        var t = T(s, size, color, true);
        t.TextAlignment = TextAlignment.Center;
        t.ToolTip = s;
        return t;
    }
    void Side(Member? m, Member? defender, bool enemy)
    {
        string accent = enemy ? Pink : Blue;
        var card = new StackPanel();
        var panel = Box(card, Surface, format == 2 ? 4 : 8, 8);
        panel.Margin = M(4);
        page.Children.Add(panel);
        var title = T(enemy ? "OPPONENT" : "YOUR TEAM", 10, accent, true);
        if (format == 2)
            title.Text = enemy ? "OPPONENT" : "YOUR PICK";
        card.Children.Add(Line(title, T(m?.Stats is { } s ? $"Lv. {s.Level}" : "", 11, Muted)));
        if (m == null)
        {
            var hint = T(enemy ? "Waiting for a verified opponent." : party.Length > 0 ? "Waiting for the active Pokémon. Click a teammate to preview." : "Open a supported game in Azahar to read your party.", 12, Muted);
            hint.TextWrapping = TextWrapping.Wrap;
            hint.Margin = M(12);
            card.Children.Add(hint);
            return;
        }
        card.Children.Add(Portrait(m, accent, compactMode));
        card.Children.Add(MoveTable(m, defender, enemy));
        if (!compactMode && m.Stats is { Valid: true } stats)
            card.Children.Add(StatGrid(m, stats));
    }

    DockPanel Portrait(Member m, string accent, bool compact = false)
    {
        var mon = m.Current();
        var info = new StackPanel();
        var tags = new WrapPanel();
        foreach (int type in mon.Types)
            tags.Children.Add(Badge(type));
        if (StatusBadge(m) is { } badge)
        {
            badge.Margin = new Thickness(0, 1, 4, 1);
            tags.Children.Add(badge);
        }
        if (compact && accent == Pink && m.Stats is { } stats)
            tags.Children.Add(T($"Lv. {stats.Level}  ", 10, Muted));
        var name = T(mon.Name, compact ? 13 : 15, Ink, true);
        name.ToolTip = mon.Name;
        var identity = new WrapPanel();
        identity.Children.Add(name);
        var other = accent == Pink ? Ally : foe;
        if (other != null && format == 1)
            identity.Children.Add(SpeedPill(m, other, accent == Pink));
        var ability = T(m.AbilityName, 11, accent, true);
        ability.Margin = new Thickness(6, 3, 0, 0);
        Describe(ability, m, true);
        identity.Children.Add(ability);
        if (m.Nature is { } nature)
        {
            var labelNature = T(nature, 11, Muted);
            labelNature.Margin = new Thickness(6, 3, 0, 0);
            labelNature.ToolTip = $"{nature} nature";
            identity.Children.Add(labelNature);
        }
        info.Children.Add(Line(identity, T($"{m.Hp}/{m.MaxHp}", 11, Ink, true)));
        info.Children.Add(TrackHp(m));
        var heldItem = T(m.ItemName, 10, m.Item > 0 ? Gold : Muted);
        Describe(heldItem, m, false);
        tags.Children.Add(heldItem);
        info.Children.Add(tags);
        var portrait = new DockPanel { Margin = M(compact ? 0 : 3) };
        var sprite = IconFor(m, compact ? 36 : 48);
        sprite.Margin = new Thickness(0, 0, 6, 0);
        portrait.Children.Add(sprite);
        portrait.Children.Add(info);
        return portrait;
    }

    Border MoveTable(Member m, Member? defender, bool enemy, bool compact = false)
    {
        var table = new StackPanel();
        var mode = Center(rawDamage ? "DMG HP" : "DMG %", Blue, 10);
        mode.Cursor = Cursors.Hand;
        mode.ToolTip = "Click to toggle HP and percentage of max HP";
        mode.MouseLeftButtonUp += (_, _) => { rawDamage = !rawDamage; Render(); };
        string heading = !compact ? "MOVE" : enemy ? Get(m).Name : "YOUR MOVES";
        var title = T(heading, compact && enemy ? 12 : 10, compact && enemy ? Pink : Muted, true);
        title.ToolTip = heading;
        table.Children.Add(Row(title, mode, Center("KO", Muted, 10)));
        foreach (int id in m.Moves.Where(x => x > 0))
        {
            var calc = defender == null ? null : Hit(m, defender, id, enemy);
            int moveType = Damage.AttackType(m, id, Sky);
            double stab = Damage.Stab(m, id, Sky);
            var label = T(Damage.MoveName(id) + Priority(m, id, gen7) + (IsSpread(id, enemy) ? " *" : ""), 11, stab > 1 ? Blue : Ink, true);
            label.Margin = new Thickness(5, 0, 0, 0);
            var moveName = new Border { Child = label, BorderThickness = new Thickness(3, 0, 0, 0), BorderBrush = B("#" + colors[moveType]) };
            string damage = "—", ko = "—", color = Muted;
            if (calc is { High: > 0 } && defender != null)
            {
                double pct = 100d / defender.MaxHp;
                damage = rawDamage ? $"{calc.Low}–{calc.High}" : $"{calc.Low * pct:0.#}–{calc.High * pct:0.#}";
                int min = calc.MinUses, max = calc.MaxUses;
                ko = calc.Chance == 1 ? "OHKO" : calc.Chance > 0 ? $"{calc.Chance * 100:0.#}%" : min == max ? $"{min}HKO" : $"{min}–{max}×";
                color = calc.Chance > 0 ? (enemy ? "#FF889D" : calc.Chance == 1 ? Gold : Ink) : min <= 2 ? "#F7C26E" : Muted;
            }
            else if (calc != null)
                damage = calc.Detail switch
                {
                    "Status move" => "Status",
                    "Immune" => "Immune",
                    _ => "Unknown"
                };
            var range = Center(damage, calc?.Screen == null ? Ink : "#C8ACFF");
            var chance = Center(ko, color);
            range.ToolTip = null;
            chance.ToolTip = null;
            var row = compact
                ? Row(FitCell(moveName), FitCell(range), FitCell(chance))
                : Row(moveName, range, chance);
            if (compact)
                row.Margin = M(1);
            row.MinHeight = compact ? 15 : 17;
            row.ToolTip = Damage.MoveName(id) + " · " + Mon.Labels[moveType] + (stab > 1 ? $" · STAB ×{stab}" : "") +
                (calc == null ? "" : "\n" + calc.Detail) + (enemy ? "\nClick to compare switch-ins" : "");
            if (defender != null && calc is { High: > 0 })
            {
                row.Background = Brushes.Transparent;
                row.ToolTip += $"\n{Math.Max(0, defender.Hp - calc.High)}–{Math.Max(0, defender.Hp - calc.Low)} HP left" + Critical(m, defender, id, enemy);
                row.MouseEnter += (_, _) => PreviewHit(m, defender, id, enemy, true);
                row.MouseLeave += (_, _) => PreviewHit(m, defender, id, enemy, false);
            }
            if (m.Ability == 168 && moveType > 0 && id is not (165 or 237 or 311 or 363 or 449 or 546 or 718))
            {
                row.ToolTip += $"\nProtean → {Mon.Labels[moveType]}";
                if (defender != null)
                {
                    var changed = m with
                    {
                        TypeCode = moveType
                    };
                    row.ToolTip += "\nIf this Pokémon moves first, damage taken:";
                    foreach (int reply in defender.Moves.Where(x => x > 0))
                    {
                        var hit = Hit(defender, changed, reply, !enemy);
                        row.ToolTip += $"\n{hit.Name} · " + (hit.High > 0 ? $"{hit.Low}–{hit.High} HP" : hit.Detail);
                    }
                }
            }
            if (enemy)
            {
                row.Background = Brushes.Transparent;
                row.Cursor = Cursors.Hand;
                row.MouseLeftButtonUp += (_, _) =>
                {
                    if (foe?.Personality != m.Personality)
                        FocusFoe(m);
                    move = id;
                    Choose(1);
                };
            }
            table.Children.Add(row);
        }
        if (!m.Moves.Any(x => x > 0))
            table.Children.Add(T("No moves with PP", 11, Muted));
        return Box(table, "#121218", compact ? 3 : 5);
    }

    UniformGrid StatGrid(Member m, Stats stats)
    {
        var grid = new UniformGrid { Rows = 1, Columns = 6, Margin = new Thickness(0, 5, 0, 0) };
        string[] labels = ["HP", "ATK", "DEF", "SPA", "SPD", "SPE"];
        var adjusted = Damage.WeatherStats(m, stats, Sky, gen7, terrain);
        int speed = Speed(m, theirs.Contains(m.Personality));
        int attack = m.Ability == 62 && stats.Afflicted ? stats.Atk * 3 / 2 : stats.Atk;
        int defense = m.Ability == 63 && stats.Afflicted ? stats.Def * 3 / 2 : stats.Def;
        int[] values = [m.MaxHp, attack, defense, adjusted.SpA, adjusted.SpD, speed];
        int[] original = [m.MaxHp, stats.Atk, stats.Def, stats.SpA, stats.SpD, stats.Speed];
        for (int i = 0; i < 6; i++)
        {
            int stage = i == 0 ? 0 : stats.Stage(i - 1);
            var color = stage > 0 ? Green : stage < 0 ? Red : Muted;
            var cell = new StackPanel();
            cell.Children.Add(Center(labels[i], color, 9));
            cell.Children.Add(Center(values[i] > 0 ? values[i].ToString() : "—", stage == 0 ? Ink : color, 12));
            if (stage != 0)
                cell.Children.Add(Center(stage.ToString("+0;-0"), color, 10));
            if (i == 1 && stats.Status == Ailment.Burn && m.Ability != 62)
            {
                var burn = Center("½ dmg", Red, 9);
                burn.ToolTip = "Burn halves physical damage except Facade. Attack stages still apply.";
                cell.Children.Add(burn);
            }
            if (values[i] != original[i])
            {
                string effect = i == 4 ? "Sandstorm" : m.AbilityName;
                double multiplier = 1.5;
                if (i == 5)
                {
                    var sources = new List<string>();
                    if (adjusted.Speed != stats.Speed || (stats.Afflicted && m.Ability == 95))
                        sources.Add(m.AbilityName);
                    if (Damage.SpeedItemMultiplier(m) != 1)
                        sources.Add(m.ItemName);
                    double statusModifier = Damage.StatusSpeedMultiplier(m, gen7);
                    if (statusModifier < 1)
                        sources.Add("Paralysis");
                    if (Wind(theirs.Contains(m.Personality)))
                        sources.Add("Tailwind");
                    multiplier = (Wind(theirs.Contains(m.Personality)) ? 2 : 1) * (adjusted.Speed == stats.Speed ? 1 : 2) * Damage.SpeedItemMultiplier(m) * statusModifier;
                    effect = string.Join(" + ", sources);
                }
                var bonus = Center($"×{multiplier:0.###}", multiplier < 1 ? Red : Blue, 10);
                bonus.ToolTip = $"{effect} · {original[i]} → {values[i]}";
                cell.Children.Add(bonus);
            }
            grid.Children.Add(cell);
        }
        return grid;
    }

    void Switch(Member? enemy)
    {
        if (enemy == null)
        {
            Note("Switch comparisons need a live opponent.");
            return;
        }
        int[] ids = enemy.Moves.Where(x => x > 0).Distinct().ToArray();
        if (ids.Length == 0)
        {
            Note("No moves with PP.");
            return;
        }
        if (!ids.Contains(move))
            move = 0;
        page.Children.Add(T(Get(enemy).Name + "  /  Incoming damage", 13, Pink, true));
        page.Children.Add(Button("Worst hit per teammate", () => { move = 0; Render(); }, move == 0));
        var choices = new UniformGrid { Columns = 2 };
        foreach (int id in ids)
            choices.Children.Add(Button(Damage.MoveName(id), () => { move = id; Render(); }, move == id));
        page.Children.Add(choices);
        Recommend(enemy);
        var rows = new List<(Member m, Estimate e)>();
        bool unknown = false;
        foreach (var p in party.Where(p => p.Hp > 0 && !p.Egg))
        {
            var entrant = ours.Contains(p.Personality) ? p : p with
            {
                Hp = Math.Max(0, p.Hp - Entry(p))
            };
            var hits = ids.Where(id => move == 0 || move == id).Select(id => Hit(enemy, entrant, id, true)).ToArray();
            unknown |= hits.Any(h => h.High == 0 && h.Detail is not ("Status move" or "Immune"));
            rows.Add((p, hits.OrderByDescending(h => h.High).ThenByDescending(h => h.Detail == "Immune").First()));
        }
        Note("Party order · maximum damage and HP left." + (unknown ? " Some moves cannot be rated." : "") + (enemy.LiveMoves ? "" : " Using stored moves."));
        foreach (var (p, h) in rows)
        {
            var stack = new StackPanel();
            var identity = new WrapPanel();
            identity.Children.Add(T(Get(p).Name + "  ", 13, Ink, true));
            if (StatusBadge(p) is { } badge)
                identity.Children.Add(badge);
            stack.Children.Add(Line(identity, T($"{p.Hp} HP", 11, Muted)));
            int hp = p.Hp - (ours.Contains(p.Personality) ? 0 : Entry(p));
            if (hp <= 0)
                stack.Children.Add(T("Faints on entry", 11, Red, true));
            else if (hp != p.Hp || Residual(p) != 0)
                stack.Children.Add(T($"Entry {hp - p.Hp} · End turn {Residual(p):+0;-0;0} HP", 10, Muted));
            stack.Children.Add(Line(T(h.Name, 11, Pink), T(h.High > 0 ? $"{h.Low}–{h.High} damage" : h.Detail, 11, Muted)));
            if (h.High > 0)
                stack.Children.Add(Line(T($"{Math.Max(0, hp - h.High)}–{Math.Max(0, hp - h.Low)} HP left", 11, h.High >= hp ? "#FF889D" : Green, true),
                T($"{h.Chance * 100:0.#}% KO", 11, h.Chance > 0 ? "#FF889D" : Muted, true)));
            var card = Click(stack, () => { picked = p.Personality; Choose(0); }, Surface, 6);
            card.ToolTip = h.Name + "\n" + h.Detail;
            card.Margin = M(2);
            page.Children.Add(card);
        }
        Note("On hit. Includes supported abilities, weather, screens and items. HP left includes entry hazards, before end-turn effects and crits. Toxic assumes first tick.");
    }
    void Types(Mon? mon)
    {
        if (mon == null)
        {
            Note("Search by name or number, or start a battle.");
            return;
        }
        page.Children.Add(T(mon.Name, 18, Ink, true));
        var badges = new WrapPanel { Margin = M(5) };
        foreach (int t in mon.Types)
            badges.Children.Add(Badge(t));
        page.Children.Add(badges);
        foreach (var (heading, factor) in new[] { ("Weak", 4d), ("Weak", 2d), ("Neutral", 1d), ("Resists", .5), ("Resists", .25), ("Immune", 0d) })
        {
            var types = new WrapPanel();
            for (int i = 1; i <= 18; i++)
                if (mon.Factor(i) == factor)
                    types.Children.Add(Badge(i));
            if (types.Children.Count == 0)
                continue;
            var block = new StackPanel();
            block.Children.Add(T($"{heading}   {factor}×", 12, factor > 1 ? Pink : factor == 1 ? Muted : Green, true));
            block.Children.Add(types);
            var box = Box(block);
            box.Margin = M(3);
            page.Children.Add(box);
        }
    }

    static IEnumerable<TextBlock> LabelsIn(DependencyObject root)
    {
        if (root is TextBlock label)
            yield return label;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in LabelsIn(VisualTreeHelper.GetChild(root, i)))
                yield return child;
    }

    bool CheckScrollBar()
    {
        var root = (FrameworkElement)Content;
        page.Children.Add(new Border { Height = 1800 });
        root.Measure(new Size(211, 450));
        root.Arrange(new Rect(0, 0, 211, 450));
        root.UpdateLayout();
        if (scroll.Template.FindName("PART_VerticalScrollBar", scroll) is not ScrollBar bar ||
            bar.ActualWidth != 12 || bar.Track is not { Thumb: { } thumb } track ||
            thumb.Template.FindName("Grip", thumb) is not Border grip || grip.ActualWidth != 6 ||
            thumb.ActualWidth < 12 || track.ValueFromDistance(0, 10) <= 0)
            return false;
        scroll.ScrollToVerticalOffset(100);
        scroll.UpdateLayout();
        return scroll.VerticalOffset > 0 && track.Value == scroll.VerticalOffset;
    }

    bool CheckKnockout(Member sample)
    {
        var lapras = sample with
        {
            Species = 131,
            Personality = 131
        };
        var cinccino = sample with
        {
            Species = 573,
            Personality = 573
        };
        var delphox = sample with
        {
            Species = 655,
            Personality = 655
        };
        var down = lapras with
        {
            Hp = 0
        };
        var lead = party[2];
        void PollTeam(int count, params Member[] team)
        {
            using var reader = new Reader();
            reader.Party.AddRange(party);
            reader.Opponents.AddRange(team.Where(m => m.Hp > 0));
            reader.ApplyLineup([[lead], team, [], []], count, lapras.Species, true);
            enemyTeam = reader.EnemyTeam.ToArray();
            SyncField(reader.Opponents.ToArray(), reader.Opponent, lapras.Species, reader.Field);
            Observe(1);
            Choose(0);
        }
        PollTeam(1, lapras, cinccino, delphox);
        if (foe != lapras || Ally != lead)
            return false;
        PollTeam(1, down, cinccino, delphox);
        PollTeam(1, down, cinccino, delphox);
        var labels = LabelsIn(page).Select(t => t.Text).ToArray();
        if (!automatic || Ally != lead || foe != null || target != null || roster.Length != 0 || theirs.Count != 0 ||
            labels.Any(t => t is "Single" or "Lapras" or "Cinccino" or "Delphox") ||
            !labels.Contains("Waiting for the next opponent…") || !labels.Contains(Get(lead).Name))
            return false;
        PollTeam(1, cinccino, down, delphox);
        if (foe != cinccino || Ally != lead || log.Count(e => e.Kind == EventKind.Start) != 1 ||
            log.Count(e => e.Kind == EventKind.Exit && e.Name == "Lapras" && e.Text.Contains("fainted")) != 1)
            return false;
        PollTeam(2, down, cinccino, delphox);
        if (foe != cinccino || theirs.Count != 1 || roster.Length != 1 || format != 2)
            return false;
        PollTeam(1, down);
        if (foe != null || Ally != lead || !LabelsIn(page).Any(t => t.Text == "Opposing team defeated."))
            return false;
        PollTeam(1, down, lapras with
        {
            Personality = 999
        });
        if (foe != null || target != null)
            return false;
        SyncField([], null, 0);
        Observe();
        log.Clear();
        enemyTeam = [];
        SyncField([sample], sample, sample.Species, new Reader.Lineup(1, [lead.Personality], [sample.Personality]));
        return true;
    }

    public int CheckLayout(bool preview)
    {
        Member Make(int id, int hp, int[] moves, Stats stats) => new(id, 0, (uint)id, hp, hp, false, moves)
        {
            Stats = stats,
            LiveMoves = true
        };
        party = [
            Make(28,85,[163,523,317,210],new Stats(32,64,39,35,36,185, Speed:57)),
            Make(2,78,[22,75,73,74],new Stats(31,93,60,42,48,180, Speed:52)),
            Make(657,80,[496,352,145,98],new Stats(32,49,43,65,46,190, Speed:76)),
            Make(256,86,[24,64,7,339],new Stats(32,65,47,62,49,180, Speed:55)),
            Make(25,55,[85,98,39,45],new Stats(24,52,40,29,36,130, Speed:42)),
            Make(65,92,[94,347,60,105],new Stats(33,51,54,94,88,185, Speed:69))];
        var mime = Make(122, 72, [113, 115, 60, 164], new Stats(31, 39, 57, 86, 77, 67, Speed: 67));
        var machoke = Make(67, 97, [279, 282, 233, 358], new Stats(31, 75, 55, 40, 51, 120, Speed: 39));
        var third = Make(6, 98, [53, 17, 337, 108], new Stats(34, 68, 63, 84, 60, 140, Speed: 81));
        SyncField([mime, machoke, third], mime, 122);
        SetFormat(3);
        FocusFoe(third);
        if (theirs.Count != 3 || foe != third || !IsSpread(523, false) || risks.Count != 6)
            return 33;
        SyncField([mime, machoke], mime, 122);
        SetFormat(2);
        FocusFoe(machoke);
        if (foe != machoke || theirs.Count != 2 || Coverage.Best(party[5], target).Factor != 2)
            return 34;
        if (!risks.Values.Any(r => r.Danger) || Coverage.Best(party[3], target).Factor != 2)
            return 35;
        SyncField([mime, machoke, third], mime, 122, new Reader.Lineup(3, [28, 2, 657], [122, 67, 6]));
        if (format != 3 || ours.Count != 3 || !automatic)
            return 36;
        SyncField([mime, machoke], mime, 122, new Reader.Lineup(2, [28, 2], [122, 67]));
        if (format != 2 || ours.Count != 2)
            return 37;
        var doubles = new Reader.Lineup(2, [28, 2], [122, 67], 28);
        void Command(uint? id) => SyncField([mime, machoke], mime, 122, doubles with
        {
            Choosing = id
        });
        Command(28);
        if (Ally != party[0])
            return 84;
        Command(2);
        if (Ally != party[1])
            return 85;
        picked = 657;
        Command(2);
        if (Ally != party[2])
            return 86;
        Command(28);
        if (Ally != party[0])
            return 87;
        var drowzee = Make(96, 73, [29, 139, 96, 60], new Stats(26, 32, 31, 31, 61, 100, Speed: 27)) with
        {
            Ability = 15
        };
        party[3] = party[3] with
        {
            Stats = new Stats(31, 93, 43, 59, 46, 180, Speed: 66),
            Ability = 3
        };
        SyncField([drowzee], drowzee, 96, new Reader.Lineup(1, [657], [96]));
        if (Ally != party[2] || format != 1)
            return 38;
        var originalLead = party[0];
        party[0] = originalLead with
        {
            Species = 552
        };
        SyncField([], null, 0);
        if (Ally != null)
            return 53;
        picked = party[0].Personality;
        SyncField([drowzee], drowzee, 96);
        if (Ally != null || ours.Count != 0)
            return 51;
        SyncField([drowzee], drowzee, 96, new Reader.Lineup(1, [657], [96]));
        if (Ally?.Species != 657)
            return 52;
        party[0] = originalLead;
        SyncField([drowzee], drowzee, 96, new Reader.Lineup(1, [256], [96]));
        if (Ally != party[3] || Knockout(party[3], target) != "Fire Punch" || party[3].AbilityName != "Speed Boost")
            return 39;
        party[2] = party[2] with
        {
            Ability = 168,
            Stats = party[2].Stats!.Adjust([6, 6, 7, 6, 5, 6, 6])
        };
        SyncField([drowzee], drowzee, 96, new Reader.Lineup(1, [657], [96]));
        connection = "Pokémon X   ·   Auto · Single (sample)";
        party[2] = party[2] with
        {
            Item = 234
        };
        party[1] = party[1] with
        {
            Item = 288
        };
        party[3] = party[3] with
        {
            Item = 664
        };
        party[5] = party[5] with
        {
            Item = 538
        };
        conditions = new(Weather.Sun, 4, new Screens(false, false), new Screens(false, true));
        if (Hit(party[2], drowzee, 352, false).Screen != "Light Screen" ||
            Hit(drowzee, party[2], 352, true).Screen != null)
            return 54;
        manualRival = new(true, null);
        if (Hit(party[2], drowzee, 98, false).Screen != "Reflect" ||
            Hit(party[2], drowzee, 352, false).Screen != "Light Screen")
            return 55;
        conditions = conditions with
        {
            Rival = new Screens(false, false)
        };
        if (Hit(party[2], drowzee, 352, false).Screen != null)
            return 56;
        manualRival = default;
        conditions = conditions with
        {
            Player = new Screens(true, false, 3),
            Rival = new Screens(false, true, null, 2)
        };
        var sample = conditions;
        foreach (int count in new[] { 5, 4, 1, 0 })
        {
            conditions = new(count == 0 ? Weather.Clear : Weather.Sun, count,
                new Screens(count > 0, false, count > 0 ? count : null),
                new Screens(false, count > 0, null, count > 0 ? count : null));
            Render();
            var labels = LabelsIn(page).Select(t => t.Text).ToArray();
            string duration = BattleConditions.Duration(count);
            if (count > 0 && (!labels.Contains($"You   Reflect {duration}") ||
                !labels.Contains($"Foe   Light Screen {duration}") || !labels.Contains($"▸ Sun · {duration}")))
                return 72;
            if (count == 0 && (!labels.Contains("▸ Clear") || Effects(true).Reflect || Effects(false).LightScreen))
                return 73;
        }
        conditions = sample;
        if (!CheckKnockout(drowzee))
            return 82;
        enemyTeam = [drowzee, mime, machoke, third];
        Choose(0);
        if (!CheckCatch(drowzee))
            return 89;
        if (!CheckTools(drowzee))
            return 80;
        var originalParty = party.ToArray();
        foreach (int width in new[] { 211, 326 })
        {
            party = originalParty.ToArray();
            connection = "Pokémon X   ·   Auto · Single (sample)";
            enemyTeam = [drowzee, mime, machoke, third];
            SyncField([drowzee], drowzee, 96, new Reader.Lineup(1, [657], [96]));
            Width = width;
            Height = 768;
            foreach (int index in new[] { 1, 2, 0, 4, 3 })
            {
                if (index == 3)
                {
                    connection = "Pokémon X   ·   Auto · Double (sample)";
                    party[2] = party[2] with
                    {
                        Stats = party[2].Stats! with
                        {
                            Status = Ailment.Paralysis
                        }
                    };
                    party[3] = party[3] with
                    {
                        Stats = party[3].Stats! with
                        {
                            Status = Ailment.Burn
                        }
                    };
                    var burned = machoke with
                    {
                        Stats = machoke.Stats! with
                        {
                            Status = Ailment.Burn
                        }
                    };
                    enemyTeam = [mime, burned, drowzee, third];
                    SyncField([mime, burned], mime, 122, new Reader.Lineup(2, [657, 256], [122, 67]));
                    FocusFoe(burned);
                    picked = 657;
                }
                Choose(index == 4 ? 3 : index % 3);
                var root = (FrameworkElement)Content;
                root.Measure(new Size(width, 768));
                root.Arrange(new Rect(0, 0, width, 768));
                root.UpdateLayout();
                if (page.Children.Count < 3 || page.ActualWidth > width)
                    return 30;
                if (index == 3)
                {
                    // Both outgoing tables must be stacked and visible before any interaction.
                    var headers = LabelsIn(page).Where(t => t.Text == "YOUR MOVES").ToArray();
                    var rows = LabelsIn(page).Where(t => t.Text.StartsWith("Quick Attack")).ToArray();
                    if (headers.Length != 2 || rows.Length != 2 ||
                        rows[0].TranslatePoint(default, root).Y >= headers[1].TranslatePoint(default, root).Y ||
                        rows[1].TranslatePoint(default, root).Y + rows[1].ActualHeight > root.ActualHeight)
                        return 69;
                }
                if (preview && (width == 326 || index is 0 or 3 or 4))
                {
                    var bitmap = new RenderTargetBitmap(width, 768, 96, 96, PixelFormats.Pbgra32);
                    var bg = new DrawingVisual();
                    using (var dc = bg.RenderOpen())
                        dc.DrawRectangle(B(Bg), null, new Rect(0, 0, width, 768));
                    bitmap.Render(bg);
                    bitmap.Render(root);
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(bitmap));
                    using var file = File.Create(width == 326 ? $"preview-{index}.png" : $"narrow-{index}.png");
                    png.Save(file);
                }
            }
        }
        if (!CheckScrollBar())
            return 90;
        query.Text = "rotom wash";
        if (tab != 2 || page.Children.Count < 3)
            return 31;
        query.Clear();
        enemyTeam = [];
        SyncField([], null, 0);
        Choose(1);
        return page.Children.Count == 2 && page.Children[1] is TextBlock ? 0 : 32;
    }
}



