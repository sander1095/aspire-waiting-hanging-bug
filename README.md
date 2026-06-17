# Aspire Bug Repro: `ExecuteCommandAsync("stop")` hangs on a resource in Waiting state

Reproduces a bug where calling `ResourceCommandService.ExecuteCommandAsync(resource, "stop", ct)`
on a `ProjectResource` that is waiting for another resource (via `WaitFor`) never completes,
causing `Task.WhenAll` to hang indefinitely.

## Bug summary

When a resource has `WaitFor(otherResource)` and `otherResource` has never been started
(e.g. it has `WithExplicitStart()`), the dependent resource sits in a **Waiting** state.
Sending a `"stop"` command to it via `ResourceCommandService` returns a task that never
completes. Any code that awaits that task — including `Task.WhenAll` — blocks forever.

**Expected:** stopping a Waiting resource should succeed immediately (transition it out of
the waiting state and mark it stopped).

## Resources

| Resource | Project | Behaviour |
|---|---|---|
| `longrunning` | `LongRunning/` | Runs indefinitely. Stop works normally. |
| `database` | `Database/` | `WithExplicitStart()` — must be started manually. Runs ~5 s then exits. |
| `dependent` | `Dependent/` | `WaitFor(database)` — waits for database before starting. Stop **hangs** when database has not been started. |
| `orchestrator` | _(none — dummy resource)_ | No process. Hosts the "Stop All" dashboard command. |

## Steps to reproduce

1. Start the app:
   ```
   aspire start
   ```

2. Open the dashboard and find the **orchestrator** resource.

3. Click the **Stop All** command button (do **not** manually start `database` first —
   leave `dependent` in its Waiting state).

4. Observe the command output:

   | Log line | Appears? |
   |---|---|
   | `'longrunning' stop returned` | Yes — quickly |
   | `'database' stop returned` | Yes — quickly (not started, but stop still returns) |
   | `'dependent' stop returned` | **No — hangs forever** |
   | `All resources stopped` | **No — Task.WhenAll blocks** |

## Expected behaviour

All three `stop returned` lines should appear, and `All resources stopped` should follow.
Stopping a resource that is waiting for a dependency should be a no-op (or cancel the wait)
and return immediately.
