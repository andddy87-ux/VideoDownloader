using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;

namespace VideoDownloader.Core;

public sealed class ProcessResult
{
    public int    ExitCode { get; init; }
    public string Stdout   { get; init; } = string.Empty;
    public string Stderr   { get; init; } = string.Empty;
    public bool   Success  => ExitCode == 0;
}

public sealed class ProcessRunner
{
    private readonly ILogger<ProcessRunner> _log;

    public ProcessRunner(ILogger<ProcessRunner> log) => _log = log;

    public async Task<ProcessResult> RunAsync(
        string                executable,
        IReadOnlyList<string> args,
        Action<string>?       onStdout = null,
        Action<string>?       onStderr = null,
        CancellationToken     ct       = default)
    {
        var argLine = BuildArgLine(args);
        _log.LogDebug("Exec: {Exe} {Args}", executable, argLine);

        var psi = new ProcessStartInfo
        {
            FileName               = executable,
            Arguments              = argLine,
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            CreateNoWindow         = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding  = Encoding.UTF8,
        };

        using var proc  = new Process { StartInfo = psi };
        var sbOut       = new StringBuilder();
        var sbErr       = new StringBuilder();

        proc.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            sbOut.AppendLine(e.Data);
            try { onStdout?.Invoke(e.Data); }
            catch (Exception ex) { _log.LogWarning(ex, "OutputDataReceived handler error"); }
        };
        proc.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            sbErr.AppendLine(e.Data);
            try { onStderr?.Invoke(e.Data); }
            catch (Exception ex) { _log.LogWarning(ex, "ErrorDataReceived handler error"); }
        };

        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        await using var reg = ct.Register(() =>
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); }
            catch { /* already gone */ }
        });

        await proc.WaitForExitAsync(ct).ConfigureAwait(false);

        return new ProcessResult
        {
            ExitCode = proc.ExitCode,
            Stdout   = sbOut.ToString(),
            Stderr   = sbErr.ToString()
        };
    }

    private static string BuildArgLine(IReadOnlyList<string> args)
    {
        var parts = new string[args.Count];
        for (var i = 0; i < args.Count; i++)
        {
            var a = args[i];
            parts[i] = (a.Contains(' ') || a.Contains('"') || a.Length == 0)
                ? $"\"{a.Replace("\\", "\\\\").Replace("\"", "\\\"")}\""
                : a;
        }
        return string.Join(' ', parts);
    }
}
