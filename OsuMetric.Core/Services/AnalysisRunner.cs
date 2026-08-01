using System.Diagnostics;
using System.Text.RegularExpressions;
using OsuMetric.Core.Interfaces;

namespace OsuMetric.Core.Services;

public class AnalysisRunner : IAnalysisRunner
{
    private static readonly Regex ScoreProgressPattern = new(@"\[(\d+)/(\d+)\]", RegexOptions.Compiled);

    public async Task<bool> AnalyzeReplayAsync(Guid scoreId, IProgress<string>? stageProgress = null, CancellationToken cancellationToken = default)
    {
        string? exePath = EngineLocator.FindExporterExePath();
        if (exePath == null)
            return false;

        bool success = false;

        await RunAsync(exePath, $"--analyze-replay {scoreId}", line =>
        {
            if (line.StartsWith("STAGE:"))
                stageProgress?.Report(line["STAGE:".Length..]);
            else if (line == "DONE")
                success = true;
        }, cancellationToken);

        return success;
    }

    public async Task<bool> ReanalyzeAllScoresAsync(IProgress<AnalysisProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        string? exePath = EngineLocator.FindExporterExePath();
        if (exePath == null)
            return false;

        bool success = false;

        await RunAsync(exePath, "", line =>
        {
            var match = ScoreProgressPattern.Match(line);
            if (match.Success)
            {
                int current = int.Parse(match.Groups[1].Value);
                int total = int.Parse(match.Groups[2].Value);
                progress?.Report(new AnalysisProgress("Analysing skills", current, total));
            }
            else if (line.Contains("Export finished"))
            {
                success = true;
            }
        }, cancellationToken);

        return success;
    }

    private static async Task RunAsync(string exePath, string arguments, Action<string> onLine, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(exePath, arguments)
        {
            WorkingDirectory = EngineLocator.FindExportDirectory(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = startInfo };

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) onLine(e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync(cancellationToken);
    }
}
