// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Platformus.Content.Domain.Models;

namespace Platformus.Content.Domain.Services.Abstractions.FormSubmissions;

/// <summary>
/// Checked values of a submitted form, passed to its handlers (see <see cref="IFormHandler"/>).
/// </summary>
/// <param name="Form">Form with the fields, their localizations, and options.</param>
/// <param name="Values">
/// Values by the field codes, the empty ones are skipped. A checkbox has "true" or "false", a captcha has no value.
/// </param>
/// <param name="Files">Uploaded files by the field codes.</param>
public record FormSubmission(Form Form, IReadOnlyDictionary<string, string> Values, IReadOnlyDictionary<string, FormSubmissionFile> Files);
