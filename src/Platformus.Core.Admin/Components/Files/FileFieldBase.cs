// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Platformus.Core.Admin.ApiClients;
using Platformus.Core.Api.Dto;

namespace Platformus.Core.Admin.Components;

/// <summary>
/// Base of the fields of the files of the file manager (see <see cref="FileField"/> and <see cref="ImageField"/>).
/// The value is the ID of the file, and the file itself (to show it) is bound separately (<c>@bind-File</c>).
/// A file is selected from the file manager (see <see cref="FileSelector"/>) or uploaded. A removed file stays in the
/// file manager.
/// </summary>
public abstract class FileFieldBase : InputBase<string?>
{
  /// <summary>
  /// Selects a file from the file manager (it's rendered by the derived field).
  /// </summary>
  protected FileSelector fileSelector = default!;

  /// <summary>
  /// Culture of a localized value (its badge is shown before the label), or null if the value isn't localized.
  /// </summary>
  [Parameter] public Culture? Culture { get; set; }

  /// <summary>
  /// File of the value. It's changed by the field, so it's bound (<c>@bind-File</c>).
  /// </summary>
  [Parameter] public Api.Dto.File? File { get; set; }

  /// <summary>
  /// Fires when another file is selected or uploaded, or the file is removed.
  /// </summary>
  [Parameter] public EventCallback<Api.Dto.File?> FileChanged { get; set; }

  /// <summary>
  /// Whether the files are uploaded into the temporary folder, as their final folder isn't known yet
  /// (e.g. it includes the ID of the object, and the object service moves them when the object is saved).
  /// </summary>
  [Parameter] public bool IsTemporary { get; set; }

  /// <summary>
  /// Path of the folder the files are uploaded into (e.g. "products"), it's created if it's missing. The top level
  /// is used if it isn't set.
  /// </summary>
  [Parameter] public string? Folder { get; set; }

  /// <summary>
  /// Uploads the files.
  /// </summary>
  [Inject] protected FileApiClient FileApiClient { get; set; } = default!;

  /// <summary>
  /// Whether only the images can be selected and uploaded.
  /// </summary>
  protected abstract bool IsImage { get; }

  /// <summary>
  /// Extensions of the files that can be selected and uploaded (e.g. "pdf"), or <c>null</c> for any.
  /// </summary>
  protected virtual IEnumerable<string>? Extensions => null;

  /// <summary>
  /// File types the browser offers to upload.
  /// </summary>
  protected string? Accept => this.IsImage ? "image/*" : this.Extensions?.Any() == true ? string.Join(",", this.Extensions.Select(e => $".{e.TrimStart('.')}")) : null;

  /// <inheritdoc/>
  protected override bool TryParseValueFromString(string? value, out string? result, [NotNullWhen(false)] out string? validationErrorMessage)
  {
    // The value is set by the selection and the uploads only, not as a text.
    result = null;
    validationErrorMessage = "The value can't be set as a text";
    return false;
  }

  /// <summary>
  /// Selects a file from the file manager and sets it as the value.
  /// </summary>
  protected async Task SelectAsync()
  {
    Api.Dto.File? file = await this.fileSelector.SelectAsync(this.IsImage, this.Extensions);

    if (file != null)
      await this.SetFileAsync(file);
  }

  /// <summary>
  /// Uploads the file chosen in the browser and sets it as the value.
  /// </summary>
  /// <param name="e">Arguments of the event with the chosen file.</param>
  private protected async Task OnUpload(InputFileChangeEventArgs e)
  {
    // The errors are shown by the API error handler.
    ApiResult<Api.Dto.File> result = await this.FileApiClient.PostAsync(new Api.Dto.File(), e.File, this.IsTemporary, this.Folder);

    if (result.Value != null)
      await this.SetFileAsync(result.Value);
  }

  /// <summary>
  /// Removes the value (the file stays in the file manager).
  /// </summary>
  protected Task RemoveAsync()
  {
    return this.SetFileAsync(null);
  }

  /// <summary>
  /// Sets the file as the value, or removes the value.
  /// </summary>
  /// <param name="file">File, or <c>null</c> to remove the value.</param>
  protected async Task SetFileAsync(Api.Dto.File? file)
  {
    await this.FileChanged.InvokeAsync(file);
    this.CurrentValue = file?.Id;
  }
}
