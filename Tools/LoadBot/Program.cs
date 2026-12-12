// Bots de carga para comparar Hercules e rAthena (ver docs/migration/relatorio-carga.md).
// Ferramenta de teste: só fala com 127.0.0.1 e usa contas descartáveis criadas pelo comando "sql".
//
//   dotnet run -c Release -- sql <crowd|spread|skill> <n>          -> SQL das contas e personagens
//   dotnet run -c Release -- run <crowd|spread|skill> <degraus>    -> ex.: 100,250,500
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Uninarok.Networking.Core.Protocol;

const int LoginPort = 6900, CharPort = 6121, MapPort = 5121;
const string Password = "lbpass1";
const int FirstAccount = 2000100, FirstChar = 150100;

if (args.Length < 3) { Console.WriteLine("uso: sql <cenário> <n> | run <cenário> <degraus>"); return 1; }
string command = args[0], scenario = args[1];

if (command == "sql") { Console.Write(BuildSql(scenario, int.Parse(args[2]))); return 0; }

var steps = args[2].Split(',').Select(int.Parse).ToArray();
var table = new HerculesPacketTable();
var stats = new Stats();
var bots = new List<Bot>();
var clock = Stopwatch.StartNew();
using var stop = new CancellationTokenSource();
var driver = Task.Run(() => Drive(stop.Token));

Console.WriteLine("alvo;no_jogo;falhas_login;quedas;ping_p50_ms;ping_p95_ms;ping_p99_ms;ping_perdidos;mb_s;passos_aceitos_s;skills_s;cpu_map_pct_nucleo;ram_map_mb;cpu_bots_pct_nucleo;reconexoes_total");

foreach (int target in steps)
{
    var pending = new List<Task>();
    while (bots.Count < target)
    {
        var bot = new Bot(bots.Count, Home(scenario, bots.Count));
        lock (bots) bots.Add(bot);
        pending.Add(Connect(bot, stop.Token));
        await Task.Delay(10); // até 100 entradas por segundo
    }
    await Task.WhenAny(Task.WhenAll(pending), Task.Delay(TimeSpan.FromSeconds(60)));
    await Task.Delay(TimeSpan.FromSeconds(10)); // acomodação

    stats.Reset();
    var map = Process.GetProcessesByName("map-server").FirstOrDefault();
    var self = Process.GetCurrentProcess();
    TimeSpan mapCpu = map?.TotalProcessorTime ?? default, selfCpu = self.TotalProcessorTime;
    var window = Stopwatch.StartNew();
    await Task.Delay(TimeSpan.FromSeconds(30));
    double seconds = window.Elapsed.TotalSeconds;
    map?.Refresh(); self.Refresh();

    double mapPct = map == null || map.HasExited ? -1 : (map.TotalProcessorTime - mapCpu).TotalSeconds / seconds * 100;
    double selfPct = (self.TotalProcessorTime - selfCpu).TotalSeconds / seconds * 100;
    long ram = map == null || map.HasExited ? 0 : map.WorkingSet64 / (1024 * 1024);

    var pings = stats.Pings.ToArray();
    Array.Sort(pings);
    int lost;
    lock (bots) lost = bots.Count(b => b.InGame && b.PingSentAt > 0 && clock.ElapsedMilliseconds - b.PingSentAt > 5000);
    int inGame; lock (bots) inGame = bots.Count(b => b.InGame);

    double P(double q) => pings.Length == 0 ? -1 : pings[(int)Math.Min(pings.Length - 1, q * pings.Length)];
    Console.WriteLine(FormattableString.Invariant(
        $"{target};{inGame};{stats.LoginFailures};{stats.Drops};{P(0.50):F0};{P(0.95):F0};{P(0.99):F0};{lost};{stats.Bytes / seconds / 1e6:F2};{stats.Walks / seconds:F0};{stats.Skills / seconds:F0};{mapPct:F0};{ram};{selfPct:F0};{stats.Retries}"));

    foreach (var reason in stats.Errors.OrderByDescending(e => e.Value).Take(5))
        Console.Error.WriteLine($"  [{target}] {reason.Value}x {reason.Key}");

    if (Environment.GetEnvironmentVariable("LOADBOT_IDS") == "1")
        Console.Error.WriteLine("  pacotes: " + string.Join(" ", stats.Ids.OrderByDescending(p => p.Value).Select(p => $"{p.Key:X4}={p.Value}")));

    // Critério de parada: servidor fora do aceitável.
    if (inGame < target * 0.95 || P(0.99) > 1000 || lost > target * 0.05) { Console.Error.WriteLine("parada: limite atingido"); break; }
}

stop.Cancel();
lock (bots) foreach (var b in bots) b.Close();
return 0;

// ---- laço de ações ----

async Task Drive(CancellationToken token)
{
    var random = new Random(1);
    while (!token.IsCancellationRequested)
    {
        long now = clock.ElapsedMilliseconds;
        Bot[] snapshot; lock (bots) snapshot = bots.ToArray();
        foreach (var bot in snapshot)
        {
            if (!bot.InGame) continue;
            if (now >= bot.NextPing && (bot.PingSentAt == 0 || now - bot.PingSentAt > 10000))
            {
                bot.NextPing = now + 2000;
                var p = new byte[6];
                BinaryPrimitives.WriteUInt16LittleEndian(p, 0x0360);
                BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(2), (uint)now);
                bot.PingSentAt = now;
                bot.Send(p);
            }
            if (now >= bot.NextWalk)
            {
                bot.NextWalk = now + 1000 + random.Next(-100, 100);
                int radius = scenario switch { "spread" => 8, "skill" => 4, _ => 10 }; // skill: tudo dentro do alcance de 9 células
                var center = scenario == "spread" ? bot.Home : Home("crowd", 0);
                int x = center.X + random.Next(-radius, radius + 1), y = center.Y + random.Next(-radius, radius + 1);
                bot.Send(new byte[] { 0x5F, 0x03, (byte)(x >> 2), (byte)((x << 6) | ((y >> 4) & 0x3F)), (byte)(y << 4) });
            }
            if (scenario == "skill" && now >= bot.NextSkill)
            {
                bot.NextSkill = now + 3000 + random.Next(-300, 300);
                var center = Home("crowd", 0);
                var p = new byte[10];
                BinaryPrimitives.WriteUInt16LittleEndian(p, 0x0366);
                BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(2), 1);   // nível
                BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(4), 21);  // MG_THUNDERSTORM
                BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(6), (ushort)(center.X + random.Next(-3, 4)));
                BinaryPrimitives.WriteUInt16LittleEndian(p.AsSpan(8), (ushort)(center.Y + random.Next(-3, 4)));
                bot.Send(p);
            }
        }
        await Task.Delay(20, token).ContinueWith(_ => { });
    }
}

// ---- login -> char -> map ----

// Um cliente real tenta de novo quando a conexão é recusada (fila de entrada do servidor cheia).
async Task Connect(Bot bot, CancellationToken token)
{
    for (int attempt = 1; attempt <= 8 && !token.IsCancellationRequested; attempt++)
    {
        if (await TryConnect(bot, token, attempt == 8)) return;
        Interlocked.Increment(ref stats.Retries);
        await Task.Delay(1500 + bot.Index % 1000, token);
    }
}

async Task<bool> TryConnect(Bot bot, CancellationToken token, bool last)
{
    try
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var ct = timeout.Token;
        uint auth = 0, account = 0, level = 0; byte sex = 1; int charId = 0;

        using (var login = new Link(await Open(LoginPort, ct), table, stats))
        {
            var p = new byte[55];
            BinaryPrimitives.WriteUInt16LittleEndian(p, 0x0064);
            BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(2), 20220406);
            Encoding.ASCII.GetBytes($"lb{bot.Index:D5}").CopyTo(p, 6);
            Encoding.ASCII.GetBytes(Password).CopyTo(p, 30);
            p[54] = (byte)'0';
            await login.Socket.SendAsync(p, ct);
            await login.Until(0x0AC4, packet =>
            {
                auth = BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[4..]);
                account = BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[8..]);
                level = BinaryPrimitives.ReadUInt32LittleEndian(packet.Span[12..]);
                sex = packet.Span[46];
            }, ct);
        }

        string mapName = null;
        using (var chars = new Link(await Open(CharPort, ct), table, stats))
        {
            var p = new byte[17];
            BinaryPrimitives.WriteUInt16LittleEndian(p, 0x0065);
            BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(2), account);
            BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(6), auth);
            BinaryPrimitives.WriteUInt32LittleEndian(p.AsSpan(10), level);
            p[16] = sex;
            await chars.Socket.SendAsync(p, ct);
            await chars.Skip(4, ct); // o servidor devolve o account id sem cabeçalho
            await chars.Until(0x006B, _ => { }, ct);
            await chars.Socket.SendAsync(new byte[] { 0x66, 0x00, 0 }, ct);
            await chars.Until(0x0AC5, packet =>
            {
                charId = BinaryPrimitives.ReadInt32LittleEndian(packet.Span[2..]);
                mapName = Encoding.ASCII.GetString(packet.Span.Slice(6, 16)).TrimEnd('\0');
            }, ct);
        }

        var link = new Link(await Open(MapPort, ct), table, stats);
        bot.Link = link;
        var enter = new byte[23];
        BinaryPrimitives.WriteUInt16LittleEndian(enter, 0x0436);
        BinaryPrimitives.WriteUInt32LittleEndian(enter.AsSpan(2), account);
        BinaryPrimitives.WriteInt32LittleEndian(enter.AsSpan(6), charId);
        BinaryPrimitives.WriteUInt32LittleEndian(enter.AsSpan(10), auth);
        BinaryPrimitives.WriteUInt32LittleEndian(enter.AsSpan(18), (uint)clock.ElapsedMilliseconds);
        enter[22] = sex;
        await link.Socket.SendAsync(enter, ct);
        await link.Until(0x02EB, _ => { }, ct);
        await link.Socket.SendAsync(new byte[] { 0x7D, 0x00 }, ct);

        bot.NextPing = clock.ElapsedMilliseconds + 3000 + bot.Index % 2000;
        bot.NextWalk = clock.ElapsedMilliseconds + 3000 + bot.Index % 1000;
        bot.NextSkill = clock.ElapsedMilliseconds + 4000 + bot.Index % 3000;
        bot.InGame = true;
        _ = Task.Run(() => Pump(bot, token));
        return true;
    }
    catch (Exception e)
    {
        if (last)
        {
            Interlocked.Increment(ref stats.LoginFailures);
            stats.Error("login: " + e.GetType().Name + " " + e.Message);
        }
        bot.Close();
        return false;
    }
}

async Task Pump(Bot bot, CancellationToken token)
{
    try
    {
        await bot.Link.Run((id, packet) =>
        {
            stats.Ids.AddOrUpdate(id, 1, (_, v) => v + 1);
            switch (id)
            {
                case 0x007F when bot.PingSentAt > 0:
                    stats.Pings.Add(clock.ElapsedMilliseconds - bot.PingSentAt);
                    bot.PingSentAt = 0;
                    break;
                case 0x0087: Interlocked.Increment(ref stats.Walks); break;
                case 0x0117: Interlocked.Increment(ref stats.Skills); break;
                case 0x0110: stats.Error("skill recusada " + Convert.ToHexString(packet.Span)); break;
            }
        }, token);
    }
    catch (Exception e) when (!token.IsCancellationRequested)
    {
        stats.Error("mapa: " + e.GetType().Name + " " + e.Message);
    }
    if (!token.IsCancellationRequested) { Interlocked.Increment(ref stats.Drops); bot.Close(); }
}

static async Task<Socket> Open(int port, CancellationToken ct)
{
    var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
    await s.ConnectAsync(IPAddress.Loopback, port, ct);
    return s;
}

// ---- dados dos personagens ----

static (int X, int Y, string Map) Home(string scenario, int index)
{
    if (scenario != "spread") return (156, 185, "prontera");
    (string, int, int)[] towns =
    [
        ("prontera", 156, 185), ("geffen", 120, 62), ("payon", 160, 160), ("morocc", 156, 95),
        ("alberta", 115, 130), ("izlude", 128, 110), ("aldebaran", 140, 120), ("yuno", 157, 150),
    ];
    var (map, x, y) = towns[index % towns.Length];
    var r = new Random(index);
    return (x + r.Next(-30, 31), y + r.Next(-30, 31), map);
}

static string BuildSql(string scenario, int n)
{
    var sql = new StringBuilder();
    sql.AppendLine($"DELETE FROM `skill` WHERE char_id >= {FirstChar};");
    sql.AppendLine($"DELETE FROM `char` WHERE char_id >= {FirstChar};");
    sql.AppendLine($"DELETE FROM `login` WHERE account_id >= {FirstAccount};");
    for (int i = 0; i < n; i++)
    {
        var (x, y, map) = Home(scenario, i);
        sql.AppendLine($"INSERT INTO `login` (account_id,userid,user_pass,sex) VALUES ({FirstAccount + i},'lb{i:D5}','{Password}','M');");
        sql.AppendLine("INSERT INTO `char` (char_id,account_id,char_num,name,class,base_level,job_level,str,agi,vit,`int`,dex,luk,max_hp,hp,max_sp,sp,last_map,last_x,last_y,save_map,save_x,save_y,sex) VALUES " +
                       $"({FirstChar + i},{FirstAccount + i},0,'LB{i:D5}',2,99,50,10,10,50,99,50,10,5000,5000,3000,3000,'{map}',{x},{y},'prontera',156,185,'M');");
        if (scenario == "skill") sql.AppendLine($"INSERT INTO `skill` (char_id,id,lv) VALUES ({FirstChar + i},1,9),({FirstChar + i},20,4),({FirstChar + i},21,1);"); // o servidor descarta skill sem pré-requisito
    }
    return sql.ToString();
}

// ---- tipos ----

sealed class Stats
{
    public ConcurrentBag<long> Pings = new();
    public ConcurrentDictionary<string, int> Errors = new();
    public ConcurrentDictionary<ushort, long> Ids = new();
    public long Bytes, Walks, Skills;
    public int LoginFailures, Drops, Retries;
    public void Error(string reason) => Errors.AddOrUpdate(reason, 1, (_, v) => v + 1);
    public void Reset() { Pings = new(); Interlocked.Exchange(ref Bytes, 0); Interlocked.Exchange(ref Walks, 0); Interlocked.Exchange(ref Skills, 0); Ids = new(); }
}

sealed class Bot(int index, (int X, int Y, string Map) home)
{
    public readonly int Index = index;
    public readonly (int X, int Y, string Map) Home = home;
    public Link Link;
    public volatile bool InGame;
    public long NextPing, NextWalk, NextSkill, PingSentAt;
    public void Send(byte[] packet)
    {
        try { _ = Link.Socket.SendAsync(packet).ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted); }
        catch (Exception) { InGame = false; }
    }
    public void Close() { InGame = false; Link?.Dispose(); }
}

// Separa o fluxo TCP em pacotes pela tabela de tamanhos do cliente.
sealed class Link(Socket socket, HerculesPacketTable table, Stats stats) : IDisposable
{
    public readonly Socket Socket = socket;
    private byte[] _buffer = new byte[16 * 1024];
    private int _read, _write;

    private async ValueTask Fill(CancellationToken ct)
    {
        if (_read > 0) { Array.Copy(_buffer, _read, _buffer, 0, _write - _read); _write -= _read; _read = 0; }
        if (_write == _buffer.Length) Array.Resize(ref _buffer, _buffer.Length * 2);
        int n = await Socket.ReceiveAsync(_buffer.AsMemory(_write), SocketFlags.None, ct);
        if (n == 0) throw new IOException("conexão fechada pelo servidor");
        _write += n;
        Interlocked.Add(ref stats.Bytes, n);
    }

    private bool TryNext(out ushort id, out ReadOnlyMemory<byte> packet)
    {
        id = 0; packet = default;
        int available = _write - _read;
        if (available < 2) return false;
        id = BinaryPrimitives.ReadUInt16LittleEndian(_buffer.AsSpan(_read));
        int length = table.GetLength(id);
        if (length == -1)
        {
            if (available < 4) return false;
            length = BinaryPrimitives.ReadUInt16LittleEndian(_buffer.AsSpan(_read + 2));
        }
        if (length < 2) throw new IOException($"pacote desconhecido 0x{id:X4}");
        if (available < length) return false;
        packet = _buffer.AsMemory(_read, length);
        _read += length;
        return true;
    }

    public async Task Skip(int count, CancellationToken ct)
    {
        while (_write - _read < count) await Fill(ct);
        _read += count;
    }

    public async Task Until(ushort wanted, Action<ReadOnlyMemory<byte>> read, CancellationToken ct)
    {
        while (true)
        {
            while (TryNext(out var id, out var packet))
            {
                if (id == wanted) { read(packet); return; }
                if (id is 0x006A or 0x0081 or 0x006C or 0x0074 or 0x083E or 0x0B02) throw new IOException($"recusado com 0x{id:X4}");
            }
            await Fill(ct);
        }
    }

    public async Task Run(Action<ushort, ReadOnlyMemory<byte>> handle, CancellationToken ct)
    {
        while (true)
        {
            while (TryNext(out var id, out var packet)) handle(id, packet);
            await Fill(ct);
        }
    }

    public void Dispose() => Socket.Dispose();
}
