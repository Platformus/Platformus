// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Platformus.Content.Domain.Services.FormSubmissions;
using Platformus.Core.Api.Extensions;
using Platformus.Core.Domain.Services.Abstractions;
using Platformus.Core.Domain.Services.Extensions;
using Platformus.TestHost;

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Starts the test host on its own SQLite database and file storage (a temporary folder), so each test class works with
/// its own data. The email sender, the event handlers, and the webhooks are replaced by the recording ones.
/// </summary>
public class PlatformusFactory : WebApplicationFactory<Program>
{
  /// <summary>
  /// Email of the administrator created on the installation.
  /// </summary>
  public const string AdminEmail = "admin@platformus.test";

  /// <summary>
  /// Password of the administrator created on the installation.
  /// </summary>
  public const string AdminPassword = "Admin-Password-1";

  /// <summary>
  /// Key the access tokens are signed with.
  /// </summary>
  public const string ServerKey = "test-server-key-0123456789-abcdefghijklmnopqrstuvwxyz";

  /// <summary>
  /// Issuer and audience of the access tokens.
  /// </summary>
  public const string TokenIssuer = "Platformus.Tests";

  /// <summary>
  /// URL the files are delivered at (the test server is "http://localhost").
  /// </summary>
  public const string FilesBaseUrl = "http://localhost/files";

  /// <summary>
  /// URL of the test webhook (the requests to it are recorded, see <see cref="Webhooks"/>).
  /// </summary>
  public const string WebhookUrl = "http://webhooks.test/hook";

  /// <summary>
  /// Secret the test webhook requests are signed with.
  /// </summary>
  public const string WebhookSecret = "webhook-secret";

  /// <summary>
  /// Name of the policy of the test app: the request has the header <c>X-Test-Key: let-me-in</c>.
  /// </summary>
  public const string TestPolicyName = "Test.HasKey";

  /// <summary>
  /// Name of the policy of the test app that requires the GET method of the class again (see the content authorization).
  /// </summary>
  public const string LoopPolicyName = "Test.Loop";

  private readonly Dictionary<string, string?> settings;
  private string? adminToken;

  /// <summary>
  /// Temporary folder with the database and the file storage.
  /// </summary>
  public string RootPath { get; }

  /// <summary>
  /// Root of the file storage.
  /// </summary>
  public string FilesPath { get; }

  /// <summary>
  /// Connection string of the database.
  /// </summary>
  public string ConnectionString { get; }

  /// <summary>
  /// Sent emails.
  /// </summary>
  public EmailLog Emails { get; } = new EmailLog();

  /// <summary>
  /// Handled events.
  /// </summary>
  public EventLog Events { get; } = new EventLog();

  /// <summary>
  /// Requests sent to the webhooks.
  /// </summary>
  public WebhookLog Webhooks { get; } = new WebhookLog();

  /// <summary>
  /// Counter of the SQL commands.
  /// </summary>
  public SqlCommandCounter SqlCommands { get; } = new SqlCommandCounter();

  /// <summary>
  /// Hostname the captcha services return for the tokens (the one of the page a token is issued on), the captcha
  /// client gets it instead of asking the services.
  /// </summary>
  public string CaptchaHostname { get; set; } = "www.spacetravel.test";

  /// <summary>
  /// Creates the factory with the default settings.
  /// </summary>
  public PlatformusFactory() : this(null)
  {
  }

  /// <summary>
  /// Creates the factory, the settings can be changed or removed (a null value removes the setting).
  /// </summary>
  protected PlatformusFactory(Action<Dictionary<string, string?>>? configureSettings)
  {
    this.RootPath = Path.Combine(Path.GetTempPath(), "platformus-tests", Guid.NewGuid().ToString("N"));
    this.FilesPath = Path.Combine(this.RootPath, "files");
    Directory.CreateDirectory(this.FilesPath);
    this.ConnectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(this.RootPath, "platformus.db"), DefaultTimeout = 30 }.ToString();
    this.settings = new Dictionary<string, string?> {
      ["ConnectionStrings:Default"] = this.ConnectionString,
      ["FileStorage:RootPath"] = this.FilesPath,
      ["FileStorage:BaseUrl"] = FilesBaseUrl,
      ["AccessTokenGenerator:ServerKey"] = ServerKey,
      ["AccessTokenGenerator:Issuer"] = TokenIssuer,
      ["AccessTokenGenerator:Audience"] = TokenIssuer,
      ["Installation:Administrator:Email"] = AdminEmail,
      ["Installation:Administrator:Password"] = AdminPassword,
      ["Account:Url"] = "http://admin.test",
      ["Webhooks:RetryDelays:0"] = "1",

      // The log goes to the output of "dotnet test", set "Warning" to see what the host writes when a test fails.
      ["Logging:LogLevel:Default"] = "None"
    };

    configureSettings?.Invoke(this.settings);
  }

  /// <summary>
  /// Runs the action with a database context of a new scope (e.g. to prepare or check the data directly).
  /// </summary>
  public async Task WithDbAsync(Func<DbContext, Task> action)
  {
    using IServiceScope scope = this.Services.CreateScope();

    await action(scope.ServiceProvider.GetRequiredService<DbContext>());
  }

  /// <summary>
  /// Returns a value from a database context of a new scope.
  /// </summary>
  public async Task<T> WithDbAsync<T>(Func<DbContext, Task<T>> action)
  {
    using IServiceScope scope = this.Services.CreateScope();

    return await action(scope.ServiceProvider.GetRequiredService<DbContext>());
  }

  /// <summary>
  /// Creates an API client without credentials.
  /// </summary>
  public ApiClient CreateApiClient()
  {
    return new ApiClient(this.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));
  }

  /// <summary>
  /// Creates an API client without credentials that works as an app in a browser: it opens the API over HTTPS, as the
  /// cookies of the tokens are secure (the client keeps the cookies and, as the browsers, doesn't send the secure ones
  /// over HTTP).
  /// </summary>
  public ApiClient CreateBrowserClient()
  {
    return new ApiClient(this.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") }));
  }

  /// <summary>
  /// Creates an API client logged in as the administrator (it has all the permissions).
  /// </summary>
  public async Task<ApiClient> CreateAdminClientAsync()
  {
    ApiClient client = this.CreateApiClient();

    // The login takes time (the password hashing is slow by design), so the token is reused by the tests of the class.
    if (this.adminToken == null)
    {
      JsonNode json = await ApiClient.ReadJsonAsync(await client.PostAsync("/api/v1/access-tokens", new { identifier = AdminEmail, secret = AdminPassword }), HttpStatusCode.OK);

      this.adminToken = json["id"]!.GetValue<string>();
    }

    return client.WithToken(this.adminToken);
  }

  /// <inheritdoc/>
  public override async ValueTask DisposeAsync()
  {
    await base.DisposeAsync();
    SqliteConnection.ClearAllPools();

    try
    {
      Directory.Delete(this.RootPath, recursive: true);
    }

    // The folder is temporary, so it's fine if it can't be deleted right now.
    catch (IOException)
    {
    }

    GC.SuppressFinalize(this);
  }

  /// <summary>
  /// Creates a factory with the changed settings (a null value removes the setting).
  /// </summary>
  public static PlatformusFactory Create(Action<Dictionary<string, string?>> configureSettings)
  {
    return new PlatformusFactory(configureSettings);
  }

  /// <inheritdoc/>
  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    foreach (KeyValuePair<string, string?> setting in this.settings)
      if (setting.Value != null)
        builder.UseSetting(setting.Key, setting.Value);

    builder.UseEnvironment("Testing");
    builder.ConfigureTestServices(services => {
      services.RemoveAll<IEmailSender>();
      services.AddSingleton<IEmailSender>(this.Emails);
      services.AddSingleton(this.Events);
      services.AddPlatformusEvents(events => events
        .AddHandler<RecordingEventHandler>()
        .AddHandler<ThrowingEventHandler>()
        .AddWebhook(WebhookUrl, WebhookSecret));

      services.AddHttpClient("Platformus.Webhooks").ConfigurePrimaryHttpMessageHandler(() => new RecordingHttpMessageHandler(this.Webhooks));
      services.AddHttpClient(CaptchaFieldValidator.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => new CaptchaHttpMessageHandler(
        () => JsonSerializer.Serialize(new { success = true, hostname = this.CaptchaHostname })
      ));
      services.ConfigureDbContext<TestDbContext>(options => options.AddInterceptors(this.SqlCommands));
      services.AddAuthorization(options => {
        options.AddPolicy(TestPolicyName, p => p.RequireAssertion(context =>
          context.Resource is Microsoft.AspNetCore.Http.HttpContext httpContext && httpContext.Request.Headers["X-Test-Key"] == "let-me-in"
        ));

        // A policy that leads back to the requirement of the class API methods (it must not loop).
        options.AddPolicy(LoopPolicyName, p => p.AddRequirements(new Content.Api.Authorization.ClassApiMethodRequirement("GET")));
      });
    });
  }
}
