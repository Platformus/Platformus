// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

/// <summary>
/// File uploaded with a form (see <see cref="FormSubmission"/>). The content isn't loaded to the memory: each handler
/// opens its own stream, as a stream can be read only once.
/// </summary>
/// <param name="Filename">File name with extension, as it's sent.</param>
/// <param name="ContentType">MIME type, detected by the extension.</param>
/// <param name="Length">Size in bytes.</param>
/// <param name="OpenReadStream">Opens a new stream of the content. The caller must dispose it.</param>
public record FormSubmissionFile(string Filename, string ContentType, long Length, Func<Stream> OpenReadStream);
