// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Text.Json.Nodes;
using Magicalizer.Filters.Abstractions;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Platformus.Content.Api.Services;
using Platformus.Content.Domain.Models;
using Platformus.Content.Domain.Services;
using Platformus.Content.Domain.Services.Extensions;
using Platformus.Content.Shared;
using Platformus.Core.Api.OpenApi;
using Platformus.Core.Shared.Extensions;
using HttpMethod = System.Net.Http.HttpMethod;
using MemberTypes = Platformus.Content.Shared.MemberTypes;

namespace Platformus.Content.Api.OpenApi;

// Replaces the general paths of the objects ("/api/v1/objects/{slug}") with the ones of each class of
// the data model, with the schemas of its objects and values, its filter parameters, and the access set for its API
// methods. The general operations are the templates, so the documentation of the controller is kept.
// The objects are got by the URLs by anyone (the access to the class of the found object is checked then), so that
// operation has no security requirement.
internal sealed class ObjectsTransformer : IOpenApiDocumentTransformer
{
  private const string ListPath = "/api/v1/objects/{slug}";
  private const string ItemPath = ListPath + "/{id}";
  private const string ByUrlPath = "/api/v1/objects";
  private const string SchemaPrefix = "Objects.";
  private const string FileSchema = SchemaPrefix + "File";
  private const string JsonPatchSchema = SchemaPrefix + "JsonPatch";

  public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
  {
    if (document.Paths.TryGetValue(ByUrlPath, out IOpenApiPathItem? byUrlPathItem) && byUrlPathItem.Operations?.TryGetValue(HttpMethod.Get, out OpenApiOperation? byUrlOperation) == true && byUrlOperation != null)
    {
      byUrlOperation.Security = null;
      byUrlOperation.Responses?.Remove("401");
      byUrlOperation.Responses?.Remove("403");
      byUrlOperation.Description = $"{byUrlOperation.Description}\n\nAvailable to anyone.".Trim();
    }

    if (!document.Paths.TryGetValue(ListPath, out IOpenApiPathItem? listPathItem) || !document.Paths.TryGetValue(ItemPath, out IOpenApiPathItem? itemPathItem))
      return;

    document.Paths.Remove(ListPath);
    document.Paths.Remove(ItemPath);

    IReadOnlyList<Class> classes;

    // The classes are cached by a scoped service (it uses the database context).
    await using (AsyncServiceScope scope = context.ApplicationServices.CreateAsyncScope())
      classes = await scope.ServiceProvider.GetRequiredService<ClassCache>().GetAllAsync(cancellationToken);

    document.Components ??= new OpenApiComponents();
    document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
    document.Components.Schemas[FileSchema] = CreateFileSchema();
    document.Components.Schemas[JsonPatchSchema] = CreateJsonPatchSchema();
    document.Tags ??= new HashSet<OpenApiTag>();

    foreach (Class @class in classes.OrderBy(c => c.Slug, StringComparer.Ordinal))
    {
      string schemaName = SchemaPrefix + ToPascalCase(@class.Slug!);
      string tag = @class.PluralName ?? @class.Name ?? @class.Slug!;

      document.Components.Schemas[schemaName] = CreateRecordSchema(document, @class, classes);
      document.Components.Schemas[schemaName + ".Create"] = CreateValuesSchema(@class, isReplaced: false);
      document.Components.Schemas[schemaName + ".Replace"] = CreateValuesSchema(@class, isReplaced: true);
      document.Tags.Add(new OpenApiTag { Name = tag });

      OpenApiPathItem classListPathItem = new OpenApiPathItem { Operations = [] };
      OpenApiPathItem classItemPathItem = new OpenApiPathItem { Operations = [] };

      AddOperation(document, classListPathItem, listPathItem, HttpMethod.Get, @class, tag, ApiMethods.Get, "200", ArrayOf(Reference(document, schemaName)), null, CreateFilterParameters(@class));
      AddOperation(document, classListPathItem, listPathItem, HttpMethod.Post, @class, tag, ApiMethods.Post, "201", Reference(document, schemaName), Reference(document, schemaName + ".Create"));
      AddOperation(document, classListPathItem, listPathItem, HttpMethod.Put, @class, tag, ApiMethods.Put, "204", null, Reference(document, schemaName + ".Replace"));
      AddOperation(document, classItemPathItem, itemPathItem, HttpMethod.Get, @class, tag, ApiMethods.Get, "200", Reference(document, schemaName));
      AddOperation(document, classItemPathItem, itemPathItem, HttpMethod.Patch, @class, tag, ApiMethods.Put, "204", null, Reference(document, JsonPatchSchema), requestContentType: "application/json-patch+json");
      AddOperation(document, classItemPathItem, itemPathItem, HttpMethod.Delete, @class, tag, ApiMethods.Delete, "204");
      document.Paths[$"/api/v1/objects/{@class.Slug}"] = classListPathItem;
      document.Paths[$"/api/v1/objects/{@class.Slug}/{{id}}"] = classItemPathItem;
    }

    // The tags of the classes are sorted with the other ones.
    document.Tags = new HashSet<OpenApiTag>(document.Tags.OrderBy(t => t.Name, StringComparer.Ordinal));
  }

  // Adds the operation of the class made from the general one (without the class parameter), with its own schemas and
  // the access of the class API method.
  private static void AddOperation(
    OpenApiDocument document,
    OpenApiPathItem pathItem,
    IOpenApiPathItem templatePathItem,
    HttpMethod httpMethod,
    Class @class,
    string tag,
    string apiMethod,
    string statusCode,
    IOpenApiSchema? responseSchema = null,
    IOpenApiSchema? requestSchema = null,
    IEnumerable<IOpenApiParameter>? additionalParameters = null,
    string requestContentType = "application/json"
  )
  {
    if (templatePathItem.Operations?.TryGetValue(httpMethod, out OpenApiOperation? template) != true || template == null) return;

    OpenApiOperation operation = new OpenApiOperation {
      Summary = template.Summary,
      Description = template.Description,
      Tags = new HashSet<OpenApiTagReference> { new OpenApiTagReference(tag, document) },
      Parameters = [.. template.Parameters?.Where(p => p.Name != "slug") ?? [], .. additionalParameters ?? []],
      Responses = new OpenApiResponses {
        [statusCode] = new OpenApiResponse {
          Description = template.Responses?.FirstOrDefault(r => r.Key.StartsWith('2')).Value?.Description ?? string.Empty,
          Headers = template.Responses?.FirstOrDefault(r => r.Key.StartsWith('2')).Value?.Headers,
          Content = responseSchema == null ? null : new Dictionary<string, IOpenApiMediaType> { ["application/json"] = new OpenApiMediaType { Schema = responseSchema } }
        }
      }
    };

    if (requestSchema != null)
      operation.RequestBody = new OpenApiRequestBody { Required = true, Content = new Dictionary<string, IOpenApiMediaType> { [requestContentType] = new OpenApiMediaType { Schema = requestSchema } } };

    ClassApiMethod? classApiMethod = @class.ApiMethods?.FirstOrDefault(am => am.Method == apiMethod);

    // The method is open to anyone, so there is no security requirement (and no 401 and 403 responses).
    if (classApiMethod != null && string.IsNullOrEmpty(classApiMethod.PolicyName))
      operation.Description = $"{operation.Description}\n\nAvailable to anyone.".Trim();

    else
    {
      operation.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(OpenApiSecuritySchemes.Bearer, document)] = [] }];

      foreach (KeyValuePair<string, IOpenApiResponse> response in template.Responses?.Where(r => r.Key is "401" or "403") ?? [])
        operation.Responses[response.Key] = response.Value;

      // The policy is the app's one, so its authentication can't be described (e.g. the cookies of a website).
      if (classApiMethod != null)
        operation.Description = $"{operation.Description}\n\nAvailable to the users who satisfy the \"{classApiMethod.PolicyName}\" policy too.".Trim();
    }

    pathItem.Operations![httpMethod] = operation;
  }

  // The filters by the object fields and the members (e.g. "price.from"), as the controller parses them, in lower case
  // as the other query parameters. The lists (e.g. "category.in") are repeated.
  private static IEnumerable<IOpenApiParameter> CreateFilterParameters(Class @class)
  {
    List<(string Name, Type FilterType)> filters = [
      (ObjectFields.Id, typeof(IntegerFilter)),
      (ObjectFields.IsPublished, typeof(BooleanFilter)),
      (ObjectFields.Created, typeof(DateTimeFilter)),
      (ObjectFields.Modified, typeof(DateTimeFilter))
    ];

    filters.AddRange(@class.Members!.Where(m => !MemberTypes.IsFile(m.MemberTypeId)).Select(m => (m.Code!.ToCamelCase(), ObjectFilterParser.CreateFilter(m).GetType())));

    foreach ((string name, Type filterType) in filters)
    {
      foreach (PropertyInfo property in filterType.GetProperties().Where(p => !p.IsDefined(typeof(IgnoreFilterAttribute))))
      {
        Type? itemType = property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(IEnumerable<>) ? property.PropertyType.GenericTypeArguments[0] : null;
        OpenApiSchema schema = itemType == null ? CreateValueSchema(property.PropertyType) : new OpenApiSchema { Type = JsonSchemaType.Array, Items = CreateValueSchema(itemType) };

        yield return new OpenApiParameter {
          Name = $"{name}.{property.Name}".ToLowerInvariant(),
          In = ParameterLocation.Query,
          Schema = schema,
          Style = itemType == null ? null : ParameterStyle.Form,
          Explode = itemType != null
        };
      }
    }
  }

  private static OpenApiSchema CreateValueSchema(Type type)
  {
    Type valueType = Nullable.GetUnderlyingType(type) ?? type;

    if (valueType == typeof(bool))
      return new OpenApiSchema { Type = JsonSchemaType.Boolean };

    if (valueType == typeof(int))
      return new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" };

    if (valueType == typeof(decimal))
      return new OpenApiSchema { Type = JsonSchemaType.Number };

    if (valueType == typeof(DateTime))
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "date-time" };

    return new OpenApiSchema { Type = JsonSchemaType.String };
  }

  // The object of an object, as the API returns it (see ObjectService).
  private static OpenApiSchema CreateRecordSchema(OpenApiDocument document, Class @class, IReadOnlyList<Class> classes)
  {
    OpenApiSchema schema = new OpenApiSchema {
      Type = JsonSchemaType.Object,
      Description = @class.Name,
      Properties = new Dictionary<string, IOpenApiSchema> {
        [ObjectFields.Id] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
        [ObjectFields.ClassCode] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "Code of the class." },
        [ObjectFields.IsPublished] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
        [ObjectFields.Created] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "date-time", Description = "Creation time (UTC)." },
        [ObjectFields.Modified] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null, Format = "date-time", Description = "Last modification time (UTC)." }
      },
      Required = new HashSet<string> { ObjectFields.Id, ObjectFields.ClassCode }
    };

    foreach (Member member in @class.Members!)
      schema.Properties[member.Code!.ToCamelCase()] = CreateRecordValueSchema(document, member, classes);

    return schema;
  }

  private static IOpenApiSchema CreateRecordValueSchema(OpenApiDocument document, Member member, IReadOnlyList<Class> classes)
  {
    string? memberTypeId = member.MemberTypeId;
    bool isMultiple = member.IsMultiple();
    IOpenApiSchema value;

    if (MemberTypes.IsRelation(memberTypeId))
    {
      // The related objects are included instead of their IDs if they are requested (see the "include" parameter).
      int? classId = member.GetRelatedClassId();
      Class? relatedClass = classes.FirstOrDefault(c => c.Id == classId);
      OpenApiSchema id = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" };

      value = relatedClass == null ? id : new OpenApiSchema { OneOf = [id, Reference(document, SchemaPrefix + ToPascalCase(relatedClass.Slug!))] };
    }

    else if (MemberTypes.IsFile(memberTypeId))
      value = Reference(document, FileSchema);

    else value = CreateMemberValueSchema(member);

    // A flag is false if it isn't set.
    return Describe(isMultiple ? ArrayOf(value) : MemberTypes.GetValueKind(memberTypeId) == MemberValueKind.Boolean ? value : OrNull(value), member.Name);
  }

  // The values of an object to create or replace (with the ID then), by the member codes in camel case (see
  // ObjectService).
  private static OpenApiSchema CreateValuesSchema(Class @class, bool isReplaced)
  {
    OpenApiSchema schema = new OpenApiSchema {
      Type = JsonSchemaType.Object,
      Description = isReplaced
        ? "Values of the object, the missing ones are cleared. It's a draft unless it's published explicitly."
        : "Values of the new object. It's a draft unless it's published explicitly.",
      Properties = new Dictionary<string, IOpenApiSchema> {
        [ObjectFields.IsPublished] = new OpenApiSchema { Type = JsonSchemaType.Boolean }
      },
      Required = new HashSet<string>()
    };

    if (isReplaced)
    {
      schema.Properties[ObjectFields.Id] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" };
      schema.Required.Add(ObjectFields.Id);
    }

    foreach (Member member in @class.Members!)
    {
      string? memberTypeId = member.MemberTypeId;

      // The files are set by their IDs (or by the file objects with the IDs, e.g. got with an object), so are the related
      // objects.
      IOpenApiSchema value = MemberTypes.IsRelation(memberTypeId) ? new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" }
        : MemberTypes.IsFile(memberTypeId) ? new OpenApiSchema { Type = JsonSchemaType.String, Description = "ID of the file (e.g. \"k3f9x2qa\")." }
        : CreateMemberValueSchema(member);

      // A required value must be set, the other ones can be cleared by null.
      bool isRequired = JsonParameters.GetBoolean(member.Parameters, MemberTypeParameters.IsRequired);

      schema.Properties[member.Code!.ToCamelCase()] = Describe(member.IsMultiple() ? OrNull(ArrayOf(value)) : isRequired ? value : OrNull(value), member.Name);

      if (isRequired)
        schema.Required.Add(member.Code!.ToCamelCase());
    }

    return schema;
  }

  // The value of a string, number, flag, or date member. A localizable string is an object with the values by culture
  // if they are all requested or set (the culture is "*").
  private static IOpenApiSchema CreateMemberValueSchema(Member member)
  {
    string? memberTypeId = member.MemberTypeId;
    MemberValueKind? valueKind = MemberTypes.GetValueKind(memberTypeId);

    if (valueKind == MemberValueKind.Boolean)
      return new OpenApiSchema { Type = JsonSchemaType.Boolean };

    if (valueKind == MemberValueKind.Integer)
      return new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" };

    if (valueKind == MemberValueKind.Decimal)
      return new OpenApiSchema { Type = JsonSchemaType.Number };

    // A date is a day of the calendar, returned as the midnight without an offset, so it isn't a "date" or "date-time"
    // of OpenAPI; a moment is (it has an offset), see DateTimeValues.
    if (memberTypeId == MemberTypes.Date)
      return new OpenApiSchema { Type = JsonSchemaType.String, Description = "Date (e.g. \"1969-07-20\"), returned as the midnight (\"1969-07-20T00:00:00\")." };

    if (valueKind == MemberValueKind.DateTime)
      return new OpenApiSchema { Type = JsonSchemaType.String, Format = "date-time", Description = "Moment with an offset or \"Z\", returned in UTC." };

    OpenApiSchema value = new OpenApiSchema { Type = JsonSchemaType.String };

    if (memberTypeId == MemberTypes.Choice)
      value.Enum = [.. MemberTypeParameters.ParseOptions(JsonParameters.GetString(member.Parameters, MemberTypeParameters.Options)).Select(o => JsonValue.Create(o)!)];

    if (!member.IsLocalizable)
      return value;

    return new OpenApiSchema {
      OneOf = [value, new OpenApiSchema { Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null } }]
    };
  }

  // The file of an image or file member (see ObjectService). A private file is only its ID for the users who can't view
  // the files.
  private static OpenApiSchema CreateFileSchema()
  {
    return new OpenApiSchema {
      Type = JsonSchemaType.Object,
      Description = "File. A private one is only its ID for the users who can't view the files.",
      Properties = new Dictionary<string, IOpenApiSchema> {
        ["id"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "ID of the file (e.g. \"k3f9x2qa\")." },
        ["name"] = new OpenApiSchema { Type = JsonSchemaType.String, Description = "Name of the file (e.g. \"photo.jpg\")." },
        ["url"] = new OpenApiSchema {
          Type = JsonSchemaType.String,
          Description = "Absolute URL of the file (e.g. \"https://example.com/files/k3f9x2qa/photo.jpg\"), with the token if it's private. An image can be resized by the parameters (e.g. \"?w=480\")."
        },
        ["contentType"] = new OpenApiSchema { Type = JsonSchemaType.String },
        ["size"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int64", Description = "Size in bytes." },
        ["isPrivate"] = new OpenApiSchema { Type = JsonSchemaType.Boolean, Description = "Whether the file is delivered only with the token." },
        ["alt"] = new OpenApiSchema {
          Description = "Alternative text of an image, an object with the texts by culture if they are all requested.",
          OneOf = [
            new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
            new OpenApiSchema { Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null } }
          ]
        }
      }
    };
  }

  // A JSON Patch document (RFC 6902): the operations on the object, the paths are the member codes in camel case (e.g.
  // "/title").
  private static OpenApiSchema CreateJsonPatchSchema()
  {
    return new OpenApiSchema {
      Type = JsonSchemaType.Array,
      Description = "JSON Patch document, the operations on the object (e.g. [{\"op\": \"replace\", \"path\": \"/title\", \"value\": \"...\"}]).",
      Items = new OpenApiSchema {
        Type = JsonSchemaType.Object,
        Properties = new Dictionary<string, IOpenApiSchema> {
          ["op"] = new OpenApiSchema { Type = JsonSchemaType.String, Enum = [.. new[] { "add", "remove", "replace", "move", "copy", "test" }.Select(o => JsonValue.Create(o)!)] },
          ["path"] = new OpenApiSchema { Type = JsonSchemaType.String },
          ["from"] = new OpenApiSchema { Type = JsonSchemaType.String },
          ["value"] = new OpenApiSchema()
        },
        Required = new HashSet<string> { "op", "path" }
      }
    };
  }

  // The value can be null too.
  private static IOpenApiSchema OrNull(IOpenApiSchema schema)
  {
    if (schema is OpenApiSchema { Type: JsonSchemaType type } valueSchema)
    {
      valueSchema.Type = type | JsonSchemaType.Null;
      valueSchema.Enum?.Add(null!);
      return valueSchema;
    }

    if (schema is OpenApiSchema { OneOf.Count: > 0 } oneOfSchema)
    {
      oneOfSchema.OneOf.Add(new OpenApiSchema { Type = JsonSchemaType.Null });
      return oneOfSchema;
    }

    return new OpenApiSchema { OneOf = [schema, new OpenApiSchema { Type = JsonSchemaType.Null }] };
  }

  private static IOpenApiSchema Describe(IOpenApiSchema schema, string? description)
  {
    if (schema is OpenApiSchema describedSchema)
      describedSchema.Description = description;

    return schema;
  }

  private static OpenApiSchema ArrayOf(IOpenApiSchema items)
  {
    return new OpenApiSchema { Type = JsonSchemaType.Array, Items = items };
  }

  private static OpenApiSchemaReference Reference(OpenApiDocument document, string schemaName)
  {
    return new OpenApiSchemaReference(schemaName, document);
  }

  // The schema names are based on the slugs, which are in kebab case (e.g. "news-articles" is "NewsArticles").
  private static string ToPascalCase(string slug)
  {
    return string.Concat(slug.Split('-', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
  }
}
