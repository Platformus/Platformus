// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Platformus.Core.Admin.Services;
using Platformus.Core.Filters;

namespace Platformus.Core.Admin.ApiClients;

/// <summary>
/// API client of the files and folders. They are listed, renamed (<c>PutAsync</c>), and deleted the standard way,
/// and uploaded and created with the content
/// (<see cref="PostAsync(Api.Dto.File, IBrowserFile?, bool, string?, CancellationToken)"/>).
/// </summary>
public class FileApiClient : ApiClient1K<string, Api.Dto.File, FileFilter>
{
  private readonly FilesOptions options;
  private readonly ToastService toastService;
  private readonly IStringLocalizer<Resources.Core> coreLocalizer;

  /// <summary>
  /// Creates the API client.
  /// </summary>
  public FileApiClient(HttpClient httpClient, IOptions<FilesOptions> options, ToastService toastService, IStringLocalizer<Resources.Core> coreLocalizer) : base(httpClient)
  {
    this.options = options.Value;
    this.toastService = toastService;
    this.coreLocalizer = coreLocalizer;
  }

  /// <summary>
  /// Gets the folders above the folder, loading them up by their parent IDs (the nesting is usually shallow).
  /// </summary>
  /// <param name="folder">Folder.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Folders from the top level down to the parent of the folder.</returns>
  public async Task<List<Api.Dto.File>> GetParentFoldersAsync(Api.Dto.File folder, CancellationToken cancellationToken = default)
  {
    List<Api.Dto.File> parentFolders = [];

    for (string? parentId = folder.Parent?.Id; parentId != null;)
    {
      Api.Dto.File? parentFolder = await this.GetByIdAsync(parentId, cancellationToken: cancellationToken);

      if (parentFolder == null) break;

      parentFolders.Insert(0, parentFolder);
      parentId = parentFolder.Parent?.Id;
    }

    return parentFolders;
  }

  /// <summary>
  /// Creates a folder (see <see cref="PostAsync(Api.Dto.File, IBrowserFile?, bool, string?, CancellationToken)"/>).
  /// </summary>
  /// <param name="file">Folder (with its name and parent folder).</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  public override Task<ApiResult<Api.Dto.File>> PostAsync(Api.Dto.File file, CancellationToken cancellationToken = default)
  {
    return this.PostAsync(file, null, cancellationToken: cancellationToken);
  }

  /// <summary>
  /// Uploads a file (if there is the content) or creates a folder (if there isn't).
  /// </summary>
  /// <param name="file">
  /// The file or folder: the parent folder ID, the name (the name of a file is taken from the content if it's empty),
  /// and whether a file is private.
  /// </param>
  /// <param name="content">File chosen by the user, or <c>null</c> for a folder.</param>
  /// <param name="isTemporary">
  /// Whether the file is uploaded into the hidden folder of the temporary files, as its final folder isn't known yet
  /// (e.g. by an object form, the file is moved when the object is saved).
  /// </param>
  /// <param name="folder">
  /// The path of the folder to upload the file into instead of the parent ID (e.g. "products"), it's created if it's missing.
  /// </param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>
  /// Created file or folder (with the URL it's delivered at), or the failed result (the errors are shown by the
  /// API error handler).
  /// </returns>
  public async Task<ApiResult<Api.Dto.File>> PostAsync(Api.Dto.File file, IBrowserFile? content, bool isTemporary = false, string? folder = null, CancellationToken cancellationToken = default)
  {
    // The larger file isn't uploaded, as the API would reject it anyway (see FilesOptions.MaxFileSize).
    if (content?.Size > this.options.MaxFileSize)
    {
      this.toastService.Notify(new ToastMessage {
        Type = ToastType.Danger,
        Title = this.coreLocalizer["ApiError"],
        Message = this.coreLocalizer["Files.TooLarge", content.Name, this.options.MaxFileSize / 1024 / 1024]
      });
      return ApiResult<Api.Dto.File>.Failed();
    }

    using MultipartFormDataContent formContent = new MultipartFormDataContent();

    if (isTemporary)
      formContent.Add(new StringContent("true"), "isTemporary");

    if (!string.IsNullOrWhiteSpace(folder))
      formContent.Add(new StringContent(folder), "folder");

    if (file.Parent != null)
      formContent.Add(new StringContent(file.Parent.Id.ToString(CultureInfo.InvariantCulture)), $"{nameof(Api.Dto.File.Parent)}.{nameof(Api.Dto.File.Id)}");

    if (!string.IsNullOrEmpty(file.Name))
      formContent.Add(new StringContent(file.Name), nameof(Api.Dto.File.Name));

    if (file.IsPrivate)
      formContent.Add(new StringContent("true"), nameof(Api.Dto.File.IsPrivate));

    if (content != null)
    {
      StreamContent streamContent = new StreamContent(content.OpenReadStream(maxAllowedSize: this.options.MaxFileSize));

      if (!string.IsNullOrEmpty(content.ContentType))
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(content.ContentType);

      formContent.Add(streamContent, "content", content.Name);
    }

    HttpResponseMessage response = await this.HttpClient.PostAsync(this.UrlSegment, formContent, cancellationToken);

    return response.IsSuccessStatusCode ? ApiResult<Api.Dto.File>.Succeeded(await response.Content.ReadFromJsonAsync<Api.Dto.File>(cancellationToken)) : ApiResult<Api.Dto.File>.Failed();
  }
}
