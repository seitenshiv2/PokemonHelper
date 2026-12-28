using static System.BitConverter;

namespace PokemonHelper;

internal sealed partial class Reader
{
    // PKLab azahar_reader.GAMES. The active marker identifies the
    // on-field species even when other team members still have HP.
    record Game(string Name, uint Active, uint Party, int Max);
    static readonly Dictionary<ulong, Game> Games = new()
    {
        [0x0004000000055D00] = new("X", 0x084208C8, 0x08CE1CE8, 721),
        [0x0004000000055E00] = new("Y", 0x084208C8, 0x08CE1CE8, 721),
        [0x000400000011C400] = new("Omega Ruby", 0x08432D80, 0x08CF727C, 721),
        [0x000400000011C500] = new("Alpha Sapphire", 0x08432D80, 0x08CF727C, 721),
        [0x0004000000164800] = new("Sun", 0x34156920, 0x34195E10, 802),
        [0x0004000000175E00] = new("Moon", 0x34156920, 0x34195E10, 802),
        [0x00040000001B5000] = new("Ultra Sun", 0x33F40D70, 0x33F7FA44, 807),
        [0x00040000001B5100] = new("Ultra Moon", 0x33F40D70, 0x33F7FA44, 807)
    };
    internal record Member(int Species, int Form, uint Personality, int MaxHp, int Hp, bool Egg, int[] Moves)
    {
        public int? FieldTurns
        {
            get; init;
        }
        public int? ClientTurns
        {
            get; init;
        }
        public bool Confused
        {
            get; init;
        }
        public uint IV
        {
            get; init;
        }
        public string EV { get; init; } = "";
        public uint PP
        {
            get; init;
        }
        public int Points(int slot) => (int)(PP >> (8 * slot)) & 255;
        public int HiddenType => 2 + Enumerable.Range(0, 6).Sum(i => (int)((IV >> (i * 5)) & 1) << i) * 15 / 63;
        public int Id => FormId(Species, Form);
        public string? Nature
        {
            get; init;
        }
        public Stats? Stats
        {
            get; init;
        }
        public bool LiveMoves
        {
            get; init;
        }
        public int Ability
        {
            get; init;
        }
        public int Item
        {
            get; init;
        }
        public int Equipped => Ability == 103 ? 0 : Item;
        public string ItemName => Item == 0 ? "No item" : Item < Items.Length ? Items[Item] : $"Item #{Item}";
        public int TypeCode
        {
            get; init;
        }
        public Mon Current()
        {
            var mon = Mon.All.First(p => p.Id == Id);
            if (TypeCode == 0)
                return mon;
            var types = new[] { TypeCode & 255, (TypeCode >> 8) & 255, TypeCode >> 16 };
            return mon with
            {
                Types = types.Where(t => t is >= 1 and <= 18).Distinct().ToArray()
            };
        }
        public string AbilityName => Abilities.GetValueOrDefault(Ability, "");
    }
    static readonly string[] Natures =
    [
        "Hardy", "Lonely", "Brave", "Adamant", "Naughty",
        "Bold", "Docile", "Relaxed", "Impish", "Lax",
        "Timid", "Hasty", "Serious", "Jolly", "Naive",
        "Modest", "Mild", "Quiet", "Bashful", "Rash",
        "Calm", "Gentle", "Sassy", "Careful", "Quirky"
    ];
    static readonly Dictionary<int, string> Abilities = Mon.Rows("abilities").ToDictionary(r => int.Parse(r[0]), r => r[1]);
    static readonly string[] Items = Mon.Rows("items").Select(r => string.Join(",", r)).ToArray();
    internal record Lineup(int Count, uint[] Allies, uint[] Enemies, uint? Choosing = null, bool? Wild = null, int? BallsLeft = null, DuskConditions Dusk = default);
    internal Lineup? Field
    {
        get; private set;
    }
    internal Member? Opponent
    {
        get; private set;
    }
    internal List<Member> Opponents { get; } = new();
    internal bool Gen7
    {
        get; private set;
    }
    internal List<Member> Party { get; } = new();
    static readonly string[] Orders = ("ABCD ABDC ACBD ACDB ADBC ADCB BACD BADC BCAD BCDA BDAC BDCA " +
        "CABD CADB CBAD CBDA CDAB CDBA DABC DACB DBAC DBCA DCAB DCBA").Split();
    const int Size = 0x158 + 28, Stride = 0x1E4;
    internal static Ailment StoredStatus(byte flags) => flags switch
    {
        0 => Ailment.None,
        <= 7 => Ailment.Sleep,
        8 => Ailment.Poison,
        16 => Ailment.Burn,
        32 => Ailment.Freeze,
        64 => Ailment.Paralysis,
        128 => Ailment.Toxic,
        _ => Ailment.None
    };

    // PKLab _battle_status: the five major conditions have separate entries.
    internal static Ailment BattleStatus(ReadOnlySpan<byte> record, bool gen7, Ailment stored)
    {
        int start = gen7 ? 0x28 : 0x20;
        int stride = gen7 ? 8 : 4;
        ReadOnlySpan<Ailment> kinds = [Ailment.Paralysis, Ailment.Sleep, Ailment.Freeze, Ailment.Burn, Ailment.Poison];
        for (int i = 0; i < kinds.Length; i++)
        {
            if ((record[start + i * stride] & 7) == 0)
                continue;
            return kinds[i] == Ailment.Poison && stored == Ailment.Toxic ? Ailment.Toxic : kinds[i];
        }
        return Ailment.None;
    }

    static Member? Decode(ReadOnlySpan<byte> record)
    {
        if (record.IndexOfAnyExcept((byte)0) < 0)
            return null;
        uint ec = ToUInt32(record);
        // PK6 and PK7 store block A in one of four positions.
        int shuffle = (int)((ec >> 13) & 31) % 24;
        int start = 8 + 56 * Orders[shuffle].IndexOf('A');
        int blockB = 8 + 56 * Orders[shuffle].IndexOf('B');
        Span<byte> data = stackalloc byte[Size];
        int sum = 0;
        for (int section = 0; section < 2; section++)
        {
            uint state = ec;
            for (int i = section == 0 ? 8 : 0x158; i < (section == 0 ? 232 : Size); i += 2)
            {
                state = unchecked(state * 0x41C64E6D + 0x6073);
                ushort word = (ushort)(ToUInt16(record[i..]) ^ (state >> 16));
                TryWriteBytes(data[i..], word);
                if (section == 0)
                    sum += word;
            }
        }
        int hp = ToUInt16(data[0x162..]);
        if ((ushort)sum != ToUInt16(record[6..]) || data[0x15C] is < 1 or > 100 ||
            hp is < 1 or > 999 || ToUInt16(data[0x160..]) > hp)
            return null;
        int[] moves = new int[4];
        for (int i = 0; i < 4; i++)
            if (data[blockB + 34 + i] > 0)
                moves[i] = ToUInt16(data[(blockB + 26 + 2 * i)..]);
        int blockC = 8 + 56 * Orders[shuffle].IndexOf('C');
        int blockD = 8 + 56 * Orders[shuffle].IndexOf('D');
        int friendship = data[blockC + 27] == 0 ? data[blockD + 26] : data[blockC + 42];
        return new(ToUInt16(data[start..]), data[start + 21] >> 3, ToUInt32(data[(start + 16)..]), hp,
            ToUInt16(data[0x160..]), (data[blockB + 55] & 0x40) != 0, moves)
        {
            IV = ToUInt32(data[(blockB + 52)..]),
            EV = string.Join(" / ", data.Slice(start + 22, 6).ToArray()),
            PP = ToUInt32(data[(blockB + 34)..]),
            Ability = data[start + 12],
            Nature = data[start + 20] < Natures.Length ? Natures[data[start + 20]] : null,
            Item = ToUInt16(data[(start + 2)..]),
            Stats = new Stats(data[0x15C], ToUInt16(data[0x164..]), ToUInt16(data[0x166..]),
                ToUInt16(data[0x16A..]), ToUInt16(data[0x16C..]), friendship, StoredStatus(data[0x158]), ToUInt16(data[0x168..]))
        };
    }

    // X 1.0: GameManager -> DataManager -> savedata::PokemonTeam.
    // The team header precedes PKLab's first core by 0x8C bytes. Confirm every
    // PokemonParam::core pointer before trusting this layout on any title.
    internal const int TeamHeader = 0x8C;
    internal static int[]? MenuOrder(ReadOnlySpan<byte> data, uint firstCore)
    {
        int count = data[24];
        if (count is < 1 or > 6)
            return null;
        var slots = new int[count];
        int used = 0;
        for (int index = 0; index < count; index++)
        {
            uint address = ToUInt32(data[(4 * index)..]);
            uint offset = address - (firstCore - TeamHeader);
            if (offset < 28 || offset > data.Length - 8 || offset % 4 != 0)
                return null;
            uint delta = ToUInt32(data[((int)offset + 4)..]) - firstCore;
            if (delta % Stride != 0 || delta / Stride >= 6)
                return null;
            int slot = (int)(delta / Stride);
            if ((used & (1 << slot)) != 0)
                return null;
            used |= 1 << slot;
            slots[index] = slot;
        }
        return slots;
    }

    async Task<bool> ReadParty(Game game)
    {
        Gen7 = game.Max > 721;
        var data = await Read(game.Party - TeamHeader, TeamHeader + 5 * Stride + Size);
        var order = MenuOrder(data, game.Party);
        foreach (int slot in order ?? [0, 1, 2, 3, 4, 5])
        {
            var member = Decode(data.AsSpan(TeamHeader + slot * Stride, Size));
            if (member == null || member.Species < 1 || member.Species > game.Max)
                break;
            Party.Add(member);
        }
        return order != null;
    }
    static int[]? BattleMoves(ReadOnlySpan<byte> data)
    {
        var moves = new int[4];
        for (int i = 0; i < 4; i++)
        {
            int offset = i * 14, id = ToUInt16(data[offset..]), pp = data[offset + 2], max = data[offset + 3];
            if (id > 728 || id != ToUInt16(data[(offset + 6)..]) || pp > max || max > 64 ||
               (id == 0) != (max == 0) || (i == 0 && id == 0))
                return null;
            if (pp > 0)
                moves[i] = id;
        }
        return moves;
    }
    async Task<int?> MatchBattle(Game game, int species, bool hasMenuOrder)
    {
        if (Party.Count == 0)
            return null;
        uint low = game.Max == 721 ? 0x081F0000u : 0x30000000u;
        int length = game.Max == 721 ? 0x30000 : 0x20000;
        var window = new byte[length];
        for (int offset = 0; offset < length; offset += 32768)
            (await Read(low + (uint)offset, 32768)).CopyTo(window, offset);
        var forms = new HashSet<int>();
        var opponents = new Dictionary<uint, Member>();
        var byAddress = new Dictionary<uint, Member>();
        for (int i = 0; i <= length - 18; i += 4)
        {
            int candidate = ToUInt16(window, i + 12);
            if (ToUInt32(window, i + 4) != 0 || candidate == 0 || candidate > game.Max)
                continue;
            uint holder = ToUInt32(window, i);
            int max = ToUInt16(window, i + 14), current = ToUInt16(window, i + 16);
            if (holder is < 0x08000000 or >= 0x40000000 || max is < 1 or > 999 || current > max)
                continue;
            uint ptr = await Follow(holder + 4);
            if (ptr is < 0x08000000 or >= 0x40000000)
                continue;
            var foe = Decode(await Read(ptr, Size));
            if (foe?.Species != candidate || foe.MaxHp != max)
                continue;
            int stages = i + (Gen7 ? 0x1EA : 0x104);
            if (stages + 7 <= window.Length && foe.Stats is Stats stats)
            {
                var status = BattleStatus(window.AsSpan(i), Gen7, stats.Status);
                var currentStats = stats with
                {
                    Status = status
                };
                foe = foe with
                {
                    // Gen6 Studio battle::Pokemon::status_condition[kConfusion].
                    Confused = !Gen7 && ToUInt32(window, i + 0x1C + 6 * 4) != 0,
                    Stats = currentStats.Adjust(window.AsSpan(stages, 7))
                };
            }
            int slot = Party.FindIndex(m => m.Personality == foe.Personality);
            int moveOffset = i + (Gen7 ? 0x1FC : 0x116);
            var moveData = moveOffset + 56 <= window.Length
                ? window[moveOffset..(moveOffset + 56)]
                : await Read(low + (uint)moveOffset, 56);
            var moves = BattleMoves(moveData);
            foe = foe with
            {
                // Gen6 Studio battle/native/pokemon.h: four 14-byte move slots,
                // then ten bytes from ability through padding, then u16 turn_count.
                FieldTurns = !Gen7 && moves != null && moveOffset + 68 <= window.Length
                    ? ToUInt16(window, moveOffset + 66) : null,
                Hp = current,
                Moves = moves ?? foe.Moves,
                PP = moves == null ? foe.PP : ToUInt32(new byte[] { moveData[2], moveData[16], moveData[30], moveData[44] }),
                LiveMoves = moves != null
            };
            if (!Gen7 && i + 20 <= length && ToUInt16(window, i + 18) < 776)
                foe = foe with
                {
                    Item = ToUInt16(window, i + 18)
                };
            if (!Gen7 && moveOffset + 56 < length && window[moveOffset + 56] is > 0 and <= 191)
                foe = foe with
                {
                    Ability = window[moveOffset + 56]
                };
            // Gen6 Studio battle::Pokemon has three zero-based types just
            // before gender and stages. Type 18 is an empty slot.
            if (!Gen7 && stages + 7 <= length && window[i + 0x18] == foe.Stats?.Level &&
                ToUInt16(window, i + 0xF6) > 0 &&
                window[stages - 4] < 18 && window[stages - 3] <= 18 && window[stages - 2] <= 18)
                foe = foe with
                {
                    TypeCode = (window[stages - 4] + 1) | ((window[stages - 3] + 1) << 8) | ((window[stages - 2] + 1) << 16)
                };
            byAddress[low + (uint)i] = foe;
            if (slot >= 0)
            {
                Party[slot] = foe;
            }
            else if (current > 0 && !foe.Egg)
            {
                if (candidate == species)
                    forms.Add(foe.Form);
                opponents[foe.Personality] = foe;
            }
        }
        Opponents.AddRange(opponents.Values);
        var marked = Opponents.Where(m => m.Species == species).ToArray();
        if (marked.Length == 1)
            Opponent = marked[0];
        if (byAddress.Count > 0)
        {
            var mine = Party.Select(m => m.Personality).ToHashSet();
            var table = LocateTeams(window, low, byAddress, mine);
            if (!Gen7)
                Conditions = await ReadConditions(window, table?.Manager ?? WeatherManager(window, low));
            if (table != null)
            {
                var info = await Read(table.Value.Config, Gen7 ? 2u : 0x84u);
                if (info[0] <= 1 && info[1] <= 2 && (!Gen7 || info[1] < 2))
                {
                    var (_, teams, manager) = table.Value;
                    ApplyLineup(teams, info[1] + 1, species, hasMenuOrder);
                    // Gen6 Studio battle::Config starts with is_against_trainer and format.
                    int? balls = !Gen7 && info[0] == 0 ? await ReadBalls(ToUInt32(info, 0x80)) : null;
                    Field = Field! with
                    {
                        Wild = info[0] == 0,
                        BallsLeft = balls,
                        Dusk = info[0] == 0 ? await ReadDusk(game, info) : default
                    };
                    if (!Gen7 && Field is { Count: 2, Allies.Length: 2 } doubles && teams[2].Length == 0)
                    {
                        int? slot = CommandSlot(window, low, manager);
                        if (slot is int index)
                            Field = doubles with
                            {
                                Choosing = teams[0][index].Personality
                            };
                    }
                }
            }
        }
        return forms.Count switch
        {
            0 => null,
            1 => FormId(species, forms.First()),
            _ => species
        };
    }

    internal readonly record struct DuskConditions(bool? Night, bool? Cave)
    {
        public bool? Boost => Night == true || Cave == true ? true :
            Night == false && Cave == false ? false : null;
        public string Label => (Night switch
        {
            true => "Night",
            false => "Day",
            _ => "Time uncertain"
        }) +
            (Cave switch
            {
                true => " · Cave",
                false => "",
                _ => " · Cave unknown"
            });
    }

    // Azahar memory.h and kernel/shared_page.{h,cpp}. The writer alternates
    // slots, then increments the counter. Each sample covers up to one hour.
    internal static bool? NightFromClock(ReadOnlySpan<byte> page, bool seven, bool moon)
    {
        if (page.Length < 0x48 || ToUInt32(page) == 0)
            return null;
        int slot = (ToUInt32(page) & 1) == 1 ? 0x40 : 0x20;
        ulong ms = ToUInt64(page[slot..]);
        if (ms is < 3155673600000UL or >= 6311433600000UL)
            return null;
        bool Night(ulong time)
        {
            int hour = (int)(time / 3600000 % 24);
            if (moon)
                hour = (hour + 12) % 24;
            return seven ? hour >= 18 || hour < 6 : hour >= 21 || hour < 4;
        }
        return Night(ms) == Night(ms + 3599999) ? Night(ms) : null;
    }

    // Gen6 Studio battle::Config.background and constant/background.h.
    // Unknown scenery is not evidence of daylight or a cave.
    internal static bool? CaveScene(int group, byte scene) => group switch
    {
        15 when scene is 3 or 17 or 19 or 20 or 21 or 59 or 60 => true,
        16 when scene is 3 or 14 or 15 or 41 or 49 or 50 or 51 or 89 or 91 => true,
        15 when scene is 1 or 4 or 5 or 6 or 7 or 9 or 10 or 14 or 15 or 18 or 23 or 41 or 42 or 58 or 61 or 62 or 63 or 64 => false,
        16 when scene is 1 or 4 or 5 or 6 or 7 or 9 or 10 or 12 or 13 => false,
        _ => null
    };

    async Task<DuskConditions> ReadDusk(Game game, byte[] config)
    {
        bool? cave = Gen7 ? null : CaveScene(VersionGroup, config[8]);
        try
        {
            var page = await Read(0x1FF81000, 0x48);
            return new(NightFromClock(page, Gen7, game.Name is "Moon" or "Ultra Moon"), cave);
        }
        catch (Exception e) when (e is System.IO.InvalidDataException or OperationCanceledException or System.Net.Sockets.SocketException)
        {
            return new(null, cave);
        }
    }

    // Gen6 Studio battle::Config::item_manager, savedata::ItemManager::items.
    // Count the entire normal pocket so sorting or using the last ball is safe.
    const int PocketBytes = 400 * 4;
    async Task<int?> ReadBalls(uint manager)
    {
        if (!Pointer(manager) || manager % 4 != 0 || manager > 0x40000000 - PocketBytes - 4)
            return null;
        try
        {
            return CountBalls(await Read(manager + 4, PocketBytes));
        }
        catch (Exception e) when (e is System.IO.InvalidDataException or OperationCanceledException or System.Net.Sockets.SocketException)
        {
            return null; // Missing inventory must not interrupt battle tracking.
        }
    }

    internal static int? CountBalls(ReadOnlySpan<byte> pocket)
    {
        if (pocket.Length != PocketBytes)
            return null;
        int total = 0;
        bool populated = false;
        for (int i = 0; i < pocket.Length; i += 4)
        {
            int id = ToUInt16(pocket[i..]), quantity = ToUInt16(pocket[(i + 2)..]);
            if (id > 775 || quantity > 999 || (id == 0 && quantity != 0))
                return null;
            populated |= id != 0;
            if (id is >= 1 and <= 16 or >= 492 and <= 500 or 576)
                total += quantity;
        }
        return populated ? total : null;
    }

    internal static void MergeBattleTeam(List<Member> party, Member[] ordered, bool hasMenuOrder)
    {
        // Preserve the verified party menu order even when the lead switches.
        // Otherwise use the battle order, keeping unlisted slots such as eggs.
        int next = 0;
        for (int i = 0; i < party.Count; i++)
        {
            var match = ordered.FirstOrDefault(m => m.Personality == party[i].Personality);
            if (match != null)
                party[i] = hasMenuOrder ? match : ordered[next++];
        }
    }

    // Gen6 Studio Manager has two team blocks with matching back-pointers.
    // Weather can still be read when one of the Pokémon records is incomplete.
    const int ClientBlock = 0x88, ServerStride = 0x3a0, TeamSize = 28;
    static IEnumerable<int> Managers(byte[] data, uint low)
    {
        int end = data.Length - ServerStride - 4 - 4 * TeamSize;
        for (int i = ClientBlock; i <= end; i += 4)
        {
            int offset = i - ClientBlock;
            uint manager = low + (uint)offset;
            if (ToUInt32(data, i) == manager && ToUInt32(data, i + ServerStride) == manager &&
                Pointer(ToUInt32(data, offset + 16)))
                yield return offset;
        }
    }

    // Pokemon X doubles, verified by advancing and cancelling the second command.
    // Locate the menu by its manager and client links, never by a fixed address.
    // The battler, action slot and per-slot flag must all identify the same ally.
    internal static int? CommandSlot(byte[] data, uint low, int manager)
    {
        uint owner = low + (uint)manager;
        uint client = owner + ClientBlock;
        int? found = null;
        for (int i = 0; i <= data.Length - 0xFC; i += 4)
        {
            if (ToUInt32(data, i) != owner || ToUInt32(data, i + 8) != client ||
                ToUInt32(data, i + 0xB8) != client + 4 || ToUInt32(data, i + 0xDC) != owner)
                continue;
            uint menu = low + (uint)i;
            for (int slot = 0; slot < 2; slot++)
            {
                if (ToUInt32(data, i + 12) != ToUInt32(data, manager + ClientBlock + 4 + slot * 4) ||
                    ToUInt32(data, i + 16) != menu + 0xF4 + slot * 4 ||
                    ToUInt32(data, i + 20) != menu + 0x98 + slot)
                    continue;
                if (found != null)
                    return null;
                found = slot;
            }
        }
        return found;
    }

    internal static int? WeatherManager(byte[] data, uint low)
    {
        var candidates = Managers(data, low).Take(2).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }

    internal static (uint Config, Member[][] Teams, int Manager)? LocateTeams(byte[] data, uint low,
        Dictionary<uint, Member> records, HashSet<uint> mine)
    {
        foreach (int managerOffset in Managers(data, low))
        {
            int i = managerOffset + ClientBlock;
            uint config = ToUInt32(data, managerOffset + 16);
            var teams = new Member[4][];
            bool valid = true;
            for (int team = 0; team < 4 && valid; team++)
            {
                int start = i + 4 + TeamSize * team;
                int count = data[start + 24];
                if (count > 6 || count != data[start + ServerStride + 24] || (team < 2 && count == 0))
                {
                    valid = false;
                    break;
                }
                teams[team] = new Member[count];
                for (int pos = 0; pos < count; pos++)
                {
                    int offset = start + pos * 4;
                    if (!records.TryGetValue(ToUInt32(data, offset), out var a) ||
                       !records.TryGetValue(ToUInt32(data, offset + ServerStride), out var b) ||
                       a.Personality != b.Personality || a.Species != b.Species ||
                       (team == 0) != mine.Contains(b.Personality))
                    {
                        valid = false;
                        break;
                    }
                    teams[team][pos] = b with
                    {
                        ClientTurns = a.FieldTurns
                    };
                }
            }
            if (valid)
                return (config, teams, managerOffset);
        }
        return null;
    }

    // A counter is personal to a battler's current stint on the field. At the
    // command menu both copies agree. During animations the server runs ahead.
    internal sealed class TurnClock
    {
        Dictionary<uint, int> last = new();
        public int? Current
        {
            get; private set;
        }
        public bool Relative
        {
            get; private set;
        }
        public void Reset()
        {
            Current = null;
            Relative = false;
            last.Clear();
        }
        public int? Update(IEnumerable<Member> field, bool loneOpponent)
        {
            var next = new Dictionary<uint, int>();
            foreach (var m in field)
            {
                if (m.ClientTurns is not int n || n != m.FieldTurns || !next.TryAdd(m.Personality, n))
                    return Current;
            }
            if (next.Count < 2)
                return Current;
            int max = next.Values.Max();
            var deltas = next.Where(p => last.ContainsKey(p.Key)).Select(p => p.Value - last[p.Key]).Distinct().ToArray();
            if (Current == null)
            {
                Current = max + 1;
                Relative = max > 0 && !loneOpponent;
            }
            else if (deltas.Length == 1 && deltas[0] >= 0)
                Current += deltas[0];
            else if (deltas.Length == 0)
            {
                // All slots changed. Do not count a forced replacement as a turn.
                Current += next.Values.Min();
                Relative = true;
            }
            else if (deltas.Any(d => d < 0))
            {
                Current = max + 1;
                Relative = true;
            }
            else
                return Current;
            last = next;
            return Current;
        }
    }

    internal void ApplyLineup(Member[][] teams, int count, int species, bool hasMenuOrder)
    {
        // A team can have reserves but no active Pokémon during a knockout.
        // Discard all species-marker candidates, including same-species reserves.
        Field = GetLineup(teams, count);
        EnemyTeam.AddRange(teams[1].Concat(teams[3]).Where(m => !m.Egg));
        MergeBattleTeam(Party, teams[0], hasMenuOrder);
        Opponents.Clear();
        Opponents.AddRange(EnemyTeam.Where(m => Field.Enemies.Contains(m.Personality)));
        Opponent = Opponents.FirstOrDefault(m => m.Species == species) ?? Opponents.FirstOrDefault();
    }

    internal static Lineup GetLineup(Member[][] teams, int count)
    {
        // Team 0 is the player, 1 the opposing trainer. In a multi battle
        // teams 2 and 3 supply the respective partners. Do not promote a
        // reserve while a fainted front slot is awaiting replacement.
        uint[] Front(int side)
        {
            var second = teams[side + 2];
            var slots = second.Length > 0 && count == 2
                ? teams[side].Take(1).Concat(second.Take(1)) : teams[side].Take(count);
            return slots.Where(m => m.Hp > 0 && !m.Egg).Select(m => m.Personality).ToArray();
        }
        var allies = Front(0);
        var enemies = Front(1);
        return new(count, allies, enemies);
    }

    static int FormId(int species, int form) => (species, form) switch
    {
        (3, 1) => 10033,
        (6, 1) => 10034,
        (6, 2) => 10035,
        (9, 1) => 10036,
        (65, 1) => 10037,
        (94, 1) => 10038,
        (115, 1) => 10039,
        (127, 1) => 10040,
        (130, 1) => 10041,
        (142, 1) => 10042,
        (150, 1) => 10043,
        (150, 2) => 10044,
        (181, 1) => 10045,
        (212, 1) => 10046,
        (214, 1) => 10047,
        (229, 1) => 10048,
        (248, 1) => 10049,
        (257, 1) => 10050,
        (282, 1) => 10051,
        (303, 1) => 10052,
        (306, 1) => 10053,
        (308, 1) => 10054,
        (310, 1) => 10055,
        (354, 1) => 10056,
        (359, 1) => 10057,
        (445, 1) => 10058,
        (448, 1) => 10059,
        (460, 1) => 10060,
        (380, 1) => 10062,
        (381, 1) => 10063,
        (260, 1) => 10064,
        (254, 1) => 10065,
        (302, 1) => 10066,
        (334, 1) => 10067,
        (475, 1) => 10068,
        (531, 1) => 10069,
        (319, 1) => 10070,
        (80, 1) => 10071,
        (208, 1) => 10072,
        (18, 1) => 10073,
        (362, 1) => 10074,
        (719, 1) => 10075,
        (376, 1) => 10076,
        (384, 1) => 10079,
        (323, 1) => 10087,
        (428, 1) => 10088,
        (373, 1) => 10089,
        (15, 1) => 10090,
        (19, 1) => 10091,
        (20, 1 or 2) => 10092,
        (26, 1) => 10100,
        (27, 1) => 10101,
        (28, 1) => 10102,
        (37, 1) => 10103,
        (38, 1) => 10104,
        (50, 1) => 10105,
        (51, 1) => 10106,
        (52, 1) => 10107,
        (53, 1) => 10108,
        (74, 1) => 10109,
        (75, 1) => 10110,
        (76, 1) => 10111,
        (88, 1) => 10112,
        (89, 1) => 10113,
        (103, 1) => 10114,
        (105, 1 or 2) => 10115,
        (413, 1 or 2) => 10003 + form,
        (479, >= 1 and <= 5) => 10007 + form,
        (492, 1) => 10006,
        (555, 1) => 10017,
        (648, 1) => 10018,
        (720, 1) => 10086,
        (741, >= 1 and <= 3) => 10122 + form,
        (800, >= 1 and <= 3) => 10154 + form,
        _ => species
    };
}

