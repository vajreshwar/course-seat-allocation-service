using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace CourseWaitlist.E2E.Tests;

/// <summary>
/// Runs the real API as a separate process, listening on a real TCP port. No in-memory test server is involved,
/// so these tests exercise the same host, middleware and configuration a reviewer runs with <c>dotnet run</c>.
/// </summary>
internal sealed class LiveApi : IAsyncDisposable
{
    private static readonly TimeSpan StartupLimit = TimeSpan.FromSeconds(60);

    private readonly Process _process;

    private LiveApi(Process process, Uri baseAddress)
    {
        _process = process;
        BaseAddress = baseAddress;
        Http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(15) };
    }

    /// <summary>The address the process listens on, for example http://127.0.0.1:52341/.</summary>
    public Uri BaseAddress { get; }

    /// <summary>A client that talks to the process over the network.</summary>
    public HttpClient Http { get; }

    /// <summary>
    /// Starts the API in the given environment and waits until its liveness endpoint answers.
    /// <paramref name="settings"/> are passed as configuration overrides (for example <c>Offering__Capacity</c>).
    /// </summary>
    public static async Task<LiveApi> StartAsync(string environment, IReadOnlyDictionary<string, string> settings)
    {
        var port = FreeTcpPort();
        var startInfo = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = AppContext.BaseDirectory,
        };
        startInfo.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "SeatAllocation.WebApi.dll"));
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = environment;
        startInfo.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        foreach (var (key, value) in settings)
        {
            startInfo.Environment[key] = value;
        }

        var process = Process.Start(startInfo) ?? throw new InvalidOperationException("The API process did not start.");
        // Drain the output so the child never blocks on a full pipe.
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var api = new LiveApi(process, new Uri($"http://127.0.0.1:{port}/"));
        try
        {
            await api.WaitUntilLiveAsync();
            return api;
        }
        catch
        {
            await api.DisposeAsync();
            throw;
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        if (!_process.HasExited)
        {
            _process.Kill(entireProcessTree: true);
            await _process.WaitForExitAsync();
        }

        _process.Dispose();
    }

    private async Task WaitUntilLiveAsync()
    {
        var deadline = DateTime.UtcNow + StartupLimit;
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited)
            {
                throw new InvalidOperationException($"The API exited during startup with code {_process.ExitCode}.");
            }

            try
            {
                using var response = await Http.GetAsync("/health/live");
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Not listening yet; poll again.
            }

            // Real-network polling for process startup. This is E2E, not a unit test, so a real delay is intended.
            await Task.Delay(TimeSpan.FromMilliseconds(200));
        }

        throw new TimeoutException("The API did not become live in time.");
    }

    private static int FreeTcpPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }
}
