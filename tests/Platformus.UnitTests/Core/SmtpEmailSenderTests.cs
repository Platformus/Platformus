// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.Extensions.Options;
using Platformus.Core.Domain.Services.Email;

namespace Platformus.UnitTests.Core;

/// <summary>
/// The SMTP options are validated when an email is sent (not when the configuration is reloaded), and all the invalid
/// values are told at once.
/// </summary>
public class SmtpEmailSenderTests
{
  [Fact]
  public async Task SendAsync_SmtpIsNotSetUp_ThrowsWithAllMissingValues()
  {
    SmtpEmailSender sender = new SmtpEmailSender(new StaticOptionsMonitor<SmtpOptions>(new SmtpOptions()));

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => sender.SendAsync("user@example.com", "Subject", "Body", cancellationToken: TestContext.Current.CancellationToken)
    );

    Assert.Contains("\"Smtp\"", exception.Message);
    Assert.Contains("Host", exception.Message);
    Assert.Contains("SenderEmail", exception.Message);
  }

  [Fact]
  public async Task SendAsync_SenderEmailIsInvalid_Throws()
  {
    SmtpOptions options = new SmtpOptions { Host = "smtp.example.com", SenderEmail = "not an email" };
    SmtpEmailSender sender = new SmtpEmailSender(new StaticOptionsMonitor<SmtpOptions>(options));

    InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(
      () => sender.SendAsync("user@example.com", "Subject", "Body", cancellationToken: TestContext.Current.CancellationToken)
    );

    Assert.Contains("SenderEmail", exception.Message);
    Assert.DoesNotContain("Host", exception.Message);
  }

  private sealed class StaticOptionsMonitor<TOptions> : IOptionsMonitor<TOptions>
  {
    private readonly TOptions options;

    public StaticOptionsMonitor(TOptions options)
    {
      this.options = options;
    }

    public TOptions CurrentValue => this.options;

    public TOptions Get(string? name) => this.options;

    public IDisposable? OnChange(Action<TOptions, string?> listener) => null;
  }
}
