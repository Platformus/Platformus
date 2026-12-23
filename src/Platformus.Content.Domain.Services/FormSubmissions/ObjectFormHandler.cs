// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services.Abstractions.FormSubmissions;
using Platformus.Content.Shared;
using Platformus.Core.Domain.Services.Abstractions;
using File = Platformus.Core.Domain.Models.File;

namespace Platformus.Content.Domain.Services.FormSubmissions;

/// <summary>
/// Creates an object of the class (see <see cref="ClassParameter"/>) from a submission: the values of the fields go to
/// the members with the same codes (ignoring case), the other fields are skipped. The objects are the drafts unless
/// <see cref="IsPublishedParameter"/> is set, so they can be checked first (e.g. comments).
/// The uploaded files are saved to the file manager and moved to the folder of the object, as the files of the objects
/// created in the admin panel.
/// </summary>
public class ObjectFormHandler : IFormHandler
{
  /// <summary>
  /// Code of the parameter with the ID of the class of the objects.
  /// </summary>
  public const string ClassParameter = "class";

  /// <summary>
  /// Code of the parameter that publishes the objects at once.
  /// </summary>
  public const string IsPublishedParameter = "isPublished";

  private readonly ClassCache classCache;
  private readonly ObjectService objectService;
  private readonly IFileService fileService;

  /// <inheritdoc/>
  public string Name => "FormHandlers.Object";

  /// <inheritdoc/>
  public IEnumerable<FormHandlerParameter> Parameters => [
    new FormHandlerParameter(ClassParameter, "FormHandlerParameters.Class", FormHandlerParameterEditors.ClassSelect),
    new FormHandlerParameter(IsPublishedParameter, "FormHandlerParameters.IsPublished", FormHandlerParameterEditors.Checkbox)
  ];

  /// <summary>
  /// Creates the handler.
  /// </summary>
  public ObjectFormHandler(ClassCache classCache, ObjectService objectService, IFileService fileService)
  {
    this.classCache = classCache;
    this.objectService = objectService;
    this.fileService = fileService;
  }

  /// <inheritdoc/>
  public IEnumerable<string> GetParameterErrors(string? parameters)
  {
    if (!(JsonParameters.GetInteger(parameters, ClassParameter) > 0))
      yield return "The class is required.";
  }

  /// <inheritdoc/>
  /// <exception cref="InvalidOperationException">There is no such class.</exception>
  public async Task HandleAsync(FormSubmission submission, string? parameters, CancellationToken cancellationToken = default)
  {
    int? classId = JsonParameters.GetInteger(parameters, ClassParameter);
    Class @class = (classId == null ? null : await this.classCache.GetByIdAsync(classId.Value, cancellationToken))
      ?? throw new InvalidOperationException($"There is no class with the ID {classId}.");

    Dictionary<string, string> values = new Dictionary<string, string>(submission.Values, StringComparer.OrdinalIgnoreCase);
    Dictionary<string, FormSubmissionFile> files = new Dictionary<string, FormSubmissionFile>(submission.Files, StringComparer.OrdinalIgnoreCase);
    Dictionary<string, JsonElement> objectValues = [];

    foreach (Member member in @class.Members ?? [])
    {
      if (MemberTypes.IsFile(member.MemberTypeId))
      {
        if (files.TryGetValue(member.Code!, out FormSubmissionFile? file))
          objectValues[member.Code!] = JsonSerializer.SerializeToElement(await this.SaveFileAsync(file, cancellationToken));
      }

      else if (values.TryGetValue(member.Code!, out string? value))
        objectValues[member.Code!] = ToJson(member, value);
    }

    await this.objectService.CreateAsync(
      @class,
      objectValues,
      isPublished: JsonParameters.GetBoolean(parameters, IsPublishedParameter),
      cancellationToken: cancellationToken
    );
  }

  // Saves the file to the temporary folder, the object service moves it to the folder of the object. Returns its ID.
  private async Task<string> SaveFileAsync(FormSubmissionFile file, CancellationToken cancellationToken)
  {
    File tempFolder = await this.fileService.GetOrCreateTempFolderAsync(cancellationToken);

    using Stream stream = file.OpenReadStream();

    File savedFile = await this.fileService.CreateAsync(
      new File { Parent = tempFolder, Name = file.Filename },
      stream,
      cancellationToken
    );

    return savedFile.Id;
  }

  // The text values are parsed by the member types (see MemberType.TryParse). A value that can't be parsed
  // stays a string, so the object service reports it as invalid.
  private static JsonElement ToJson(Member member, string value)
  {
    MemberType? memberType = MemberTypes.Get(member.MemberTypeId);

    return JsonSerializer.SerializeToElement(memberType != null && memberType.TryParse(value, out object? parsedValue) ? parsedValue : value);
  }
}
