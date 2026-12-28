using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;

namespace PokemonHelper;

internal sealed record ReleaseAsset(Version Version, Uri Download, long Size, string Digest)
{
    internal const string Releases = "https://github.com/seitenshiv2/PokemonHelper/releases";
    internal static ReleaseAsset? Parse(JsonElement release, Version current)
    {
        if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean())
            return null;
        var tag = release.GetProperty("tag_name").GetString();
        if (tag == null || !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || tag != "v" + version || version <= current)
            return null;
        var expected = $"{Releases}/download/{tag}/PokemonHelper.exe";
        foreach (var file in release.GetProperty("assets").EnumerateArray())
        {
            if (file.GetProperty("name").GetString() != "PokemonHelper.exe" ||
                file.GetProperty("state").GetString() != "uploaded" ||
                file.GetProperty("browser_download_url").GetString() != expected)
                continue;
            var digest = file.GetProperty("digest").GetString();
            if (digest is not { Length: 71 } || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
                !digest[7..].All(Uri.IsHexDigit) || !file.GetProperty("size").TryGetInt64(out long size) ||
                size is <= 0 or > 1073741824)
                continue;
            return new(version, new Uri(expected), size, digest[7..]);
        }
        return null;
    }

    internal void Verify(Stream source)
    {
        source.Position = 0;
        if (source.Length != Size || !Convert.ToHexString(SHA256.HashData(source)).Equals(Digest, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Release integrity check failed.");
    }

    internal async Task DownloadTo(Stream destination, CancellationToken token)
    {
        using var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        using var response = await client.GetAsync(Download, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != "https" || response.Content.Headers.ContentLength is long length && length != Size)
            throw new InvalidDataException("Unexpected release response.");
        using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        var buffer = new byte[81920];
        while (true)
        {
            int n = await input.ReadAsync(buffer, token).ConfigureAwait(false);
            if (n == 0)
                break;
            if (destination.Position + n > Size)
                throw new InvalidDataException("Oversized download.");
            await destination.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
        }
        await destination.FlushAsync(token).ConfigureAwait(false);
        Verify(destination);
    }

    internal void Install(string staged, string executable, string backup)
    {
        using var file = File.Open(staged, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        Verify(file);
        // Rename the running Windows image without truncating it. Both paths
        // stay on the same volume. Never overwrite an unrelated backup.
        File.Move(executable, backup);
        try
        {
            File.Move(staged, executable);
        }
        catch
        {
            if (!File.Exists(executable))
                File.Move(backup, executable);
            throw;
        }
    }
}

partial class PanelWindow
{
    string updateStatus = "";
    readonly CancellationTokenSource updateStop = new();
    ReleaseAsset? pending;
    string? stagedFile;
    bool checking;
    static string? Standalone()
    {
        // A framework-dependent run may be hosted by dotnet.exe. Only the
        // self-extracting distribution has an app base separate from its EXE.
        var exe = Environment.ProcessPath;
        if (exe == null || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
           Path.GetFileName(exe).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase) ||
           string.Equals(Path.GetDirectoryName(exe), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), StringComparison.OrdinalIgnoreCase))
            return null;
        return exe;
    }
    void UpdateButton()
    {
        if (checking)
            return;
        if (pending != null)
        {
            if (MessageBox.Show(this, "Cancel installation and discard the downloaded update?", "Pokémon Helper", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;
            pending = null;
            DiscardStage();
        }
        updateStatus = "";
        Render();
    }
    void DiscardStage()
    {
        if (stagedFile == null)
            return;
        try
        {
            File.Delete(stagedFile);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        stagedFile = null;
    }
    void ApplyUpdate()
    {
        updateStop.Cancel();
        try
        {
            if (pending != null && stagedFile != null && Standalone() is { } exe)
            {
                if (!Version.TryParse(FileVersionInfo.GetVersionInfo(exe).FileVersion, out var disk) || disk != typeof(Program).Assembly.GetName().Version)
                    return;
                var backup = exe + "." + typeof(Program).Assembly.GetName().Version + ".previous";
                pending.Install(stagedFile, exe, backup);
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            MessageBox.Show("The update could not be installed. Check the app folder or download the latest release from GitHub.", "Pokémon Helper");
        }
        finally { DiscardStage(); }
    }
    async Task CheckUpdate()
    {
        if (checking)
            return;
        try
        {
            if (pending != null)
            {
                UpdateButton();
                return;
            }
            checking = true;
            updateStatus = "Checking GitHub…";
            Render();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(updateStop.Token);
            timeout.CancelAfter(TimeSpan.FromMinutes(15));
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("PokemonHelper/2.9.2");
            using var result = await client.GetAsync("https://api.github.com/repos/seitenshiv2/PokemonHelper/releases/latest", updateStop.Token);
            result.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await result.Content.ReadAsStringAsync(updateStop.Token));
            var asset = ReleaseAsset.Parse(json.RootElement, typeof(Program).Assembly.GetName().Version!);
            if (closed)
                return;
            if (asset == null)
            {
                var tag = json.RootElement.GetProperty("tag_name").GetString();
                updateStatus = Version.TryParse(tag?.TrimStart('v'), out var latest) && latest <= typeof(Program).Assembly.GetName().Version
                    ? "You're up to date · dismiss" : "No verified update available · dismiss";
                return;
            }
            if (Standalone() is not { } exe)
            {
                updateStatus = "";
                if (MessageBox.Show(this, $"Version {asset.Version} is available. Open GitHub to download the ZIP?", "Pokémon Helper", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                    Process.Start(new ProcessStartInfo(ReleaseAsset.Releases + "/latest") { UseShellExecute = true });
                return;
            }
            if (MessageBox.Show(this, $"Download {asset.Version} ({asset.Size / 1000000d:0} MB) and install when you close Pokémon Helper? Your current EXE will be kept as a backup.", "Pokémon Helper", MessageBoxButton.YesNo) != MessageBoxResult.Yes)
            {
                updateStatus = "";
                return;
            }
            var temp = exe + "." + Guid.NewGuid().ToString("N") + ".download";
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Delete, 81920, true))
            {
                stagedFile = temp;
                updateStatus = $"Downloading {asset.Version}…";
                Render();
                await asset.DownloadTo(file, timeout.Token);
            }
            if (closed)
            {
                DiscardStage();
                return;
            }
            pending = asset;
            updateStatus = $"{asset.Version} ready · installs on exit · cancel";
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            DiscardStage();
            updateStatus = "Update failed · click ↓ to retry";
        }
        finally { checking = false; if (!closed) Render(); }
    }
}
