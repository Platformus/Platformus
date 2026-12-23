// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json.Serialization;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Core.Domain.Services.Abstractions.Events;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Event of a submitted form, published after its handlers (see <see cref="FormSubmissionService"/>). The webhooks get
/// it without the content of the files.
/// </summary>
public class FormSubmittedEvent : IEvent
{
  /// <inheritdoc/>
  public string Name => "FormSubmission.Created";

  /// <inheritdoc/>
  /// <remarks>
  /// A submission isn't in the content (the form handlers that change it, e.g. by creating an object, publish their own
  /// events). It isn't sent to the webhooks.
  /// </remarks>
  [JsonIgnore]
  public bool AffectsContent => false;

  /// <summary>
  /// Code of the form.
  /// </summary>
  public string FormCode { get; }

  /// <summary>
  /// Values by the field codes (see <see cref="FormSubmission.Values"/>).
  /// </summary>
  public IReadOnlyDictionary<string, string> Values { get; }

  /// <summary>
  /// Names of the uploaded files by the field codes.
  /// </summary>
  public IReadOnlyDictionary<string, string> Filenames { get; }

  /// <summary>
  /// Submission with the content of the files, for the event handlers of the server. It isn't sent to the webhooks.
  /// </summary>
  [JsonIgnore]
  public FormSubmission Submission { get; }

  /// <summary>
  /// Creates an event.
  /// </summary>
  /// <param name="submission">Checked values of the form.</param>
  public FormSubmittedEvent(FormSubmission submission)
  {
    this.FormCode = submission.Form.Code!;
    this.Values = submission.Values;
    this.Filenames = submission.Files.ToDictionary(f => f.Key, f => f.Value.Filename);
    this.Submission = submission;
  }
}
