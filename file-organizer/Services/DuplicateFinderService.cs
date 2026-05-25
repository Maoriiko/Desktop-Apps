using System.IO;
using System.Security.Cryptography;

namespace FileOrganizer.Services;

public record DuplicateGroup(string Hash, long SizeBytes, List<string> Files);

public class DuplicateFinderService
{
    public async Task<List<DuplicateGroup>> FindDuplicatesAsync(string folderPath, IProgress<int>? progress = null, CancellationToken ct = default)
    {
        var files = Directory.GetFiles(folderPath, "*", SearchOption.AllDirectories);
        var hashMap = new Dictionary<string, List<string>>();
        int done = 0;

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var hash = await ComputeHashAsync(file, ct);
                if (!hashMap.ContainsKey(hash)) hashMap[hash] = new();
                hashMap[hash].Add(file);
            }
            catch { /* skip locked files */ }
            progress?.Report(++done * 100 / files.Length);
        }

        return hashMap
            .Where(kvp => kvp.Value.Count > 1)
            .Select(kvp => new DuplicateGroup(kvp.Key, new FileInfo(kvp.Value[0]).Length, kvp.Value))
            .OrderByDescending(g => g.SizeBytes * (g.Files.Count - 1))
            .ToList();
    }

    private static async Task<string> ComputeHashAsync(string path, CancellationToken ct)
    {
        using var sha = SHA256.Create();
        await using var stream = File.OpenRead(path);
        var hash = await sha.ComputeHashAsync(stream, ct);
        return Convert.ToHexString(hash);
    }

    public long GetReclaimableBytes(List<DuplicateGroup> groups)
        => groups.Sum(g => g.SizeBytes * (g.Files.Count - 1));
}
