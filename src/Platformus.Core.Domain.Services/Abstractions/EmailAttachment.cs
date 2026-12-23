// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Domain.Services.Abstractions;

/// <summary>
/// File attached to an email (see <see cref="IEmailSender"/>).
/// </summary>
/// <param name="Filename">File name with extension.</param>
/// <param name="ContentType">MIME type (e.g. "application/pdf").</param>
/// <param name="Content">Stream of the content, it's read and disposed by the sender.</param>
public record EmailAttachment(string Filename, string ContentType, Stream Content);
