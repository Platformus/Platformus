// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platformus.Content.Api.Dto;
using Platformus.Content.Api.Services;

namespace Platformus.Content.Api.Controllers;

/// <summary>
/// API to transfer the data model (the classes with their members and API methods) between the servers: it's exported
/// to a file on one server and imported on another one. The import only adds the classes and members that don't exist
/// (by the codes), see <see cref="DataModelService"/>.
/// </summary>
[Route("api/v1/data-model")]
[ApiExplorerSettings]
public class DataModelController : ControllerBase
{
  /// <summary>
  /// Policy of exporting the data model.
  /// </summary>
  public const string ExportPolicyName = "DataModel.Export";

  /// <summary>
  /// Policy of importing the data model (and checking the import).
  /// </summary>
  public const string ImportPolicyName = "DataModel.Import";

  private readonly DataModelService dataModelService;

  /// <summary>
  /// Creates the controller.
  /// </summary>
  public DataModelController(DataModelService dataModelService)
  {
    this.dataModelService = dataModelService;
  }

  /// <summary>
  /// Exports the classes, with the classes their relations refer to.
  /// </summary>
  /// <param name="classIds">Comma-separated IDs of the classes (e.g. "3,7"), all of them if not set.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>200 with the data model, or 400 if the IDs are invalid.</returns>
  [HttpGet("export")]
  [Authorize(Policy = ExportPolicyName)]
  public async Task<IActionResult> ExportAsync([FromQuery(Name = "classids")] string? classIds = null, CancellationToken cancellationToken = default)
  {
    List<int>? ids = null;

    if (!string.IsNullOrWhiteSpace(classIds))
    {
      ids = [];

      foreach (string id in classIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
      {
        if (!int.TryParse(id, CultureInfo.InvariantCulture, out int classId))
          return this.Problem(statusCode: StatusCodes.Status400BadRequest, detail: $"The class ID '{id}' is invalid.");

        ids.Add(classId);
      }
    }

    return this.Ok(await this.dataModelService.ExportAsync(ids, cancellationToken));
  }

  /// <summary>
  /// Checks what the import of the data model does, without importing it.
  /// </summary>
  /// <param name="dataModel">Data model to import.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>200 with the plan (with the errors, if it can't be imported or isn't a data model).</returns>
  [HttpPost("import/plan")]
  [Authorize(Policy = ImportPolicyName)]
  public async Task<IActionResult> PlanAsync([FromBody] DataModel? dataModel, CancellationToken cancellationToken = default)
  {
    if (dataModel == null)
      return this.Ok(InvalidFilePlan());

    return this.Ok(await this.dataModelService.PlanAsync(dataModel, cancellationToken));
  }

  /// <summary>
  /// Imports the data model: creates the classes and members that don't exist. Nothing is imported if there is an error.
  /// </summary>
  /// <param name="dataModel">Data model to import.</param>
  /// <param name="cancellationToken">Token to cancel the request.</param>
  /// <returns>200 with the plan of what is done, or 400 with the plan with the errors.</returns>
  [HttpPost("import")]
  [Authorize(Policy = ImportPolicyName)]
  public async Task<IActionResult> ImportAsync([FromBody] DataModel? dataModel, CancellationToken cancellationToken = default)
  {
    if (dataModel == null)
      return this.BadRequest(InvalidFilePlan());

    DataModelImportPlan plan = await this.dataModelService.ImportAsync(dataModel, cancellationToken);

    return plan.IsValid ? this.Ok(plan) : this.BadRequest(plan);
  }

  // The body isn't a JSON object of the data model (e.g. another file is selected), so it's the error of the plan.
  private static DataModelImportPlan InvalidFilePlan()
  {
    return new DataModelImportPlan { Errors = ["The file isn't a data model of Platformus."] };
  }
}
