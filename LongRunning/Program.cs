// Simulates a long-running service that Aspire can stop normally.
// Aspire sends SIGTERM / Ctrl+C to stop the process; we respond gracefully.

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => cts.Cancel();

Console.WriteLine("LongRunning: started, will run until stopped.");
try
{
    var tick = 0;
    while (!cts.IsCancellationRequested)
    {
        Console.WriteLine($"LongRunning: heartbeat #{++tick}");
        await Task.Delay(TimeSpan.FromSeconds(5), cts.Token);
    }
}
catch (OperationCanceledException) { }

Console.WriteLine("LongRunning: received stop signal, shutting down cleanly.");
