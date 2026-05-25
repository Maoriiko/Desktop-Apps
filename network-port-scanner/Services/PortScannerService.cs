using System.Net.Sockets;
using System.Net;

namespace NetworkPortScanner.Services;

public record ScanResult(string IpAddress, int Port, bool IsOpen, string ServiceGuess, long LatencyMs);

public class PortScannerService
{
    private static readonly Dictionary<int, string> KnownServices = new()
    {
        {21,"FTP"},{22,"SSH"},{23,"Telnet"},{25,"SMTP"},{53,"DNS"},{80,"HTTP"},
        {110,"POP3"},{143,"IMAP"},{443,"HTTPS"},{3306,"MySQL"},{5432,"PostgreSQL"},
        {6379,"Redis"},{27017,"MongoDB"},{3389,"RDP"},{8080,"HTTP-Alt"}
    };

    public async Task<List<ScanResult>> ScanAsync(string ipRange, int[] ports, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var results = new List<ScanResult>();
        var ips = ExpandIpRange(ipRange);
        int total = ips.Count * ports.Length;
        int done = 0;

        var tasks = ips.SelectMany(ip => ports.Select(port => ScanPortAsync(ip, port, ct)));
        await foreach (var result in ExecuteParallel(tasks, 50, ct))
        {
            results.Add(result);
            progress?.Report(++done * 100 / total);
        }
        return results.Where(r => r.IsOpen).OrderBy(r => r.IpAddress).ThenBy(r => r.Port).ToList();
    }

    private static async Task<ScanResult> ScanPortAsync(string ip, int port, CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(IPAddress.Parse(ip), port, ct).AsTask().WaitAsync(TimeSpan.FromMilliseconds(500), ct);
            sw.Stop();
            return new ScanResult(ip, port, true, KnownServices.GetValueOrDefault(port, "Unknown"), sw.ElapsedMilliseconds);
        }
        catch { return new ScanResult(ip, port, false, "", sw.ElapsedMilliseconds); }
    }

    private static List<string> ExpandIpRange(string range)
    {
        if (range.Contains('/'))
        {
            var parts = range.Split('/');
            var baseIp = IPAddress.Parse(parts[0]).GetAddressBytes();
            var mask = int.Parse(parts[1]);
            var results = new List<string>();
            for (int i = 1; i < Math.Min(254, (int)Math.Pow(2, 32 - mask)); i++)
            {
                var ip = (byte[])(baseIp.Clone());
                ip[3] = (byte)i;
                results.Add(string.Join(".", ip));
            }
            return results;
        }
        return new List<string> { range };
    }

    private static async IAsyncEnumerable<ScanResult> ExecuteParallel(IEnumerable<Task<ScanResult>> tasks, int concurrency, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var running = new List<Task<ScanResult>>();
        foreach (var task in tasks)
        {
            running.Add(task);
            if (running.Count >= concurrency)
            {
                var done = await Task.WhenAny(running);
                running.Remove(done);
                yield return await done;
            }
        }
        foreach (var t in running) yield return await t;
    }
}
