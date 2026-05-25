using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.Fonts;

namespace ImageBatchProcessor.Services;

public record ProcessOptions(int? MaxWidth, int? MaxHeight, int Quality, string? WatermarkText, string OutputFormat);

public class ImageProcessorService
{
    public async Task<int> ProcessBatchAsync(IEnumerable<string> files, string outputDir, ProcessOptions opts, IProgress<(int Done, int Total, string File)>? progress = null)
    {
        Directory.CreateDirectory(outputDir);
        var fileList = files.ToList();
        int done = 0;
        foreach (var file in fileList)
        {
            try
            {
                using var img = await Image.LoadAsync(file);
                if (opts.MaxWidth.HasValue || opts.MaxHeight.HasValue)
                    img.Mutate(x => x.Resize(new ResizeOptions
                    {
                        Mode = ResizeMode.Max,
                        Size = new Size(opts.MaxWidth ?? int.MaxValue, opts.MaxHeight ?? int.MaxValue)
                    }));
                var outName = Path.GetFileNameWithoutExtension(file) + "." + opts.OutputFormat.ToLower();
                await img.SaveAsync(Path.Combine(outputDir, outName));
                progress?.Report((++done, fileList.Count, file));
            }
            catch { /* skip bad files */ }
        }
        return done;
    }
}
