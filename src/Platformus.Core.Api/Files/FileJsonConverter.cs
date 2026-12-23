// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Core.Api.Files;

// Writes the URL of a file (see FileUrlBuilder) wherever it is in a response (e.g. the photo of a product), with the
// token if it's private (see FileTokenIssuer), or only its ID if the user can't get the token (e.g. a visitor), as even
// the name of a private file can be private (e.g. "salary-john-smith.pdf"). A file is read the standard way.
internal sealed class FileJsonConverter : JsonConverter<Dto.File>
{
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly FileUrlBuilder fileUrlBuilder;

  // The same options without this converter by the options of the requests, so the file is written by the standard
  // converter (the requests share the converter, so the table is thread-safe).
  private readonly ConditionalWeakTable<JsonSerializerOptions, JsonSerializerOptions> standardOptions = [];

  public FileJsonConverter(IHttpContextAccessor httpContextAccessor, FileUrlBuilder fileUrlBuilder)
  {
    this.httpContextAccessor = httpContextAccessor;
    this.fileUrlBuilder = fileUrlBuilder;
  }

  public override Dto.File? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    return JsonSerializer.Deserialize<Dto.File>(ref reader, this.GetStandardOptions(options));
  }

  public override void Write(Utf8JsonWriter writer, Dto.File value, JsonSerializerOptions options)
  {
    JsonSerializerOptions standardOptions = this.GetStandardOptions(options);
    string? token = FileTokenIssuer.GetCurrent(this.httpContextAccessor)?.GetToken(value.Id, value.IsPrivate);

    if (value.IsPrivate && token == null)
    {
      writer.WriteStartObject();
      writer.WriteString(GetPropertyName(nameof(Dto.File.Id), options), value.Id);
      writer.WriteEndObject();
      return;
    }

    // The URL is added to the JSON of the file, the DTO isn't changed.
    JsonObject json = JsonSerializer.SerializeToNode(value, standardOptions)!.AsObject();

    if (!value.IsFolder && value.Name != null)
      json[GetPropertyName(nameof(Dto.File.Url), options)] = this.fileUrlBuilder.GetUrl(value.Id, value.Name, token);

    json.WriteTo(writer, options);
  }

  private JsonSerializerOptions GetStandardOptions(JsonSerializerOptions options)
  {
    return this.standardOptions.GetValue(options, o => {
      JsonSerializerOptions standardOptions = new JsonSerializerOptions(o);

      standardOptions.Converters.Remove(this);
      return standardOptions;
    });
  }

  private static string GetPropertyName(string name, JsonSerializerOptions options)
  {
    return options.PropertyNamingPolicy?.ConvertName(name) ?? name;
  }
}
