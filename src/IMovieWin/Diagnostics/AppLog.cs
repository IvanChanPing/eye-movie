using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Net.Http;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace IMovieWin.Diagnostics;

/// <summary>
/// Purpose: one log for the app. Every line goes to a local file
/// (%LOCALAPPDATA%\EyeMovie\logs\app.log, or EYEMOVIE_LOG if set) and is also
/// uploaded in the background to the developer's log collector (when the
/// build was given one) so the developer can
/// read it without the user sending anything.
/// Contract: never blocks or throws into the UI. The upload queue is bounded
/// (oldest lines dropped) and lines are capped at 2000 chars. Set
/// EYEMOVIE_NO_UPLOAD=1 to keep logs local only.
/// </summary>
public static class AppLog
{
    /// <summary>Upload address, baked in at build time from the LogEndpoint MSBuild property
    /// (CI secret). Empty in local/source builds, which then keep logs local only.</summary>
    private static readonly string Endpoint = typeof(AppLog).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .FirstOrDefault(a => a.Key == "LogEndpoint")?.Value ?? "";
    private static readonly object FileGate = new();
    private static readonly Channel<string> Pending = Channel.CreateBounded<string>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

    public static string FilePath { get; }

    static AppLog()
    {
        var custom = Environment.GetEnvironmentVariable("EYEMOVIE_LOG");
        if (!string.IsNullOrEmpty(custom))
        {
            FilePath = custom;
        }
        else
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EyeMovie", "logs");
            Directory.CreateDirectory(dir);
            FilePath = Path.Combine(dir, "app.log");
        }
        if (Endpoint.Length > 0 && Environment.GetEnvironmentVariable("EYEMOVIE_NO_UPLOAD") != "1") _ = Task.Run(UploadLoop);
    }

    public static void Info(string area, string message) => Write("I", area, message);

    public static void Error(string area, Exception? ex) => Write("E", area, ex?.ToString() ?? "(no exception object)");

    private static void Write(string level, string area, string message)
    {
        var line = $"{DateTime.UtcNow:O} {level} {area}: {message}";
        if (line.Length > 2000) line = line[..2000];
        try
        {
            lock (FileGate) File.AppendAllText(FilePath, line + Environment.NewLine);
        }
        catch (IOException) { /* file locked/full: the uploaded copy still carries the line */ }
        catch (UnauthorizedAccessException) { }
        Pending.Writer.TryWrite(line);
    }

    private static async Task UploadLoop()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var device = $"windows-{Environment.OSVersion.Version}";
        var batch = new List<string>();
        while (await Pending.Reader.WaitToReadAsync())
        {
            batch.Clear();
            while (batch.Count < 200 && Pending.Reader.TryRead(out var line)) batch.Add(line);
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
                {
                    Content = new StringContent(string.Join("\n", batch)),
                };
                request.Headers.Add("X-Device", device);
                using var _ = await http.SendAsync(request);
            }
            catch (HttpRequestException) { /* offline: lines are still in the local file */ }
            catch (TaskCanceledException) { }
            await Task.Delay(1000);
        }
    }
}
