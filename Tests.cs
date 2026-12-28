using System.IO;
using System.Net;
using System.Net.Sockets;
using static System.BitConverter;

namespace PokemonHelper;

static class Tests
{
    static bool CheckUpdater()
    {
        byte[] bytes = "sample release"u8.ToArray();
        var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
        var release = new
        {
            draft = false,
            prerelease = false,
            tag_name = "v3.0.0",
            assets = new[] { new { name = "PokemonHelper.exe", state = "uploaded", size = bytes.Length, digest = "sha256:" + digest, browser_download_url = ReleaseAsset.Releases + "/download/v3.0.0/PokemonHelper.exe" } }
        };
        var json = System.Text.Json.JsonSerializer.SerializeToElement(release);
        var asset = ReleaseAsset.Parse(json, new Version(2, 9, 2));
        if (asset == null || ReleaseAsset.Parse(json, new Version(3, 0, 0, 0)) != null ||
            ReleaseAsset.Parse(System.Text.Json.JsonSerializer.SerializeToElement(release with
            {
                prerelease = true
            }), new Version(2, 9, 2)) != null)
            return false;
        var folder = Directory.CreateTempSubdirectory("HelperTests-");
        string installed = Path.Combine(folder.FullName, "original"), stage = Path.Combine(folder.FullName, "new"), backup = Path.Combine(folder.FullName, "previous");
        try
        {
            File.WriteAllText(installed, "original");
            File.WriteAllBytes(stage, new byte[bytes.Length]);
            try
            {
                asset.Install(stage, installed, backup);
                return false;
            }
            catch (InvalidDataException) { }
            if (File.ReadAllText(installed) != "original" || File.Exists(backup))
                return false;
            File.WriteAllBytes(stage, bytes);
            asset.Install(stage, installed, backup);
            return File.ReadAllBytes(installed).SequenceEqual(bytes) && File.ReadAllText(backup) == "original";
        }
        finally
        {
            File.Delete(installed);
            File.Delete(stage);
            File.Delete(backup);
            folder.Delete();
        }
    }

    public static async Task<int> Run()
    {
        try
        {
            if (!CheckUpdater())
                return 81;
            if (!Mon.All.Take(807).Select(m => m.Id).SequenceEqual(Enumerable.Range(1, 807)))
                return 1;
            foreach (var m in Mon.All)
                for (int t = 1; t <= 18; t++)
                    if (m.Factor(t) is not (0 or 0.25 or 0.5 or 1 or 2 or 4))
                        return 2;
            if (Mon.All[5].Factor(6) != 4 || Mon.All[5].Factor(5) != 0 || Mon.All[5].Factor(12) != 0.25 ||
               Mon.All[34].Factor(16) != 0 || Mon.All[80].Factor(17) != 1)
                return 3;

            var charizard = new Reader.Member(6, 0, 1, 100, 100, false, [53]) { Item = 660 };
            var megaX = charizard with
            {
                Form = 1
            };
            var megaY = charizard with
            {
                Form = 2
            };
            if (charizard.Id != 6 || megaX.Id != 10034 || megaY.Id != 10035 ||
                megaX.Current().Factor(5) != 2 || megaY.Current().Factor(5) != 0 ||
                (charizard with
                {
                    Species = 257,
                    Form = 1
                }).Current().Name != "Mega Blaziken")
                return 60;
            var megas = Mon.All.Where(m => m.Name.StartsWith("Mega ", StringComparison.Ordinal)).ToArray();
            if (megas.Length != 48)
                return 61;
            foreach (var mega in megas)
            {
                string species = mega.Name[5..].Split(' ')[0];
                var original = Mon.All.First(m => m.Name == species);
                int form = mega.Name.EndsWith(" Y", StringComparison.Ordinal) ? 2 : 1;
                if ((charizard with
                {
                    Species = original.Id,
                    Form = form
                }).Id != mega.Id)
                    return 62;
            }

            var attacker = new Reader.Member(74, 0, 1, 120, 120, false, [157]) { Stats = new Stats(50, 100, 100, 100, 100) };
            var target = attacker with
            {
                Species = 6,
                Hp = 200,
                MaxHp = 200
            };
            if (!CheckDusk())
                return 91;
            if (!CheckCommandSlot())
                return 88;
            if (!CheckAuras(attacker))
                return 83;
            if (!CheckFieldTables(attacker))
                return 40;
            var frog = attacker with
            {
                Species = 657,
                Ability = 168,
                Moves = [496, 352, 145, 98]
            };
            var normal = target with
            {
                Species = 96
            };
            var swimmer = frog with
            {
                Ability = 33,
                Stats = normal.Stats! with
                {
                    Speed = 80
                }
            };
            var rival = normal with
            {
                Stats = normal.Stats! with
                {
                    Speed = 70
                }
            };
            var rain = new Modifiers(Weather.Rain);
            var boostedSpeed = swimmer.Stats.Adjust([6, 6, 6, 6, 7]);
            if (Damage.WeatherStats(swimmer, boostedSpeed, Weather.Rain, false).Speed != 240 ||
                Damage.WeatherStats(swimmer, boostedSpeed, Weather.Clear, false).Speed != 120 ||
                Damage.WeatherStats(rival, rival.Stats, Weather.Rain, false).Speed != 70)
                return 63;
            int clearBall = Damage.Calculate(swimmer, rival, 486, false).High;
            int rainBall = Damage.Calculate(swimmer, rival, 486, false, field: rain).High;
            if (clearBall == 0 || rainBall <= clearBall ||
                Damage.Calculate(swimmer, rival with
                {
                    Ability = 13
                }, 486, false, field: rain).High != clearBall ||
                Damage.Calculate(rival, swimmer, 360, false, field: rain).High <= Damage.Calculate(rival, swimmer, 360, false).High)
                return 64;
            foreach (var (abilityId, weather) in new[] { (33, Weather.HeavyRain), (34, Weather.Sun), (146, Weather.Sand), (202, Weather.Hail) })
                if (Damage.WeatherStats(swimmer with
                {
                    Ability = abilityId
                }, swimmer.Stats, weather, true).Speed != 160)
                    return 65;
            if (Damage.WeatherStats(swimmer with
            {
                Ability = 94
            }, swimmer.Stats, Weather.Sun, false).SpA != 150 ||
                Damage.WeatherStats(attacker, attacker.Stats!, Weather.Sand, false).SpD != 150 ||
                Damage.EffectiveSpeed(swimmer with
                {
                    Item = 287
                }, Damage.WeatherStats(swimmer, swimmer.Stats, Weather.Rain, false), false) != 240)
                return 66;
            if (!CheckAilments(swimmer, rival))
                return 67;
            if (!CheckPartyOrder(swimmer, rival))
                return 68;
            if (!CheckTimers())
                return 70;
            var sunny = new Modifiers(Weather.Sun);
            if (Damage.Calculate(frog, normal, 352, false, field: sunny).High != 21 ||
               Damage.Calculate(frog, normal, 352, false, field: new(Weather.Rain)).High != 63 ||
               Damage.Calculate(frog, normal, 352, false, field: new(LightScreen: true)).High != 21 ||
               Damage.Calculate(frog, normal, 352, false, field: new(Reflect: true)).High != 42 ||
               Damage.Calculate(frog, normal, 352, false, field: new(LightScreen: true, Multi: true)).High != 28 ||
               Damage.Calculate(frog with
               {
                   Ability = 151
               }, normal, 352, false, field: new(LightScreen: true)).High != 42)
                return 48;
            if (Damage.Calculate(attacker, normal, 33, false, field: new(Reflect: true)).High != 12 ||
               Damage.Calculate(attacker with
               {
                   Item = 220
               }, normal, 33, false).High != 35 ||
               Damage.Calculate(attacker with
               {
                   Item = 270
               }, normal, 33, false).High != 31 ||
               Damage.Calculate(attacker, normal with
               {
                   Item = 538
               }, 33, false).High != 16 ||
               Damage.Calculate(attacker, normal with
               {
                   Species = 282,
                   Item = 538
               }, 33, false).High != 24)
                return 49;
            byte[] screenData = new byte[0x1A0];
            screenData[0] = 1;
            screenData[0x120] = 1;
            if (Reader.ParseSide(screenData, 0) != new Screens(true, false) ||
               Reader.ParseSide(screenData, 0x110) != new Screens(false, true))
                return 50;
            screenData[0] = 8 << 3;
            screenData[16] = 3 << 3;
            screenData[0x110] = 1 << 3;
            screenData[0x120] = 5 << 3;
            if (Reader.ParseSide(screenData, 0) != new Screens(true, true, 8, 3) ||
                Reader.ParseSide(screenData, 0x110) != new Screens(true, true, 1, 5))
                return 58;
            screenData[0x110] = 0;
            screenData[0x120] = 4 << 3;
            if (Reader.ParseSide(screenData, 0x110) != new Screens(false, true, null, 4))
                return 59;
            byte[] skyData = new byte[0x520];
            skyData[0x511] = skyData[0x171] = 1;
            skyData[0x514] = 4;
            if (Reader.ReadSky(skyData, 0) != (Weather.Sun, 4))
                return 51;
            foreach (bool seven in new[] { false, true })
            {
                if (Damage.Calculate(frog, normal, 496, seven).High != 42 ||
                   Damage.Calculate(frog with
                   {
                       Ability = 0
                   }, normal, 496, seven).High != 28 ||
                   Damage.Calculate(frog, normal, 352, seven).High != 42 ||
                   Damage.Calculate(frog, normal, 98, seven).High != 28)
                    return 41;
                if (Damage.Calculate(normal, frog with
                {
                    TypeCode = 1
                }, 247, seven).High != 0 ||
                   Damage.Calculate(normal, frog, 247, seven).High == 0)
                    return 42;
            }
            if (Damage.Calculate(normal, normal with
            {
                Ability = 26
            }, 89, false).High != 0 ||
               Damage.Calculate(normal with
               {
                   Ability = 104
               }, normal with
               {
                   Ability = 26
               }, 89, false).High == 0)
                return 43;
            if (Damage.Calculate(frog with
            {
                Ability = 91
            }, normal, 352, false).High != 56 ||
               Damage.Calculate(frog with
               {
                   Ability = 67,
                   Hp = 40
               }, normal, 352, false).High != 61)
                return 44;
            var boosted = attacker.Stats!.Adjust([8, 7, 6, 5, 9, 6, 6]);
            if (boosted.Atk != 200 || boosted.Def != 150 || boosted.SpD != 66 || boosted.Stage(0) != 2 ||
               Damage.Calculate(attacker with
               {
                   Stats = boosted
               }, normal, 33, false).High != 46 ||
               Damage.Calculate(attacker with
               {
                   Stats = boosted
               }, normal with
               {
                   Ability = 109
               }, 33, false).High != 24)
                return 45;
            if (Damage.Calculate(attacker, target with
            {
                Ability = 5
            }, 157, false).Chance != 0 ||
               Damage.Calculate(attacker, target with
               {
                   Ability = 136
               }, 157, false).High != 104)
                return 46;
            if (Damage.Calculate(attacker, target, 157, false) is not { Low: 172, High: 208, Chance: 0.1875 })
                return 14;
            if (!Damage.Spread(523, 1, 2) || Damage.Spread(157, 1, 2) || !Damage.Spread(157, 2, 2) ||
                Damage.Spread(242, 3, 3) || Damage.Calculate(attacker, target, 157, false, true).High != 156)
                return 27;
            if (Damage.Calculate(attacker, target, 523, false).Detail != "Immune")
                return 15;
            if (Damage.Calculate(attacker, target with
            {
                Hp = 40
            }, 82, false).Chance != 1)
                return 16;
            if (Damage.Calculate(attacker, target, 33, false).High != 24 ||
               Damage.Calculate(attacker, target, 33, true).High != 19)
                return 17;
            if (Damage.Calculate(attacker, target, 530, false) is not { Low: 32, High: 38 })
                return 18;
            using var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using var reader = new Reader(((IPEndPoint)server.Client.LocalEndPoint!).Port);
            uint selected = uint.MaxValue;
            foreach (var (title, active, party) in new (ulong, uint, uint)[]{
                (0x4000000055D00,0x84208C8,0x8CE1CE8),(0x4000000055E00,0x84208C8,0x8CE1CE8),
                (0x400000011C400,0x8432D80,0x8CF727C),(0x400000011C500,0x8432D80,0x8CF727C),
                (0x4000000164800,0x34156920,0x34195E10),(0x4000000175E00,0x34156920,0x34195E10),
                (0x40000001B5000,0x33F40D70,0x33F7FA44),(0x40000001B5100,0x33F40D70,0x33F7FA44)})
                foreach (int species in new[] { -1, 0, 25, 6, 26, 900, 0 })
                {
                    var poll = reader.Poll();
                    while (!poll.IsCompleted)
                    {
                        using var timeout = new CancellationTokenSource(1500);
                        var receive = server.ReceiveAsync(timeout.Token).AsTask();
                        if (await Task.WhenAny(poll, receive) == poll)
                        {
                            timeout.Cancel();
                            break;
                        }
                        var request = await receive;
                        var q = request.Buffer;
                        var ep = request.RemoteEndPoint;
                        if (q.Length != 24 || ToUInt32(q) != 2 || ToUInt32(q, 12) != 8)
                            return 4;
                        uint a = ToUInt32(q, 16), b = ToUInt32(q, 20);
                        byte[] data = ToUInt32(q, 8) switch
                        {
                            3 => [.. GetBytes(1), .. GetBytes(42), .. GetBytes(species < 0 ? 0UL : title), .. new byte[8]],
                            4 when a == 0 => GetBytes(selected),
                            4 when a == 1 && b == 42 => [],
                            1 when selected == 42 => a switch
                            {
                                0x5E9E90 => GetBytes(0x8000000),
                                0x8000014 => GetBytes(0x8000100),
                                0x8000110 => GetBytes(0x8000200),
                                0x800020C => GetBytes(0x8000300),
                                0x8000300 => GetBytes(0x90DADAC),
                                0x5D0E88 => GetBytes(0x8000400),
                                0x8000488 => GetBytes(0x9000000),
                                0x9000084 => [.. GetBytes(0x9000100), 0, 0, 0, 0],
                                0x9000100 => species == 0 ? "DllField\0\0"u8.ToArray() : "DllBattle\0"u8.ToArray(),
                                0x90ACEE8 => new uint[] { 0xe59f2014, 0xe0800200, 0xe0820200, 0xe7900201, 0xe3500000, 0x13a00001, 0xe12fff1e, 0x9200000 }.SelectMany(GetBytes).ToArray(),
                                0x9200000 => screenData,
                                _ when a == active => GetBytes((ushort)species),
                                _ when a == party - Reader.TeamHeader => [.. new byte[Reader.TeamHeader], .. Fixture(1, 10, 0, (int)b - Reader.TeamHeader)],
                                0x081F0000 or 0x30000000 => BattleWindow(species, a == 0x30000000),
                                0x8500104 => GetBytes(0x8600100),
                                0x8500204 => GetBytes(0x8600200),
                                0x8600100 => Fixture(67, 21, 0, (int)b),
                                0x8600200 => Fixture(67, 22, 0, (int)b),
                                0x8500004 => GetBytes(0x8600000),
                                0x8600000 => Fixture(species, 20, species == 26 && active > 0x30000000 ? 1 : 0, (int)b),
                                _ when b == 32768 => new byte[32768],
                                _ => throw new Exception()
                            },
                            _ => throw new Exception()
                        };
                        if (ToUInt32(q, 8) == 4 && a == 1)
                            selected = b;
                        if (ToUInt32(q, 8) == 1 && data.Length != b)
                            return 5;
                        byte[] reply = [.. q[..12], .. GetBytes(data.Length), .. data];
                        await server.SendAsync(reply, reply.Length, ep);
                    }
                    int expected = species == 26 && active > 0x30000000 ? 10100 : species is 25 or 6 or 26 ? species : 0;
                    if ((await poll).Id != expected)
                        return 6;
                    if (expected > 0 && !reader.Gen7 &&
                        (reader.Conditions.Sky != Weather.Sun || reader.Conditions.Turns != (species == 25 ? 5 : 4)))
                        return 71;
                    if (active == 0x084208C8 && expected > 0 &&
                        (reader.Conditions.Player != new Screens(true, true, 8, 3) ||
                         reader.Conditions.Rival != new Screens(false, true, null, 4)))
                        return 57;
                    if (reader.Opponents.Count != (species == 25 ? 2 : species == 6 ? 3 : expected > 0 ? 1 : 0))
                        return 26;
                    if (expected > 0 && (reader.Opponent?.Nature != "Jolly" || reader.Opponent.Hp != 30 || reader.Opponent.Stats?.SpD != 45))
                        return 19;
                    if (expected > 0 && !reader.Gen7 && (!reader.Opponent!.Current().Types.SequenceEqual(new[] { 1 }) ||
                        reader.Opponent.Stats?.Atk != 60 || reader.Opponent.Stats.Stage(0) != 1))
                        return 47;
                    if (expected > 0 && (reader.Opponent!.LiveMoves != (species != 26) ||
                        !reader.Opponent.Moves.SequenceEqual(new[] { species == 26 ? 157 : 85, 0, 0, 0 })))
                        return 25;
                    if (species >= 0 && (reader.Party.Count != 1 || reader.Party[0].Nature != "Jolly" || reader.Party[0].Hp != 30 ||
                        !reader.Party[0].Moves.SequenceEqual(new[] { 157, 0, 0, 0 })))
                        return 11;
                }
            // A malformed target acknowledgement must stop polling before a read.
            var invalid = reader.Poll();
            using var deadline = new CancellationTokenSource(2000);
            byte[][] responses = [
                [..GetBytes(1),..GetBytes(42),..GetBytes(0x4000000055D00UL),..new byte[8]],
                GetBytes(uint.MaxValue), [1]
            ];
            foreach (var data in responses)
            {
                var packet = await server.ReceiveAsync(deadline.Token);
                if (ToUInt32(packet.Buffer, 8) == 1)
                    return 12;
                byte[] reply = [.. packet.Buffer[..12], .. GetBytes(data.Length), .. data];
                await server.SendAsync(reply, reply.Length, packet.RemoteEndPoint);
            }
            try
            {
                await invalid;
                return 13;
            }
            catch (System.IO.InvalidDataException) { return 0; }
        }
        catch { return 7; }
    }
    static bool CheckTimers()
    {
        var data = new byte[0x130];
        var weather = new byte[0x520];
        var manual = new PanelWindow.ScreenOverrides(true, null);
        for (int count = 8; count >= 0; count--)
        {
            // Both teams, both screen slots, including a shortened Light Screen.
            foreach (int start in new[] { 0, 0x110 })
            {
                int light = Math.Max(0, count - 3);
                data[start] = (byte)(count << 3);
                data[start + 16] = light == 0 ? (byte)0 : (byte)((light << 3) | 3);
                var screens = Reader.ParseSide(data, start);
                if (screens != new Screens(count > 0, light > 0, count == 0 ? null : count, light == 0 ? null : light) ||
                    manual.Apply(screens)?.ReflectTurns != screens.ReflectTurns)
                    return false;
            }
            weather[0x171] = weather[0x511] = (byte)(count == 0 ? Weather.Clear : Weather.Rain);
            weather[0x514] = (byte)count;
            var (sky, turns) = Reader.ReadSky(weather, 0);
            var state = new BattleConditions(sky, turns, null, null);
            if (turns != count || state.WeatherLabel(Weather.Sun) != "Sun ?" ||
                state.WeatherLabel(null) != (count == 0 ? "Clear" : count == 1 ? "Rain · 1 turn" : $"Rain · {count} turns"))
                return false;
        }
        weather[0x171] = (byte)Weather.Sun;
        if (Reader.ReadSky(weather, 0) != (null, 0))
            return false;
        data[0] = 9 << 3;
        return Reader.ParseSide(data, 0).ToString() == "Reflect ?";
    }

    static bool CheckAilments(Reader.Member user, Reader.Member target)
    {
        var slow = user with
        {
            Stats = user.Stats! with
            {
                Status = Ailment.Paralysis
            }
        };
        var burned = user with
        {
            Stats = user.Stats! with
            {
                Status = Ailment.Burn
            }
        };
        if (Damage.EffectiveSpeed(slow, slow.Stats!, false) != 20 ||
            Damage.EffectiveSpeed(slow, slow.Stats, true) != 40 ||
            Damage.EffectiveSpeed(slow with
            {
                Ability = 95
            }, slow.Stats, false) != 120 ||
            Damage.EffectiveSpeed(slow with
            {
                Item = 287
            }, Damage.WeatherStats(slow, slow.Stats, Weather.Rain, false), false) != 60)
            return false;
        int High(Reader.Member m, int move) => Damage.Calculate(m, target, move, false).High;
        if (High(burned, 33) != High(user, 33) / 2 || High(burned, 352) != High(user, 352) ||
            High(burned with
            {
                Ability = 62
            }, 33) <= High(user, 33) ||
            High(burned, 263) != High(slow, 263) || High(slow, 263) <= High(user, 263) ||
            High(slow, 486) >= High(user, 486))
            return false;
        foreach (bool gen7 in new[] { false, true })
        {
            int start = gen7 ? 0x28 : 0x20;
            int step = gen7 ? 8 : 4;
            var data = new byte[80];
            Ailment[] statuses = [Ailment.Paralysis, Ailment.Sleep, Ailment.Freeze, Ailment.Burn, Ailment.Poison];
            byte[] flags = [64, 3, 32, 16, 8];
            for (int i = 0; i < statuses.Length; i++)
            {
                data[start + step * i] = 2;
                if (Reader.BattleStatus(data, gen7, Ailment.None) != statuses[i] || Reader.StoredStatus(flags[i]) != statuses[i])
                    return false;
                data[start + step * i] = 0;
            }
            if (Reader.BattleStatus(data, gen7, Ailment.Burn) != Ailment.None)
                return false;
        }
        return true;
    }

    static bool CheckPartyOrder(Reader.Member first, Reader.Member second)
    {
        const uint core = 0x08CE1CE8;
        int[] order = [2, 1, 0, 3, 4, 5];
        var data = new byte[6 * 484 + Reader.TeamHeader];
        data[24] = 6;
        for (int i = 0; i < order.Length; i++)
        {
            int offset = Reader.TeamHeader - 64 + 484 * order[i];
            GetBytes(core - Reader.TeamHeader + (uint)offset).CopyTo(data, i * 4);
            GetBytes(core + 484 * (uint)order[i]).CopyTo(data, offset + 4);
        }
        if (Reader.MenuOrder(data, core)?.SequenceEqual(order) != true)
            return false;
        Array.Copy(data, 0, data, 4, 4);
        if (Reader.MenuOrder(data, core) != null)
            return false;
        second = second with
        {
            Personality = 2
        };
        List<Reader.Member> party = [first, second];
        Reader.MergeBattleTeam(party, [second, first with { Hp = 4 }], true);
        return party[0].Personality == first.Personality && party[0].Hp == 4 && party[1] == second;
    }

    static bool CheckTurnClock(Reader.Member sample)
    {
        Reader.Member At(uint id, int shown, int? server = null) => sample with
        {
            Personality = id,
            ClientTurns = shown,
            FieldTurns = server ?? shown
        };
        var clock = new Reader.TurnClock();
        // Xerneas -> Greninja -> Gengar against the same Pupitar.
        if (clock.Update([At(1, 0), At(2, 0)], true) != 1 ||
            clock.Update([At(3, 0, 1), At(2, 0, 1)], true) != 1 ||
            clock.Update([At(3, 1), At(2, 1)], true) != 2 ||
            clock.Update([At(4, 0, 1), At(2, 1, 2)], true) != 2 ||
            clock.Update([At(4, 1), At(2, 2)], true) != 3 ||
            clock.Update([At(4, 1), At(2, 2)], true) != 3 ||
            clock.Update([At(4, 4), At(2, 5)], true) != 6)
            return false;
        clock.Reset();
        if (clock.Update([At(4, 1), At(2, 2)], true) != 3 || clock.Relative)
            return false;
        clock.Reset();
        if (clock.Update([At(1, 0), At(2, 0), At(3, 0), At(4, 0)], false) != 1 ||
           clock.Update([At(1, 1), At(2, 1), At(3, 1), At(4, 1)], false) != 2)
            return false;
        clock.Reset();
        return clock.Update([sample, sample], false) == null;
    }
    static bool CheckDusk()
    {
        byte[] page = new byte[72];
        bool? At(int hour, int minute = 0, bool seven = false, bool moon = false, byte counter = 1)
        {
            Array.Clear(page);
            page[0] = counter;
            var ms = 3155673600000UL + (ulong)(hour * 60 + minute) * 60000;
            GetBytes(ms).CopyTo(page, counter % 2 == 1 ? 64 : 32);
            return Reader.NightFromClock(page, seven, moon);
        }
        return Reader.NightFromClock(page, false, false) == null &&
            At(2, 44) == true && At(3, 44) == null && At(4) == false && At(20, 10) == null &&
            At(21, counter: 2) == true && At(23, 55) == true &&
            At(18, seven: true) == true && At(18, seven: true, moon: true) == false &&
            At(6, seven: true, moon: true) == true && At(6, seven: true) == false &&
            Reader.CaveScene(15, 3) == true && Reader.CaveScene(15, 14) == false &&
            Reader.CaveScene(16, 14) == true && Reader.CaveScene(16, 41) == true &&
            Reader.CaveScene(15, 41) == false && Reader.CaveScene(17, 3) == null &&
            Reader.CaveScene(15, 255) == null && new Reader.DuskConditions(null, true).Boost == true &&
            new Reader.DuskConditions(false, null).Boost == null;
    }

    static bool CheckCommandSlot()
    {
        const uint low = 0x081F0000, manager = low + 32, client = manager + 0x88;
        byte[] block = new byte[1024];
        void Put(int offset, uint value) => BitConverter.GetBytes(value).CopyTo(block, offset);
        Put(32 + 0x8C, low + 300);
        Put(32 + 0x90, low + 400);
        int? Slot() => Reader.CommandSlot(block, low, 32);
        foreach (int i in new[] { 512, 768 })
        {
            Put(i, manager);
            Put(i + 8, client);
            Put(i + 0xB8, client + 4);
            Put(i + 0xDC, manager);
            foreach (uint slot in new uint[] { 0, 1, 0 })
            {
                Put(i + 12, low + 300 + 100 * slot);
                Put(i + 16, low + (uint)i + 0xF4 + slot * 4);
                if (Slot() != (i == 512 ? null : 0))
                    return false;
                Put(i + 20, low + (uint)i + 0x98 + slot);
                if (Slot() != (i == 512 ? (int?)slot : null))
                    return false;
            }
        }
        return true;
    }

    static bool CheckAuras(Reader.Member sample)
    {
        var target = sample with
        {
            Species = 132,
            Personality = 2,
            Hp = 70
        };
        var xerneas = sample with
        {
            Species = 716,
            Ability = 187
        };
        foreach (bool seven in new[] { false, true })
        {
            Estimate Moon(int ability, int item = 0, int defense = 0, Aura extra = Aura.None) =>
                Damage.Calculate(xerneas with
                {
                    Ability = ability,
                    Item = item
                }, target with
                {
                    Ability = defense
                },
                    585, seven, field: new(Auras: extra));
            var both = Moon(187, 644);
            if (Moon(0).High != 64 || Moon(187).Low != 72 || Moon(187).High != 85 ||
                Moon(0, 644).High != 78 || both.High != 102 || !both.Detail.Contains("Pixie Plate") ||
                !both.Detail.Contains("Fairy Aura") || Moon(187, defense: 188).High != 49 ||
                Moon(0, defense: 187).High != 85 || Moon(187, extra: Aura.Fairy).High != 85 ||
                Moon(188, extra: Aura.Fairy).High != 49 || Moon(186, 240).High != 64 ||
                Moon(103, 644).High != 64)
                return false;
            int High(int move, int item = 0, int ability = 0) =>
                Damage.Calculate(sample with
                {
                    Item = item,
                    Ability = ability
                }, target, move, seven).High;
            if (High(94) != 41 || High(94, 307) != 49 || High(399) != 37 || High(399, 240) != 44 ||
                High(399, 0, 186) != 48 || High(399, 0, 187) != 37 || High(399, 307) != 37 ||
                High(94, 644) != 41 || High(94, 240) != 41)
                return false;
        }
        return true;
    }

    static bool CheckFieldTables(Reader.Member member)
    {
        if (!CheckTurnClock(member))
            return false;
        const uint low = 0x81F0000;
        var data = new byte[4096];
        var records = new Dictionary<uint, Reader.Member>();
        var mine = new HashSet<uint>();
        GetBytes(0x8803BD0).CopyTo(data, 16);
        foreach (int offset in new[] { 0x88, 0x428 })
        {
            GetBytes(low).CopyTo(data, offset);
            for (int team = 0; team < 2; team++)
            {
                int start = offset + 4 + team * 28;
                data[start + 24] = 4;
                for (int slot = 0; slot < 4; slot++)
                {
                    uint pid = (uint)(team * 10 + slot + 1);
                    uint address = low + (uint)offset + pid * 0x244;
                    GetBytes(address).CopyTo(data, start + slot * 4);
                    records[address] = member with
                    {
                        Personality = pid
                    };
                    if (team == 0)
                        mine.Add(pid);
                }
            }
        }
        var found = Reader.LocateTeams(data, low, records, mine);
        if (found == null)
            return false;
        for (int n = 1; n <= 3; n++)
        {
            var field = Reader.GetLineup(found.Value.Teams, n);
            if (field == null || field.Allies.Length != n || field.Enemies.Length != n ||
                field.Allies.Contains(4u) || field.Enemies.Contains(14u))
                return false;
        }
        // Simulate a completed swap in both copies while party storage stays in slot order.
        foreach (int start in new[] { 0x8C, 0x42C })
        {
            var first = data[start..(start + 4)];
            Array.Copy(data, start + 8, data, start, 4);
            first.CopyTo(data, start + 8);
        }
        var switched = Reader.LocateTeams(data, low, records, mine);
        if (switched == null || Reader.GetLineup(switched.Value.Teams, 1)?.Allies.Single() != 3u)
            return false;
        // A half-updated switch must not be reported as a confirmed field.
        Array.Copy(data, 0x42C + 12, data, 0x42C, 4);
        return Reader.LocateTeams(data, low, records, mine) == null;
    }
    static byte[] BattleWindow(int species, bool gen7)
    {
        byte[] data = [.. GetBytes(0x8500000), .. new byte[8], .. GetBytes((ushort)species), 50, 0, 30, 0, .. new byte[32768 - 18]];
        int start = gen7 ? 0x1FC : 0x116;
        if (!gen7)
        {
            // Validated manager pointers but no complete team list.
            const int manager = 0x1800;
            GetBytes(0x081F0000 + manager).CopyTo(data, manager + 0x88);
            GetBytes(0x081F0000 + manager).CopyTo(data, manager + 0x428);
            GetBytes(0x08800000).CopyTo(data, manager + 16);
            data[manager + 0x171] = data[manager + 0x511] = (byte)Weather.Sun;
            data[manager + 0x514] = (byte)(species == 25 ? 5 : 4);
            GetBytes((ushort)species).CopyTo(data, 0xF4);
            data[0x18] = 15;
            data[0xF6] = 40;
            data[0x101] = 18;
            data[0x102] = 18;
            new byte[] { 7, 6, 6, 6, 6, 6, 6 }.CopyTo(data, 0x104);
        }
        data[start] = 85;
        data[start + 2] = 3;
        data[start + 3] = 15;
        data[start + 6] = (byte)(species == 26 ? 99 : 85);
        data[start + 14] = 55;
        data[start + 17] = 25;
        data[start + 20] = 55;
        if (species is 25 or 6)
        {
            GetBytes(0x8500100).CopyTo(data, 1024);
            data[1036] = 67;
            data[1038] = 50;
            data[1040] = 30;
        }
        if (species == 6)
        {
            GetBytes(0x8500200).CopyTo(data, 2048);
            data[2060] = 67;
            data[2062] = 50;
            data[2064] = 25;
        }
        return data;
    }
    static byte[] Fixture(int species, int pid, int form, int length)
    {
        byte[] result = new byte[length];
        // DCBA block order, block A at byte 176.
        uint seed = 23 << 13;
        GetBytes(seed).CopyTo(result, 0);
        GetBytes((ushort)species).CopyTo(result, 176);
        GetBytes(pid).CopyTo(result, 192);
        result[196] = 13; // Jolly
        result[197] = (byte)(form << 3);
        result[146] = 157;
        result[148] = 55;
        result[154] = 3;
        GetBytes((ushort)(species + pid + result[196] + (form << 11) + 157 + 55 + 3)).CopyTo(result, 6);
        result[348] = 15;
        result[352] = 30;
        result[354] = 50;
        result[356] = 40;
        result[358] = 35;
        result[362] = 42;
        result[364] = 45;
        foreach (int start in new[] { 8, 344 })
        {
            uint state = seed;
            for (int i = start; i < (start == 8 ? 232 : 372); i += 2)
            {
                state = unchecked(state * 0x41C64E6D + 0x6073);
                result[i] ^= (byte)(state >> 16);
                result[i + 1] ^= (byte)(state >> 24);
            }
        }
        return result;
    }
}
