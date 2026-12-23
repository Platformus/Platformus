// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Shared;

/// <summary>
/// Parameter of a form handler, the admin panel shows its editor on the form handler page.
/// </summary>
/// <param name="Code">Code of the parameter in <c>FormHandler.Parameters</c> (e.g. "recipients").</param>
/// <param name="Name">
/// Name of the parameter: a key of the resources of the admin panel (e.g. "FormHandlerParameters.Recipients") or the
/// text itself, it's shown as it is if there is no such key.
/// </param>
/// <param name="Editor">Editor of the value (see <see cref="FormHandlerParameterEditors"/>).</param>
public record FormHandlerParameter(string Code, string Name, string Editor);
