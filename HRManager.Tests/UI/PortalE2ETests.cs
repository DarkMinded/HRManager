using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using HRManager.Application.Security;
using HRManager.Infrastructure;
using HRManager.Infrastructure.Context;
using HRManager.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Testcontainers.PostgreSql;

namespace HRManager.Tests.UI;

[Trait("Category", "UI")]
public sealed class PortalE2ETests : IClassFixture<PortalE2EFixture>
{
    private readonly PortalE2EFixture _fixture;

    public PortalE2ETests(PortalE2EFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task AdminCanLoginAndManagePositionsThroughPortal()
    {
        await RunWithDiagnosticsAsync(async page =>
        {
            await LoginAsync(page, "admin@example.com", "Admin123!");
            await WaitForPathAsync(page, "/");
            await page.Locator("#job-offers-card").WaitForAsync();
            await page.Locator("#timesheets-card").WaitForAsync();
            await page.Locator("#admin-card").WaitForAsync();
            var versionText = await page.Locator("#webui-version").InnerTextAsync();
            Assert.Matches(@"^Web UI v\d+\.\d+\.\d+$", versionText);
            Assert.Contains("theme-blue", await page.Locator("#job-offers-card").GetAttributeAsync("class"));
            Assert.Contains("theme-green", await page.Locator("#timesheets-card").GetAttributeAsync("class"));
            Assert.Contains("theme-purple", await page.Locator("#admin-card").GetAttributeAsync("class"));
            await page.ClickAsync("#job-offers-card");
            await WaitForPathAsync(page, "/job-offers");
            await page.Locator(".themed-page.theme-blue").WaitForAsync();
            await page.Locator("#positions-card").WaitForAsync();
            Assert.Contains("theme-cyan", await page.Locator("#positions-card").GetAttributeAsync("class"));
            await page.ClickAsync("#positions-card");
            await WaitForPathAsync(page, "/positions");
            await page.Locator(".themed-page.theme-cyan").WaitForAsync();
            await page.GetByText("No positions found.").WaitForAsync();

            await page.ClickAsync("a.btn-primary[href='/positions/new']");
            await WaitForPathAsync(page, "/positions/new");
            await page.FillAsync("#name", "Developer");
            await page.FillAsync("#description", "Builds software");
            await page.FillAsync("#level", "2");
            await page.ClickAsync("button[type=submit]");
            await WaitForPathAsync(page, "/positions");
            await page.GetByText("Developer").WaitForAsync();

            await page.ClickAsync("a.btn-outline-primary");
            await WaitForPathAsync(page, "/edit", endswith: true);
            await page.WaitForFunctionAsync("document.querySelector('#name')?.value === 'Developer'");
            await page.FillAsync("#name", "Senior Developer");
            await page.ClickAsync("button[type=submit]");
            await WaitForPathAsync(page, "/positions");
            await page.GetByText("Senior Developer").WaitForAsync();

            await page.ClickAsync("button.btn-outline-danger");
            await page.GetByText("No positions found.").WaitForAsync();

            await page.ClickAsync("a.btn-outline-secondary[href='/positions/deleted']");
            await WaitForPathAsync(page, "/positions/deleted");
            await page.GetByText("Senior Developer").WaitForAsync();
            await page.ClickAsync("button.btn-outline-success");
            await page.GetByText("No deleted positions.").WaitForAsync();

            await page.ClickAsync("a.btn-secondary[href='/positions']");
            await WaitForPathAsync(page, "/positions");
            await page.GetByText("Senior Developer").WaitForAsync();

            await page.ClickAsync("a.navbar-brand");
            await WaitForPathAsync(page, "/");
            await page.ClickAsync("#admin-card");
            await WaitForPathAsync(page, "/admin");
            await page.ClickAsync("#permissions-card");
            await WaitForPathAsync(page, "/permissions");
            await page.GetByText("Permission management").WaitForAsync();
            await page.GetByText("Groups are permission templates").WaitForAsync();
            await page.GetByText("employee@example.com").WaitForAsync();

            await page.ClickAsync("a[href='/logout']");
            await WaitForPathAsync(page, "/logout");
            await page.ClickAsync("button[type=submit]");
            await WaitForPathAsync(page, "/login");
            await page.GetByText("Sign in").First.WaitForAsync();
        });
    }

    [Fact]
    public async Task ReadOnlyUserIsBlockedFromWriteAndDeletedPages()
    {
        await RunWithDiagnosticsAsync(async page =>
        {
            await LoginAsync(page, "employee@example.com", "Employee123!");
            await WaitForPathAsync(page, "/");
            await page.Locator("#job-offers-card").WaitForAsync();
            await page.Locator("#timesheets-card").WaitForAsync();
            Assert.Equal(0, await page.Locator("#admin-card").CountAsync());
            await page.ClickAsync("#job-offers-card");
            await WaitForPathAsync(page, "/job-offers");
            await page.Locator("#positions-card").WaitForAsync();
            Assert.Equal(0, await page.Locator("#new-position-card").CountAsync());
            Assert.Equal(0, await page.Locator("#applications-card").CountAsync());
            await page.ClickAsync("#positions-card");
            await WaitForPathAsync(page, "/positions");
            await page.GetByText("No positions found.").WaitForAsync();

            await page.GotoAsync(
                $"{_fixture.BaseUrl}/positions/new",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.GetByText("Access denied").WaitForAsync();

            await page.GotoAsync(
                $"{_fixture.BaseUrl}/positions/deleted",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.GetByText("Access denied").WaitForAsync();

            await page.GotoAsync(
                $"{_fixture.BaseUrl}/permissions",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.GetByText("Access denied").WaitForAsync();
        });
    }

    [Fact]
    public async Task LoginListsTestAccountsForEachProfileAndManagerCanSignIn()
    {
        await RunWithDiagnosticsAsync(async page =>
        {
            await page.GotoAsync(
                $"{_fixture.BaseUrl}/login",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.Locator("#test-accounts").WaitForAsync();
            foreach (var role in PermissionCatalog.Roles)
                await page.Locator($".test-account[data-role='{role}']").WaitForAsync();

            var managerRow = page.Locator(".test-account[data-role='Manager']");
            var credentials = managerRow.Locator("code");
            var email = await credentials.Nth(0).InnerTextAsync();
            var password = await credentials.Nth(1).InnerTextAsync();

            await page.FillAsync("#email", email);
            await page.FillAsync("#password", password);
            await page.ClickAsync("button[type=submit]");
            await WaitForPathAsync(page, "/");
            await page.Locator("#job-offers-card").WaitForAsync();
            await page.Locator("#timesheets-card").WaitForAsync();
            Assert.Equal(0, await page.Locator("#admin-card").CountAsync());
        });
    }

    [Fact]
    public async Task LandingPageShowsDemoCompanyAndSignInLeadsToLoginWithTestAccounts()
    {
        await RunWithDiagnosticsAsync(async page =>
        {
            await page.GotoAsync(
                $"{_fixture.BaseUrl}/",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await page.Locator("#landing-page").WaitForAsync();
            await page.GetByRole(AriaRole.Heading, new() { Name = "Who we are" }).WaitForAsync();
            await page.GetByRole(AriaRole.Heading, new() { Name = "What we do" }).WaitForAsync();
            Assert.Equal("/login", await page.Locator("#landing-sign-in").GetAttributeAsync("href"));
            Assert.Equal(0, await page.Locator("#email").CountAsync());

            await page.ClickAsync("#landing-sign-in");
            await WaitForPathAsync(page, "/login");
            await page.Locator("#test-accounts").WaitForAsync();
        });
    }

    [Fact]
    public async Task InvalidCredentialsShowErrorAndAnonymousUsersAreRedirected()
    {
        await RunWithDiagnosticsAsync(async page =>
        {
            await page.GotoAsync(
                $"{_fixture.BaseUrl}/positions",
                new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
            await WaitForLoginRedirectAsync(page);
            await page.GetByText("Sign in").First.WaitForAsync();

            await page.FillAsync("#email", "admin@example.com");
            await page.FillAsync("#password", "wrong-password");
            await page.ClickAsync("button[type=submit]");
            await page.GetByText("Invalid email or password.").WaitForAsync();
            Assert.Contains("/login", page.Url, StringComparison.Ordinal);
        });
    }

    private async Task RunWithDiagnosticsAsync(Func<IPage, Task> scenario)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await LaunchBrowserAsync(playwright);
        var context = await browser.NewContextAsync();
        var console = new List<string>();
        try
        {
            var page = await context.NewPageAsync();
            page.Console += (_, message) => console.Add($"[{message.Type}] {message.Text}");
            page.PageError += (_, error) => console.Add($"[pageerror] {error}");
            try
            {
                await scenario(page);
            }
            catch (Exception exception)
            {
                var html = await page.ContentAsync();
                if (html.Length > 4000)
                    html = html[..4000];
                throw new InvalidOperationException(
                    $"{exception.Message}{Environment.NewLine}URL: {page.Url}{Environment.NewLine}" +
                    $"Console:{Environment.NewLine}{string.Join(Environment.NewLine, console)}{Environment.NewLine}" +
                    $"App logs:{Environment.NewLine}{_fixture.Logs}{Environment.NewLine}HTML:{Environment.NewLine}{html}",
                    exception);
            }
        }
        finally
        {
            await context.CloseAsync();
        }
    }

    private static async Task WaitForPathAsync(IPage page, string path, bool endswith = false)
    {
        var condition = endswith
            ? "expected => window.location.pathname.endsWith(expected)"
            : "expected => window.location.pathname === expected";
        await page.WaitForFunctionAsync(condition, path);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static async Task WaitForLoginRedirectAsync(IPage page)
    {
        await page.WaitForFunctionAsync(
            "() => window.location.pathname === '/login' && new URLSearchParams(window.location.search).has('returnUrl')");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    private static Task<IBrowser> LaunchBrowserAsync(IPlaywright playwright) =>
        playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = true,
            ChromiumSandbox = false
        });

    private async Task LoginAsync(IPage page, string email, string password)
    {
        await page.GotoAsync(
            $"{_fixture.BaseUrl}/login",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.FillAsync("#email", email);
        await page.FillAsync("#password", password);
        await page.ClickAsync("button[type=submit]");
    }
}

public sealed class PortalE2EFixture : IAsyncLifetime
{
    private readonly StringBuilder _logs = new();
    private PostgreSqlContainer? _container;
    private Process? _app;

    public string BaseUrl { get; private set; } = string.Empty;

    public string Logs => GetLogs();

    public async ValueTask InitializeAsync()
    {
        _container = new PostgreSqlBuilder("postgres:17-alpine")
            .WithDatabase("hrmanager_tests")
            .Build();
        await _container.StartAsync();
        var connectionString = _container.GetConnectionString();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Postgres",
                ["ConnectionStrings:DefaultConnection"] = connectionString
            })
            .Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        using (var scope = provider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
        }

        await IdentitySeeder.SeedAsync(provider, new SeedOptions("admin@example.com", "Admin123!", "Administrator", IncludeTestUsers: true));
        using (var scope = provider.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var employee = new ApplicationUser
            {
                UserName = "employee@example.com",
                Email = "employee@example.com",
                EmailConfirmed = true,
                DisplayName = "Employee"
            };
            var create = await userManager.CreateAsync(employee, "Employee123!");
            Assert.True(create.Succeeded, string.Join("; ", create.Errors.Select(error => error.Description)));
            var role = await userManager.AddToRoleAsync(employee, PermissionCatalog.EmployeeRole);
            Assert.True(role.Succeeded, string.Join("; ", role.Errors.Select(error => error.Description)));
        }

        var port = GetFreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        var assemblyPath = typeof(HRManager.WebUI.Components.App).Assembly.Location;
        var startInfo = new ProcessStartInfo(
            Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet",
            $"\"{assemblyPath}\" --urls {BaseUrl}")
        {
            WorkingDirectory = Path.GetDirectoryName(assemblyPath)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ASPNETCORE_URLS"] = BaseUrl;
        startInfo.Environment["Database__Provider"] = "Postgres";
        startInfo.Environment["ConnectionStrings__DefaultConnection"] = connectionString;
        startInfo.Environment["ApplyMigrationsOnStartup"] = "false";

        _app = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Could not start the WebUI process.");
        _app.OutputDataReceived += (_, args) => AppendLog(args.Data);
        _app.ErrorDataReceived += (_, args) => AppendLog(args.Data);
        _app.BeginOutputReadLine();
        _app.BeginErrorReadLine();

        await WaitForAppAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            try
            {
                if (!_app.HasExited)
                    _app.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
            }

            _app.Dispose();
        }

        if (_container is not null)
            await _container.DisposeAsync();
    }

    private async Task WaitForAppAsync()
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            if (_app?.HasExited == true)
                throw new InvalidOperationException(
                    $"WebUI exited with code {_app.ExitCode}.{Environment.NewLine}{GetLogs()}");

            try
            {
                using var response = await client.GetAsync($"{BaseUrl}/login");
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"WebUI did not start.{Environment.NewLine}{GetLogs()}");
    }

    private void AppendLog(string? line)
    {
        if (line is null)
            return;

        lock (_logs)
            _logs.AppendLine(line);
    }

    private string GetLogs()
    {
        lock (_logs)
            return _logs.ToString();
    }

    private static int GetFreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
