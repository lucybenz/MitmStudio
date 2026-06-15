using System.Diagnostics;
using System.Text.Json;
using MitmStudio.App.Models;

namespace MitmStudio.App.Services;

public static class ExternalHookService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = false,
        PropertyNameCaseInsensitive = true
    };

    public static async Task<ExternalHookResponse?> RunRequestHookAsync(string command, ExternalHookRequest request)
    {
        return (await RunRequestHookDetailedAsync(command, request)).Response;
    }

    public static async Task<ExternalHookResponse?> RunResponseHookAsync(string command, ExternalHookRequest request)
    {
        return (await RunResponseHookDetailedAsync(command, request)).Response;
    }

    public static async Task<HookExecutionResult> RunRequestHookDetailedAsync(string command, ExternalHookRequest request)
    {
        return await RunHookAsync(command, request);
    }

    public static async Task<HookExecutionResult> RunResponseHookDetailedAsync(string command, ExternalHookRequest request)
    {
        return await RunHookAsync(command, request);
    }

    private static async Task<HookExecutionResult> RunHookAsync(string command, ExternalHookRequest request)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return new HookExecutionResult();
        }

        var stopwatch = Stopwatch.StartNew();
        var startInfo = new ProcessStartInfo
        {
            FileName = "powershell",
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("-NoProfile");
        startInfo.ArgumentList.Add("-ExecutionPolicy");
        startInfo.ArgumentList.Add("Bypass");
        startInfo.ArgumentList.Add("-Command");
        startInfo.ArgumentList.Add(command);

        try
        {
            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return new HookExecutionResult
                {
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    Error = "Process could not be started."
                };
            }

            await process.StandardInput.WriteAsync(JsonSerializer.Serialize(request, Options));
            process.StandardInput.Close();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            var waitTask = process.WaitForExitAsync();
            var completed = await Task.WhenAny(waitTask, Task.Delay(TimeSpan.FromSeconds(10)));
            if (completed != waitTask)
            {
                try { process.Kill(); } catch { }
                return new HookExecutionResult
                {
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    TimedOut = true,
                    Error = "Hook timed out after 10 seconds."
                };
            }

            var output = await outputTask;
            var error = await errorTask;
            if (process.ExitCode != 0)
            {
                return new HookExecutionResult
                {
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    Error = string.IsNullOrWhiteSpace(error) ? $"Hook exited with code {process.ExitCode}." : error.Trim()
                };
            }

            if (string.IsNullOrWhiteSpace(output))
            {
                return new HookExecutionResult
                {
                    DurationMs = stopwatch.ElapsedMilliseconds,
                    Success = true
                };
            }

            return new HookExecutionResult
            {
                DurationMs = stopwatch.ElapsedMilliseconds,
                Success = true,
                Response = JsonSerializer.Deserialize<ExternalHookResponse>(output, Options)
            };
        }
        catch (Exception ex)
        {
            return new HookExecutionResult
            {
                DurationMs = stopwatch.ElapsedMilliseconds,
                Error = ex.Message
            };
        }
    }
}
