using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace UtubeRest.Service
{
    public sealed record CommandExecutionResult(int ExitCode, string Output, string Error);

    /// <summary>How a streamed command ended; its output went to the caller line by line.</summary>
    public sealed record CommandOutcome(int ExitCode, string Error, bool TimedOut);

    public class OsService
    {
        private static readonly TimeSpan CommandTimeout = TimeSpan.FromMinutes(10);

        /// <summary>How long an interrupted command may take to finish before it is killed.</summary>
        private static readonly TimeSpan InterruptGrace = TimeSpan.FromSeconds(5);

        public static string RunUnixCommand(string command)
        {
            using var process = new Process();
            process.StartInfo.FileName = "/bin/bash";
            process.StartInfo.ArgumentList.Add("-c");
            process.StartInfo.ArgumentList.Add(command);
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;

            process.Start();

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();

            return output;
        }

        public async static Task<string> RunUnixCommandAsync(string command)
        {
            var result = await RunUnixCommandWithResultAsync(command);
            return result.Output;
        }

        public async static Task RunUnixCommandAsync(string command, StreamWriter outputStreamWriter, StreamWriter errorStreamWriter)
        {
            outputStreamWriter.AutoFlush = true;
            errorStreamWriter.AutoFlush = true;

            await RunUnixCommandStreamingAsync(
                command,
                line => outputStreamWriter.WriteLineAsync(line),
                line => errorStreamWriter.WriteLineAsync(line));
        }

        /// <summary>
        /// Runs a command, passing each output line on as it comes. Returns how it ended: exit code,
        /// all of stderr, and whether the time limit (default 10 minutes) killed it.
        /// A cancel by the caller stops the command (interrupt first, then kill) and is thrown again.
        /// </summary>
        public async static Task<CommandOutcome> RunUnixCommandStreamingAsync(
            string command,
            Func<string, Task> onOutput,
            Func<string, Task>? onError = null,
            CancellationToken cancellationToken = default,
            TimeSpan? timeout = null)
        {
            Console.WriteLine("Launch command");

            var errorBuilder = new StringBuilder();

            using var process = new Process();
            process.StartInfo.FileName = "/bin/bash";
            process.StartInfo.ArgumentList.Add("-c");
            process.StartInfo.ArgumentList.Add(command);
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;

            using var timeoutSignal = new CancellationTokenSource(timeout ?? CommandTimeout);
            using var stopSignal = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSignal.Token);

            process.Start();

            try
            {
                await Task.WhenAll(
                    process.WaitForExitAsync(stopSignal.Token),
                    PumpReaderAsync(process.StandardOutput, onOutput, stopSignal.Token),
                    PumpReaderAsync(
                        process.StandardError,
                        async line =>
                        {
                            errorBuilder.AppendLine(line);
                            if (onError is not null)
                            {
                                await onError(line);
                            }
                        },
                        stopSignal.Token));
            }
            catch (OperationCanceledException)
            {
                await StopAsync(process);

                cancellationToken.ThrowIfCancellationRequested();
                if (!timeoutSignal.IsCancellationRequested)
                {
                    throw;
                }

                return new CommandOutcome(-1, errorBuilder.ToString(), TimedOut: true);
            }

            return new CommandOutcome(process.ExitCode, errorBuilder.ToString(), TimedOut: false);
        }

        public async static Task<CommandExecutionResult> RunUnixCommandWithResultAsync(
            string command,
            CancellationToken cancellationToken = default)
        {
            var outputBuilder = new StringBuilder();
            var errorBuilder = new StringBuilder();

            using var process = new Process();
            process.StartInfo.FileName = "/bin/bash";
            process.StartInfo.ArgumentList.Add("-c");
            process.StartInfo.ArgumentList.Add(command);
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;

            using var timeoutSignal = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSignal.CancelAfter(CommandTimeout);

            process.Start();

            try
            {
                await Task.WhenAll(
                    process.WaitForExitAsync(timeoutSignal.Token),
                    PumpReaderAsync(
                        process.StandardOutput,
                        line =>
                        {
                            outputBuilder.AppendLine(line);
                            return Task.CompletedTask;
                        },
                        timeoutSignal.Token),
                    PumpReaderAsync(
                        process.StandardError,
                        line =>
                        {
                            errorBuilder.AppendLine(line);
                            return Task.CompletedTask;
                        },
                        timeoutSignal.Token));
            }
            catch (OperationCanceledException)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }

                throw;
            }

            return new CommandExecutionResult(process.ExitCode, outputBuilder.ToString(), errorBuilder.ToString());
        }

        /// <summary>
        /// Interrupts the command, as Ctrl+C does, so yt-dlp can save its cookies, and kills it if it does not end.
        /// bash replaces itself with a single command, so the signal reaches yt-dlp.
        /// </summary>
        private static async Task StopAsync(Process process)
        {
            if (process.HasExited)
            {
                return;
            }

            if (!OperatingSystem.IsWindows())
            {
                _ = SendSignal(process.Id, InterruptSignal);
                using var grace = new CancellationTokenSource(InterruptGrace);
                try
                {
                    // Keep reading: a command blocked on a full pipe cannot end.
                    await Task.WhenAll(
                        PumpReaderAsync(process.StandardOutput, null, grace.Token),
                        PumpReaderAsync(process.StandardError, null, grace.Token),
                        process.WaitForExitAsync(grace.Token));
                    return;
                }
                catch (OperationCanceledException)
                {
                }
            }

            process.Kill(entireProcessTree: true);
        }

        private const int InterruptSignal = 2;

        [DllImport("libc", EntryPoint = "kill")]
        private static extern int SendSignal(int processId, int signal);

        private static async Task PumpReaderAsync(
            StreamReader reader,
            Func<string, Task>? onLine,
            CancellationToken cancellationToken)
        {
            while (true)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (line is null)
                {
                    break;
                }

                if (onLine is not null)
                {
                    await onLine(line);
                }
            }
        }
    }
}
