// Simulates a database setup step (e.g. schema migration, bacpac import).
// Has WithExplicitStart() in the AppHost — must be started manually from the dashboard.
// Runs for a few seconds then exits cleanly, leaving the resource in Finished state.

Console.WriteLine("Database: setup started.");
await Task.Delay(TimeSpan.FromSeconds(5));
Console.WriteLine("Database: setup complete, exiting.");
