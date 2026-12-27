using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PokemonHelper;

internal static class Coverage
{
    static readonly Dictionary<int, (string Name, int Type)> attacks = Mon.Rows("attacks")
        .ToDictionary(r => int.Parse(r[0]), r => (CultureInfo.InvariantCulture.TextInfo.ToTitleCase(r[1].Replace('-', ' ')), int.Parse(r[2])));

    public static (double Factor, string? Move) Best(Reader.Member member, Mon? target, Reader.Member? opponent = null, Weather sky = Weather.Clear)
    {
        if (target == null || member.Egg || member.Hp == 0)
            return default;
        (double Factor, string? Move) best = default;
        foreach (int id in member.Moves)
        {
            if (!attacks.TryGetValue(id, out var move))
                continue;
            double factor = Damage.Effectiveness(member, target, opponent?.Ability ?? 0, id, opponent == null ? Weather.Clear : sky, opponent?.Equipped ?? 0);
            if (best.Move == null || factor > best.Factor)
                best = (factor, move.Name);
        }
        return best;
    }
}

partial class PanelWindow
{
    readonly StackPanel partyPanel = new();
    Reader.Member[] party = [];

    static readonly Lazy<BitmapSource> sheet = new(() =>
    {
        using var stream = System.IO.File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "party.png"));
        var image = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        image.Freeze();
        return image;
    });

    // Pokémon Showdown's party icons are indexed in rows of twelve.
    static BitmapSource Sprite(Reader.Member member)
    {
        int index = member.Egg ? 1033 : member.Id switch
        {
            10068 => 1367, // Mega Gallade
            10073 => 1325, // Mega Pidgeot
            10004 => 1075,
            10005 => 1076,
            10006 => 1086,
            10008 => 1082,
            10009 => 1084,
            10010 => 1081,
            10011 => 1080,
            10012 => 1083,
            10017 => 1089,
            10018 => 1104,
            10086 => 1150,
            10091 => 1151,
            10092 => 1152,
            >= 10100 and <= 10115 => 1153 + member.Id - 10100,
            >= 10123 and <= 10125 => 1172 + member.Id - 10123,
            >= 10155 and <= 10157 => 1193 + member.Id - 10155,
            _ => member.Species
        };
        return new CroppedBitmap(sheet.Value, new Int32Rect(index % 12 * 40, index / 12 * 30, 40, 30));
    }

}

