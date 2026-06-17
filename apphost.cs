#:sdk Aspire.AppHost.Sdk@13.4.5+73114e86c64aeb9f3f3c7da8e37df1ae4281b27e

// Reproduces: ExecuteCommandAsync("stop") hangs when a ProjectResource is in Finished state.
// See: https://github.com/microsoft/aspire/issues/<XXX>
//
// Resources
//   longrunning — runs indefinitely                                  → stop works ✓
//   database    — explicit start; runs 5 s then exits (→ Finished)   → stop works ✓
//   dependent   — WaitFor(database) -> unless database is started, this never stops X
//   orchestrator — dummy resource (no process); hosts the command
//
// Steps to reproduce
//   1. aspire start
//   2. Use the "stop all" command
//   5. Observe in the command output:
//        ✓ "longrunning stop returned"  — appears quickly
//        ✓ "database stop returned"     — appears quickly (Even though it wasn't running, it still returns after being asked to stop
//        ✗ dependent   — WaitFor(database) -> unless database is started, this never stops
//        ✗ "All resources stopped"      — NEVER appears (Task.WhenAll blocks forever)
//
// Expected: stop on a resource waiting on another resource succeeds and it stops waiting and shuts down.

using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var builder = DistributedApplication.CreateBuilder(args);

var longRunning = builder.AddProject("longrunning", "LongRunning/LongRunning.csproj");

// Explicit start — simulates a database setup step (migration, bacpac import, etc.)
var database = builder.AddProject("database", "Database/Database.csproj")
    .WithExplicitStart();

// Starts only after database is Running. Once started, runs until stopped.
var dependent = builder.AddProject("dependent", "Dependent/Dependent.csproj")
    .WaitFor(database);

// Dummy resource — no process, just a command host in the dashboard.
var orchestrator = builder.AddResource(new OrchestratorResource("orchestrator"))
    .WithCommand(
        name: "stop-all",
        displayName: "Stop All",
        executeCommand: async context =>
        {
            var commands = context.ServiceProvider.GetRequiredService<ResourceCommandService>();
            var ct = context.CancellationToken;

            context.Logger.LogInformation("Stopping all resources concurrently...");

            var stopLongRunning = StopAndLog(commands, longRunning.Resource, "longrunning", context.Logger, ct);
            var stopDatabase = StopAndLog(commands, database.Resource, "database", context.Logger, ct);
            var stopDependent = StopAndLog(commands, dependent.Resource, "dependent", context.Logger, ct);

            // BUG: stopDatabase never completes and WhenAll hangs because stopDependent never returns as database isn't started
            await Task.WhenAll(stopLongRunning, stopDatabase, stopDependent);

            // Never reached
            context.Logger.LogInformation("All resources stopped (this line is never reached).");
            return CommandResults.Success("All resources stopped.");
        },
        commandOptions: new CommandOptions
        {
            UpdateState = _ => ResourceCommandState.Enabled,
            IconName = "Stop",
            IconVariant = IconVariant.Filled,
            Description = "Stops all resources. Hangs if 'dependent' is in Waiting state (bug repro)."
        });

builder.Build().Run();

static async Task StopAndLog(
    ResourceCommandService commands,
    IResource resource,
    string name,
    ILogger logger,
    CancellationToken ct)
{
    await commands.ExecuteCommandAsync(resource, "stop", ct);
    logger.LogInformation("'{Name}' stop returned.", name);
}

// Dummy resource — no process, only exists to host dashboard commands.
sealed class OrchestratorResource(string name) : Resource(name);
