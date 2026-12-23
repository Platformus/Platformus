// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Platformus.Content.Domain.Services;
using Platformus.Core.Api.Files;
using Platformus.Core.Domain.Services.FileStorage;

namespace Platformus.Content.Api.Files;

// Writes the values of a file of an object with the token in the URL if the file is private (see FileTokenIssuer), or
// only its ID if the user can't get the token (e.g. a visitor), as even the name of a private file can be private
// (e.g. "salary-john-smith.pdf"). The values of a public file are written as they are.
internal sealed class ObjectFileValuesJsonConverter : JsonConverter<ObjectFileValues>
{
  private readonly IHttpContextAccessor httpContextAccessor;
  private readonly FileUrlBuilder fileUrlBuilder;

  public ObjectFileValuesJsonConverter(IHttpContextAccessor httpContextAccessor, FileUrlBuilder fileUrlBuilder)
  {
    this.httpContextAccessor = httpContextAccessor;
    this.fileUrlBuilder = fileUrlBuilder;
  }

  // The values are only written by the API (they are sent back as the IDs of the files, see FileMemberType).
  public override ObjectFileValues? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
  {
    throw new NotSupportedException("The values of a file of an object are only written.");
  }

  public override void Write(Utf8JsonWriter writer, ObjectFileValues value, JsonSerializerOptions options)
  {
    bool isPrivate = value.GetValueOrDefault(ObjectFileValues.IsPrivate) is true;
    string? id = value.GetValueOrDefault(ObjectFileValues.Id) as string;
    string? token = id != null ? FileTokenIssuer.GetCurrent(this.httpContextAccessor)?.GetToken(id, isPrivate) : null;

    writer.WriteStartObject();

    if (token == null && isPrivate)
    {
      writer.WriteString(ObjectFileValues.Id, id);
      writer.WriteEndObject();
      return;
    }

    foreach (KeyValuePair<string, object?> item in value)
    {
      writer.WritePropertyName(item.Key);

      // The URL of a private file has the token (the values are built without the request).
      if (token != null && item.Key == ObjectFileValues.Url && value.GetValueOrDefault(ObjectFileValues.Name) is string name)
        writer.WriteStringValue(this.fileUrlBuilder.GetUrl(id!, name, token));

      else JsonSerializer.Serialize(writer, item.Value, options);
    }

    writer.WriteEndObject();
  }
}
