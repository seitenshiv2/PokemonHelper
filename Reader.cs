using System.IO;
using System.Net;
using System.Net.Sockets;
using static System.BitConverter;

namespace PokemonHelper;

internal sealed partial class Reader : IDisposable
{
    readonly UdpClient socket = new();
    uint sequence = (uint)Random.Shared.Next();
    public Reader(int port = 45987) => socket.Connect(IPAddress.Loopback, port);
    public void Dispose() => socket.Dispose();

    enum Request : uint
    {
        Read = 1, Processes = 3, Target = 4
    }

    async Task<byte[]> Call(Request kind, uint a, uint b)
    {
        using var timeout = new CancellationTokenSource(600);
        var packet = new byte[24];
        uint[] fields = [2, ++sequence, (uint)kind, 8, a, b];
        Buffer.BlockCopy(fields, 0, packet, 0, 24);
        await socket.SendAsync(packet, timeout.Token);
        while (true)
        {
            var r = (await socket.ReceiveAsync(timeout.Token)).Buffer;
            if (r.Length < 16 || ToUInt32(r, 4) != sequence)
                continue;
            if (r.Length > 16 + 32768 || ToUInt32(r) != 2 || ToUInt32(r, 8) != (uint)kind || ToUInt32(r, 12) != r.Length - 16)
                throw new InvalidDataException();
            return r[16..];
        }
    }

    async Task<byte[]> Read(uint address, uint length)
    {
        if (!Pointer(address) || length is 0 or > 32768 || address + length > 0x40000000)
            throw new InvalidDataException("Invalid guest memory range.");
        var data = await Call(Request.Read, address, length);
        return data.Length == length ? data : throw new InvalidDataException();
    }

    static bool Pointer(uint p) => p is >= 0x100000 and < 0x40000000;
    async Task<uint> Follow(uint address, params uint[] offsets)
    {
        uint p = ToUInt32(await Read(address, 4));
        foreach (var offset in offsets)
        {
            if (!Pointer(p))
                return 0;
            p = ToUInt32(await Read(p + offset, 4));
        }
        return p;
    }

    // pokebot-3ds: running_proc, module_base and BattleMainProc vtable.
    async Task<string?> BattleCheck()
    {
        uint proc = await Follow(0x005E9E90, 0x14, 0x10, 0x0C);
        uint module = await Follow(0x005D0E88, 0x88);
        if (!Pointer(proc) || !Pointer(module))
            return "Waiting for X/Y game data";
        uint vtable = await Follow(proc);
        var seen = new HashSet<uint>();
        while (Pointer(module) && seen.Count < 64 && seen.Add(module))
        {
            var entry = await Read(module + 0x84, 8);
            uint name = ToUInt32(entry);
            if (!Pointer(name))
                break;
            var label = await Read(name, 10);
            if (label.AsSpan().SequenceEqual("DllBattle\0"u8))
            {
                // The screen lookup has its own instruction signature.
                battleModule = module;
                return vtable == module + 0xDADAC ? null : "Waiting for battle process";
            }
            module = ToUInt32(entry, 4);
        }
        return module == 0 ? "Waiting for battle" : "Unrecognized game layout";
    }

    internal bool BetweenReads
    {
        get; private set;
    }
    public int VersionGroup { get; private set; } = 15;
    public async Task<(int Id, string Status)> Poll()
    {
        BetweenReads = false;
        Party.Clear();
        battleModule = 0;
        Conditions = default;
        EnemyTeam.Clear();
        Field = null;
        Opponents.Clear();
        Opponent = null;
        var list = await Call(Request.Processes, 0, 128);
        if (list.Length < 4 || ToUInt32(list) > 128 || 4L + 20L * ToUInt32(list) != list.Length)
            throw new InvalidDataException();
        for (int i = 4; i < list.Length; i += 20)
        {
            if (!Games.TryGetValue(ToUInt64(list, i + 4), out var game))
                continue;
            VersionGroup = game.Name switch
            {
                "X" or "Y" => 15,
                "Omega Ruby" or "Alpha Sapphire" => 16,
                "Sun" or "Moon" => 17,
                _ => 18
            };
            uint pid = ToUInt32(list, i);
            var target = await Call(Request.Target, 0, 0);
            if (target.Length != 4)
                throw new InvalidDataException();
            // Select the RPC read context only. Never change game memory.
            if (ToUInt32(target) != pid)
            {
                var acknowledgement = await Call(Request.Target, 1, pid);
                if (acknowledgement.Length != 0)
                    throw new InvalidDataException();
                var selected = await Call(Request.Target, 0, 0);
                if (selected.Length != 4 || ToUInt32(selected) != pid)
                    throw new InvalidDataException("RPC target changed.");
            }
            bool hasMenuOrder = await ReadParty(game);
            bool verified = false;
            if (game.Active == 0x084208C8)
            {
                var status = await BattleCheck();
                if (status == "Waiting for battle")
                    return (0, status);
                verified = status == null;
            }
            // PKLab active_foe is a plaintext species number, not a PK6.
            int id = ToUInt16(await Read(game.Active, 2));
            if (id > game.Max || (id == 0 && !verified))
                return (0, game.Name + " · Waiting for battle");
            var match = await MatchBattle(game, id, hasMenuOrder);
            if (match == null && !verified && Field == null)
            {
                Opponents.Clear();
                return (0, game.Name + " · No confirmed opponent");
            }
            if (ToUInt16(await Read(game.Active, 2)) != id)
            {
                Field = null;
                Opponents.Clear();
                Opponent = null;
                BetweenReads = true;
                return (0, "Switching…");
            }
            if (Field is { Enemies.Length: 0 })
                return (0, game.Name + (EnemyTeam.Any(m => m.Hp > 0) ? " · Waiting for the next opponent" : " · Opposing team defeated"));
            if (Field == null && verified && match == null)
            {
                BetweenReads = true;
                Opponents.Clear();
                Opponent = null;
                return (0, game.Name + " · Updating field…");
            }
            if (Field != null && Opponent != null)
                return (Opponent.Id, game.Name + " · Auto · " + new[] { "", "Single", "Double", "Triple" }[Field.Count]);
            return (match ?? id, game.Name + " · Live");
        }
        return (0, "Waiting for a Gen 6 or 7 game");
    }
}
