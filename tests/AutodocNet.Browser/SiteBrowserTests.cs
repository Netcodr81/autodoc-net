using System.Net;
using System.Net.Sockets;
using AutodocNet.Cli;
using Microsoft.Playwright;
using Xunit;

namespace AutodocNet.Browser;

/// <summary>Exercises generated sites in a browser while blocking nonlocal network requests.</summary>
public sealed class SiteBrowserTests
{
    [Theory]
    [InlineData("BlazorServer")]
    [InlineData("BlazorWasm")]
    [InlineData("BlazorWebAppStatic")]
    [InlineData("BlazorWebAppServer")]
    [InlineData("BlazorWebAppWasm")]
    [InlineData("BlazorWebAppAuto")]
    [InlineData("BlazorWebAppMixed")]
    public async Task EveryFixtureNavigatesOffline(string fixture)
    {
        var root = RepoRoot();
        var output = Path.Combine(Path.GetTempPath(), "autodoc-browser-" + Guid.NewGuid().ToString("N"));
        try
        {
            var project = Path.Combine(root, "tests", "fixtures", fixture, fixture + ".csproj");
            using var stdout = new StringWriter();
            using var stderr = new StringWriter();
            Assert.Equal(0, AutodocNet.Cli.Program.Run(["--project", project, "--output", output], root, stdout, stderr));
            using var server = new StaticServer(output);
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true });
            await using var context = await browser.NewContextAsync();
            var external = new List<string>();
            await context.RouteAsync("**/*", async route =>
            {
                if (route.Request.Url.StartsWith(server.Url, StringComparison.Ordinal)) await route.ContinueAsync();
                else { external.Add(route.Request.Url); await route.AbortAsync(); }
            });
            var page = await context.NewPageAsync();
            await page.GotoAsync(server.Url);
            Assert.True(await page.Locator("nav").CountAsync() > 0);
            Assert.True(await page.Locator("a[href*='graph']").CountAsync() > 0);
            await page.Locator("a[href*='graph']").First.ClickAsync();
            Assert.True(await page.Locator("svg").CountAsync() > 0);
            await page.Locator("button[data-graph='zoom-in']").ClickAsync();
            Assert.Contains("1.2", await page.Locator("#graph-viewport").GetAttributeAsync("transform") ?? "");
            await page.Locator("#graph-filter").SelectOptionAsync("component");
            Assert.True(await page.Locator(".graph-node").CountAsync() > 0);
            await page.Locator(".graph-node").First.ClickAsync();
            await page.WaitForURLAsync(url => !url.Contains("/graphs/"));
            await page.GoBackAsync();
            await page.GoBackAsync();
            Assert.True(await page.Locator("input[type='search'], input[placeholder*='Search']").CountAsync() > 0);
            await page.Locator("#site-search").FillAsync("component");
            await page.Locator("#search-results a").First.WaitForAsync();
            Assert.True(await page.Locator("#search-results a").CountAsync() > 0);
            Assert.Empty(external);
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "autodoc-net.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}

/// <summary>Serves a generated site over loopback for browser tests.</summary>
internal sealed class StaticServer : IDisposable
{
    private readonly HttpListener listener = new();
    private readonly CancellationTokenSource cancellation = new();
    private readonly Task loop;
    public string Url { get; }

    public StaticServer(string root)
    {
        // Ask the OS for an available loopback port before registering the HTTP listener.
        var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();
        Url = $"http://127.0.0.1:{port}/";
        listener.Prefixes.Add(Url);
        listener.Start();
        loop = Task.Run(async () =>
        {
            while (!cancellation.IsCancellationRequested)
            {
                HttpListenerContext context;
                try { context = await listener.GetContextAsync().WaitAsync(cancellation.Token); }
                catch (OperationCanceledException) { break; }
                var path = Uri.UnescapeDataString(context.Request.Url!.AbsolutePath.TrimStart('/'));
                if (path.Length == 0) path = "index.html";
                path = path.Replace('/', Path.DirectorySeparatorChar);
                var file = Path.GetFullPath(Path.Combine(root, path));
                if (!file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(file)) { context.Response.StatusCode = 404; context.Response.Close(); continue; }
                context.Response.ContentType = Path.GetExtension(file) switch { ".js" => "text/javascript", ".css" => "text/css", ".json" => "application/json", ".svg" => "image/svg+xml", _ => "text/html" };
                var bytes = await File.ReadAllBytesAsync(file);
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes);
                context.Response.Close();
            }
        });
    }

    public void Dispose() { cancellation.Cancel(); listener.Stop(); loop.GetAwaiter().GetResult(); listener.Close(); cancellation.Dispose(); }
}
