// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using System.Text.Json.Nodes;
using FluentValidation;
using FluentValidation.Results;
using Magicalizer.Domain.Services.Abstractions;
using Microsoft.EntityFrameworkCore;
using Platformus.Content.Api.Dto;
using Platformus.Content.Api.Dto.Validators;
using Platformus.Content.Filters;
using Platformus.Content.Shared;
using Platformus.Core.Data.Extensions;
using Models = Platformus.Content.Domain.Models;

namespace Platformus.Content.Api.Services;

/// <summary>
/// Exports the data model (the classes with their members and API methods) to a file and imports it on another server.
/// The import only adds: the classes and members that don't exist (by the codes) are created, the existing ones are
/// skipped and never changed or deleted, so it can be repeated (e.g. after every change of the model on a development
/// server). Everything is validated before anything is created, and nothing is imported if there is an error.
/// </summary>
public class DataModelService
{
  private static readonly JsonSerializerOptions ComparisonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

  private readonly DbContext dbContext;
  private readonly IService<int, Models.Class, ClassFilter> classService;
  private readonly IService<int, Models.Member, MemberFilter> memberService;
  private readonly IService<int, string, Models.ClassApiMethod, ClassApiMethodFilter> classApiMethodService;
  private readonly IPolicyNameChecker policyNameChecker;

  /// <summary>
  /// Creates the service.
  /// </summary>
  public DataModelService(
    DbContext dbContext,
    IService<int, Models.Class, ClassFilter> classService,
    IService<int, Models.Member, MemberFilter> memberService,
    IService<int, string, Models.ClassApiMethod, ClassApiMethodFilter> classApiMethodService,
    IPolicyNameChecker policyNameChecker
  )
  {
    this.dbContext = dbContext;
    this.classService = classService;
    this.memberService = memberService;
    this.classApiMethodService = classApiMethodService;
    this.policyNameChecker = policyNameChecker;
  }

  /// <summary>
  /// Exports the classes, with the classes their relations refer to (so the file can be imported on its own).
  /// </summary>
  /// <param name="classIds">IDs of the classes, or null for all of them.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Data model with the classes ordered by the codes.</returns>
  public async Task<DataModel> ExportAsync(IReadOnlyCollection<int>? classIds, CancellationToken cancellationToken = default)
  {
    List<Data.Entities.Class> classes = await this.GetClassesAsync(cancellationToken);
    Dictionary<int, string> codes = classes.ToDictionary(c => c.Id, c => c.Code);
    HashSet<int> exportedIds = new HashSet<int>(classIds == null ? codes.Keys : classIds.Where(codes.ContainsKey));

    // The related classes are added until there are no new ones (they can relate to other classes too).
    for (bool isAdded = true; isAdded;)
    {
      List<int> relatedIds = classes
        .Where(c => exportedIds.Contains(c.Id))
        .SelectMany(c => c.Members!)
        .Where(m => m.MemberTypeId == MemberTypes.Relation)
        .Select(m => JsonParameters.GetInteger(m.Parameters, MemberTypeParameters.Class))
        .Where(id => id != null && codes.ContainsKey(id.Value))
        .Select(id => id!.Value)
        .ToList();

      // Count (unlike Any) adds all of them.
      isAdded = relatedIds.Count(exportedIds.Add) != 0;
    }

    return new DataModel {
      Classes = classes.Where(c => exportedIds.Contains(c.Id)).OrderBy(c => c.Code).Select(c => ToDataModelClass(c, codes)).ToList()
    };
  }

  /// <summary>
  /// Checks what the import of the data model does and whether it can be done.
  /// </summary>
  /// <param name="dataModel">Data model to import.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Plan with the errors, if there are any.</returns>
  public async Task<DataModelImportPlan> PlanAsync(DataModel dataModel, CancellationToken cancellationToken = default)
  {
    return (await this.CreatePlanAsync(dataModel, cancellationToken)).Plan;
  }

  /// <summary>
  /// Imports the data model in a transaction, if it's valid (see <see cref="PlanAsync"/>).
  /// </summary>
  /// <param name="dataModel">Data model to import.</param>
  /// <param name="cancellationToken">Token to cancel the operation.</param>
  /// <returns>Plan of what is done, or with the errors (then nothing is imported).</returns>
  public async Task<DataModelImportPlan> ImportAsync(DataModel dataModel, CancellationToken cancellationToken = default)
  {
    (DataModelImportPlan plan, List<Data.Entities.Class> existingClasses) = await this.CreatePlanAsync(dataModel, cancellationToken);

    if (!plan.IsValid || !plan.HasChanges)
      return plan;

    await this.dbContext.InTransactionAsync(async () => {
      Dictionary<string, int> classIds = existingClasses.ToDictionary(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase);
      List<(DataModelClass Class, DataModelImportPlanClass PlanClass)> items = dataModel.Classes!.Zip(plan.Classes).ToList();

      // The classes are created first, so the relations of the members can refer to any of them.
      foreach ((DataModelClass @class, DataModelImportPlanClass planClass) in items.Where(i => i.PlanClass.Action == DataModelImportActions.Create))
      {
        Models.Class createdClass = await this.classService.CreateAsync(new Models.Class {
          IsSingleton = @class.IsSingleton,
          Name = @class.Name,
          PluralName = @class.PluralName,
          Code = @class.Code,
          Slug = @class.Slug,
          IsShownInMenu = @class.IsShownInMenu,
          Icon = @class.Icon,
          Group = @class.Group,
          Position = @class.Position
        }, cancellationToken);

        classIds[@class.Code!] = createdClass.Id;
      }

      foreach ((DataModelClass @class, DataModelImportPlanClass planClass) in items)
      {
        int classId = classIds[@class.Code!];
        bool isCreated = planClass.Action == DataModelImportActions.Create;

        foreach ((DataModelMember member, DataModelImportPlanMember planMember) in (@class.Members ?? []).Zip(planClass.Members))
        {
          if (planMember.Action != DataModelImportActions.Create) continue;

          await this.memberService.CreateAsync(new Models.Member {
            Class = new Models.Class { Id = classId },
            Name = member.Name,
            Code = member.Code,
            MemberTypeId = member.MemberType,
            Parameters = ToParameters(member.Parameters, code => classIds.GetValueOrDefault(code)),
            IsLocalizable = member.IsLocalizable,
            IsTitle = member.IsTitle,
            IsShownInList = member.IsShownInList,
            IsFilterable = member.IsFilterable,

            // The members of a new class keep their order, the new members of an existing class are added after its own ones.
            Position = isCreated ? member.Position : null
          }, cancellationToken);
        }

        // The access to the API of an existing class isn't changed, as it's a security setting of the server.
        if (!isCreated) continue;

        foreach (DataModelApiMethod apiMethod in @class.ApiMethods ?? [])
        {
          await this.classApiMethodService.CreateAsync(new Models.ClassApiMethod {
            Class = new Models.Class { Id = classId },
            Method = apiMethod.Method,
            PolicyName = string.IsNullOrWhiteSpace(apiMethod.PolicyName) ? null : apiMethod.PolicyName.Trim()
          }, cancellationToken);
        }
      }
    }, cancellationToken);

    return plan;
  }

  private async Task<List<Data.Entities.Class>> GetClassesAsync(CancellationToken cancellationToken)
  {
    return await this.dbContext.Set<Data.Entities.Class>()
      .AsNoTracking()
      .Include(c => c.Members)
      .Include(c => c.ApiMethods)
      .AsSplitQuery()
      .ToListAsync(cancellationToken);
  }

  private async Task<(DataModelImportPlan Plan, List<Data.Entities.Class> ExistingClasses)> CreatePlanAsync(DataModel dataModel, CancellationToken cancellationToken)
  {
    DataModelImportPlan plan = new DataModelImportPlan();
    List<Data.Entities.Class> existingClasses = await this.GetClassesAsync(cancellationToken);

    if (dataModel.Format != DataModel.FormatName)
      plan.Errors.Add("The file isn't a data model of Platformus.");

    else if (dataModel.Version != DataModel.CurrentVersion)
      plan.Errors.Add($"The version {dataModel.Version} of the data model isn't supported.");

    else if (dataModel.Classes == null || dataModel.Classes.Count == 0)
      plan.Errors.Add("The data model has no classes.");

    if (plan.Errors.Count != 0)
      return (plan, existingClasses);

    Dictionary<int, string> existingCodes = existingClasses.ToDictionary(c => c.Id, c => c.Code);
    Dictionary<string, Data.Entities.Class> existingClassesByCode = existingClasses.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);

    // The classes of the file and the existing ones the relations can refer to.
    HashSet<string> classCodes = new HashSet<string>(existingClassesByCode.Keys, StringComparer.OrdinalIgnoreCase);
    HashSet<string> fileClassCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    HashSet<string> slugs = new HashSet<string>(existingClasses.Select(c => c.Slug), StringComparer.OrdinalIgnoreCase);

    foreach (DataModelClass @class in dataModel.Classes!)
      if (!string.IsNullOrEmpty(@class.Code))
        classCodes.Add(@class.Code);

    foreach (DataModelClass @class in dataModel.Classes!)
    {
      DataModelImportPlanClass planClass = new DataModelImportPlanClass { Name = @class.Name, Code = @class.Code };
      Data.Entities.Class? existingClass = string.IsNullOrEmpty(@class.Code) ? null : existingClassesByCode.GetValueOrDefault(@class.Code);

      plan.Classes.Add(planClass);

      if (!string.IsNullOrEmpty(@class.Code) && !fileClassCodes.Add(@class.Code))
        planClass.Errors.Add($"The class {@class.Code} is in the file several times.");

      if (existingClass == null)
      {
        planClass.Action = DataModelImportActions.Create;
        planClass.Errors.AddRange(GetErrors(new ClassValidator().Validate(new Class {
          IsSingleton = @class.IsSingleton,
          Name = @class.Name,
          PluralName = @class.PluralName,
          Code = @class.Code,
          Slug = @class.Slug,
          IsShownInMenu = @class.IsShownInMenu,
          Icon = @class.Icon,
          Group = @class.Group,
          Position = @class.Position
        })));

        if (!string.IsNullOrEmpty(@class.Slug) && !slugs.Add(@class.Slug))
          planClass.Errors.Add($"The slug {@class.Slug} is used by another class.");

        await this.ValidateApiMethodsAsync(@class, planClass);
      }

      else planClass.Action = IsSame(ToDataModelClass(existingClass, existingCodes), @class) ? DataModelImportActions.Skip : DataModelImportActions.SkipDifferent;

      List<Data.Entities.Member> existingMembers = existingClass?.Members?.ToList() ?? [];
      HashSet<string> memberCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

      foreach (DataModelMember member in @class.Members ?? [])
      {
        DataModelImportPlanMember planMember = new DataModelImportPlanMember { Name = member.Name, Code = member.Code };
        Data.Entities.Member? existingMember = existingMembers.FirstOrDefault(m => string.Equals(m.Code, member.Code, StringComparison.OrdinalIgnoreCase));

        planClass.Members.Add(planMember);

        if (!string.IsNullOrEmpty(member.Code) && !memberCodes.Add(member.Code))
          planMember.Errors.Add($"The member {member.Code} is in the class several times.");

        if (existingMember != null)
        {
          planMember.Action = IsSame(ToDataModelMember(existingMember, existingCodes), member) ? DataModelImportActions.Skip : DataModelImportActions.SkipDifferent;
          continue;
        }

        planMember.Action = DataModelImportActions.Create;
        planMember.Errors.AddRange(ValidateMember(member, classCodes));
      }
    }

    return (plan, existingClasses);
  }

  private async Task ValidateApiMethodsAsync(DataModelClass @class, DataModelImportPlanClass planClass)
  {
    HashSet<string> methods = [];

    foreach (DataModelApiMethod apiMethod in @class.ApiMethods ?? [])
    {
      if (apiMethod.Method == null || !ApiMethods.All.Contains(apiMethod.Method))
        planClass.Errors.Add($"There is no API method {apiMethod.Method}.");

      else if (!methods.Add(apiMethod.Method))
        planClass.Errors.Add($"The API method {apiMethod.Method} is in the class several times.");

      // The policies are in the code of the app, so they must exist on this server too.
      if (!string.IsNullOrWhiteSpace(apiMethod.PolicyName) && !await this.policyNameChecker.ExistsAsync(apiMethod.PolicyName.Trim()))
        planClass.Errors.Add($"There is no policy {apiMethod.PolicyName} of the API method {apiMethod.Method} on this server.");
    }
  }

  private static IEnumerable<string> ValidateMember(DataModelMember member, HashSet<string> classCodes)
  {
    // The relation is validated by the class code, the parameters are saved with its ID.
    ValidationResult result = new MemberValidator(validateClass: false).Validate(new Member {
      Name = member.Name,
      Code = member.Code,
      MemberTypeId = member.MemberType,
      IsLocalizable = member.IsLocalizable,
      IsTitle = member.IsTitle,
      IsFilterable = member.IsFilterable,
      Position = member.Position ?? 0
    });

    foreach (string error in GetErrors(result))
      yield return error;

    if (member.MemberType == MemberTypes.Relation)
    {
      string? classCode = GetClassCode(member.Parameters);

      if (classCode == null)
        yield return "The related class isn't set.";

      else if (!classCodes.Contains(classCode))
        yield return $"The related class {classCode} isn't in the file or on this server.";
    }
  }

  private static IEnumerable<string> GetErrors(ValidationResult result)
  {
    return result.Errors.Select(f => $"{f.PropertyName}: {f.ErrorMessage}");
  }

  // The data models are compared by their JSON (the positions aren't compared, the order of the members can differ).
  private static bool IsSame(DataModelClass existingClass, DataModelClass @class)
  {
    return Serialize(new { existingClass.IsSingleton, existingClass.Name, existingClass.PluralName, existingClass.Code, existingClass.Slug, existingClass.IsShownInMenu, existingClass.Icon, existingClass.Group, existingClass.Position })
      == Serialize(new { @class.IsSingleton, @class.Name, @class.PluralName, @class.Code, @class.Slug, @class.IsShownInMenu, @class.Icon, @class.Group, @class.Position });
  }

  private static bool IsSame(DataModelMember existingMember, DataModelMember member)
  {
    static string SerializeMember(DataModelMember m) => Serialize(new {
      m.Name,
      m.Code,
      m.MemberType,
      Parameters = m.Parameters == null || m.Parameters.Count == 0 ? null : new JsonObject(m.Parameters.OrderBy(p => p.Key).Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone()))),
      m.IsLocalizable,
      m.IsTitle,
      m.IsShownInList,
      m.IsFilterable
    });

    return SerializeMember(existingMember) == SerializeMember(member);
  }

  private static string Serialize(object value)
  {
    return JsonSerializer.Serialize(value, ComparisonOptions);
  }

  private static DataModelClass ToDataModelClass(Data.Entities.Class @class, Dictionary<int, string> codes)
  {
    return new DataModelClass {
      IsSingleton = @class.IsSingleton,
      Name = @class.Name,
      PluralName = @class.PluralName,
      Code = @class.Code,
      Slug = @class.Slug,
      IsShownInMenu = @class.IsShownInMenu,
      Icon = @class.Icon,
      Group = @class.Group,
      Position = @class.Position,
      Members = @class.Members?.OrderBy(m => m.Position).Select(m => ToDataModelMember(m, codes)).ToList(),
      ApiMethods = @class.ApiMethods?
        .OrderBy(am => Array.IndexOf(ApiMethods.All, am.Method))
        .Select(am => new DataModelApiMethod { Method = am.Method, PolicyName = am.PolicyName })
        .ToList()
    };
  }

  private static DataModelMember ToDataModelMember(Data.Entities.Member member, Dictionary<int, string> codes)
  {
    JsonObject? parameters = string.IsNullOrEmpty(member.Parameters) ? null : JsonNode.Parse(member.Parameters) as JsonObject;

    // The related class is referenced by the code, as the IDs differ between the servers.
    if (parameters?[MemberTypeParameters.Class] is JsonValue classId && classId.TryGetValue(out int id))
      parameters[MemberTypeParameters.Class] = codes.GetValueOrDefault(id);

    return new DataModelMember {
      Name = member.Name,
      Code = member.Code,
      MemberType = member.MemberTypeId,
      Parameters = parameters,
      IsLocalizable = member.IsLocalizable,
      IsTitle = member.IsTitle,
      IsShownInList = member.IsShownInList,
      IsFilterable = member.IsFilterable,
      Position = member.Position
    };
  }

  private static string? GetClassCode(JsonObject? parameters)
  {
    return parameters?[MemberTypeParameters.Class] is JsonValue value && value.TryGetValue(out string? code) && !string.IsNullOrWhiteSpace(code) ? code : null;
  }

  // The parameters as they are stored, with the ID of the related class instead of its code.
  private static string? ToParameters(JsonObject? parameters, Func<string, int> getClassId)
  {
    if (parameters == null || parameters.Count == 0)
      return null;

    JsonObject result = (JsonObject)parameters.DeepClone();

    if (GetClassCode(parameters) is string classCode)
      result[MemberTypeParameters.Class] = getClassId(classCode);

    return result.ToJsonString();
  }
}
