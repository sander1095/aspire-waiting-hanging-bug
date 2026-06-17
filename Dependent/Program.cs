// Simulates a service that depends on the database being ready before it starts.
// WaitFor(database) in the AppHost delays startup until 'database' is Running.
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
AppDomain.CurrentDomain.ProcessExit += (_, _) => cts.Cancel();

Console.WriteLine("Dependent: started (database setup is done).");
try
{
    var tick = 0;
    while (!cts.IsCancellationRequested)
    {
        Console.WriteLine($"Dependent: heartbeat #{++tick}");
        await Task.Delay(TimeSpan.FromSeconds(5), cts.Token);
    }
}
catch (OperationCanceledException) { }

Console.WriteLine("Dependent: stopped.");
