// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

using FluentValidation;

namespace Platformus.Content.Admin.Pages.Objects;

/// <summary>
/// Validates the <see cref="ObjectForm"/>. It has no rules (the values of the members are validated by the page and the
/// API), but the form validates its model with the registered validator, so it's needed.
/// </summary>
public class ObjectFormValidator : AbstractValidator<ObjectForm>
{
}
