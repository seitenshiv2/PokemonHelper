using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;

namespace PokemonHelper;

record Mon(int Id, string Name, int[] Types)
{
    public static readonly string[] Labels = "- Normal Fighting Flying Poison Ground Rock Bug Ghost Steel Fire Water Grass Electric Psychic Ice Dragon Dark Fairy".Split();
    internal static IEnumerable<string[]> Rows(string file)
    {
        using var r = new StreamReader(typeof(Mon).Assembly.GetManifestResourceStream($"PokemonHelper.{file}." + (file == "items" ? "txt" : "csv"))!);
        while (r.ReadLine() is string line)
            yield return line.Split(',');
    }
    public static readonly Mon[] All = Rows("dex").Select(r => new Mon(int.Parse(r[0]),
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(System.Text.RegularExpressions.Regex.Replace(r[1], @"^(.+)-mega(-[xy])?$", "mega-$1$2").Replace('-', ' '))
        .Replace("Mr Mime", "Mr. Mime").Replace("Farfetchd", "Farfetch’d").Replace("Flabebe", "Flabébé")
        .Replace("Mime Jr", "Mime Jr.").Replace("Ho Oh", "Ho-Oh").Replace("Porygon Z", "Porygon-Z"),
        r.Skip(2).Select(int.Parse).ToArray())).ToArray();
    static readonly Dictionary<(int, int), int> Chart = Rows("chart").Skip(1)
        .ToDictionary(r => (int.Parse(r[0]), int.Parse(r[1])), r => int.Parse(r[2]));
    public double Factor(int attack) => Types.Aggregate(1d, (f, d) => f * Chart[(attack, d)] / 100);
    public override string ToString() => Name;
}

class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--check-party"))
        {
            using var reader = new Reader();
            var result = reader.Poll().GetAwaiter().GetResult();
            Console.WriteLine($"{result.Status} · opponent {result.Id}");
            Console.WriteLine(reader.Conditions);
            if (reader.Field is { } lineup && !reader.Gen7)
            {
                var clock = new Reader.TurnClock();
                var live = reader.Party.Concat(reader.Opponents).Where(m => lineup.Allies.Contains(m.Personality) || lineup.Enemies.Contains(m.Personality));
                Console.WriteLine($"Turn {clock.Update(live, reader.EnemyTeam.Count == 1)}");
            }
            if (reader.Field?.Wild is bool wild && reader.Opponent is { } target)
                Console.WriteLine($"{(wild ? "Wild" : "Trainer")} · {target.Current().Name} · {target.Hp}/{target.MaxHp} · {target.Stats?.Status}");
            if (reader.Field is { Wild: true } encounter)
                Console.WriteLine($"Dusk Ball: {encounter.Dusk.Label} · boost {encounter.Dusk.Boost?.ToString() ?? "unknown"}");
            if (reader.Field?.BallsLeft is int balls)
                Console.WriteLine($"Balls remaining: {balls}");
            if (reader.Field?.Choosing is uint choosing)
                Console.WriteLine("Choosing: " + reader.Party.First(p => p.Personality == choosing).Current().Name);
            if (reader.Field != null)
                foreach (var m in reader.Party.Concat(reader.Opponents).Where(m => reader.Field.Allies.Contains(m.Personality) || reader.Field.Enemies.Contains(m.Personality)))
                    Console.WriteLine($"On field: {m.Current().Name} · {m.AbilityName} · {string.Join("/", m.Current().Types.Select(t => Mon.Labels[t]))} · types {m.TypeCode:X} · stages {m.Stats?.StageCode:X}");
            foreach (var enemy in reader.Opponents)
                Console.WriteLine($"Opponent {Mon.All.First(m => m.Id == enemy.Id).Name} {enemy.Hp}/{enemy.MaxHp} HP · {string.Join(',', enemy.Moves)}");
            foreach (var member in reader.Party)
                Console.WriteLine(member.Egg ? "Egg" : $"{Mon.All.First(m => m.Id == member.Id).Name} {member.Hp}/{member.MaxHp} HP · {member.ItemName} · {member.Stats?.Status}");
            return reader.Party.Count > 0 ? 0 : 1;
        }
        if (args.Contains("--test"))
            return Tests.Run().GetAwaiter().GetResult();
        if (args.Contains("--layout-test"))
            return new PanelWindow().CheckLayout(args.Contains("--preview"));
        return new Application().Run(new PanelWindow());
    }
}


