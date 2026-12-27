using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace PokemonHelper;

// Local GIF playback only. Composite partial frames and respect GIF disposal.
internal static class Sprites
{
    record Clip(BitmapSource[] Frames, int[] Durations);
    static readonly Dictionary<string, Clip> cache = new();
    static readonly string root = Path.Combine(AppContext.BaseDirectory, "Sprites");
    static readonly string[] names = Mon.Rows("dex").Take(807).Select(r => r[1]).ToArray();

    static readonly string preference = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PokemonHelper", "animations-off");
    public static bool Animated { get; private set; } = !File.Exists(preference);

    public static bool Toggle()
    {
        try
        {
            if (Animated)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(preference)!);
                File.WriteAllText(preference, "");
            }
            else
                File.Delete(preference);
            Animated = !Animated;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    static int Number(BitmapMetadata? data, string key, int fallback = 0)
    {
        try
        {
            return data?.GetQuery(key) is object value ? Convert.ToInt32(value) : fallback;
        }
        catch (NotSupportedException) { return fallback; }
    }

    static Clip Load(string file)
    {
        if (cache.TryGetValue(file, out var known))
            return known;
        using var stream = File.OpenRead(file);
        if (stream.Length > 8_000_000)
            throw new InvalidDataException();
        var decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        int width = Number(decoder.Metadata, "/logscrdesc/Width", decoder.Frames[0].PixelWidth);
        int height = Number(decoder.Metadata, "/logscrdesc/Height", decoder.Frames[0].PixelHeight);
        if (width is < 1 or > 512 || height is < 1 or > 512 || decoder.Frames.Count > 300 ||
            (long)width * height * decoder.Frames.Count > 5_100_000)
            throw new InvalidDataException();
        var frames = new List<BitmapSource>();
        var delays = new List<int>();
        int stride = width * 4;
        byte[] canvas = new byte[stride * height];
        foreach (var frame in decoder.Frames)
        {
            var meta = frame.Metadata as BitmapMetadata;
            int x = Number(meta, "/imgdesc/Left"), y = Number(meta, "/imgdesc/Top");
            int w = frame.PixelWidth, h = frame.PixelHeight, disposal = Number(meta, "/grctlext/Disposal");
            if (x + w > width || y + h > height)
                throw new InvalidDataException();
            var previous = disposal == 3 ? (byte[])canvas.Clone() : null;
            var pixels = new byte[w * h * 4];
            new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0).CopyPixels(pixels, w * 4, 0);
            for (int row = 0; row < h; row++)
                for (int col = 0; col < w; col++)
                {
                    int i = 4 * (row * w + col);
                    if (pixels[i + 3] > 0)
                        Buffer.BlockCopy(pixels, i, canvas, (row + y) * stride + 4 * (x + col), 4);
                }
            var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, canvas, stride);
            bitmap.Freeze();
            frames.Add(bitmap);
            delays.Add(Math.Clamp(Number(meta, "/grctlext/Delay", 10) * 10, 20, 10000));
            if (disposal == 2)
                for (int row = 0; row < h; row++)
                    Array.Clear(canvas, (y + row) * stride + 4 * x, w * 4);
            if (previous != null)
                canvas = previous;
        }
        if (cache.Count >= 12)
            cache.Remove(cache.Keys.First());
        return cache[file] = new(frames.ToArray(), delays.ToArray());
    }
    public static void Attach(Image image, Reader.Member member)
    {
        if (member.Egg || !Directory.Exists(root))
            return;
        string[] candidates = member.Id is 10068 or 10073 && File.Exists(Path.Combine(AppContext.BaseDirectory, "party.png"))
            ? [member.Id.ToString(), names[member.Species - 1] + "-mega"]
            : [member.Id.ToString(), names[member.Species - 1], member.Species.ToString()];
        var file = candidates
            .Select(n => Path.Combine(root, n + ".gif")).FirstOrDefault(File.Exists);
        if (file == null)
            return;
        Clip clip;
        try
        {
            clip = Load(file);
        }
        catch (Exception e) when (e is IOException or FormatException or NotSupportedException or ArgumentException
            or InvalidOperationException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            return;
        }
        image.Source = clip.Frames[0];
        if (!Animated || clip.Frames.Length == 1)
            return;
        var timer = new DispatcherTimer(DispatcherPriority.Background);
        int index = 0;
        timer.Interval = TimeSpan.FromMilliseconds(clip.Durations[0]);
        timer.Tick += (_, _) =>
        {
            index = (index + 1) % clip.Frames.Length;
            image.Source = clip.Frames[index];
            timer.Interval = TimeSpan.FromMilliseconds(clip.Durations[index]);
        };
        image.Loaded += (_, _) => timer.Start();
        image.Unloaded += (_, _) => timer.Stop();
    }
}
