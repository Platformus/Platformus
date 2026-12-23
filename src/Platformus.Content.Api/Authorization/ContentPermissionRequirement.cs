// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using Microsoft.AspNetCore.Authorization;

namespace Platformus.Content.Api.Authorization;

/// <summary>
/// Requirement satisfied if the user has any content permission, to all the content or to the objects of a class (see
/// <see cref="ContentPermissionAuthorizationHandler"/>).
/// It allows the data the content editors need (e.g. the classes or the cultures) to the ones who can access the
/// objects of some classes only. The files need their own permissions.
/// </summary>
public class ContentPermissionRequirement : IAuthorizationRequirement
{
}
