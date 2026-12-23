// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Api.Dto.Validators;

/// <summary>
/// Checks the form handlers by the ones available on the server (see <see cref="FormHandlerValidator"/>).
/// </summary>
public interface IFormHandlerChecker
{
  /// <summary>
  /// Checks that there is a handler with the C# class name.
  /// </summary>
  /// <param name="cSharpClassName">Full name of the C# class of the handler.</param>
  /// <returns><c>true</c> if it exists.</returns>
  bool Exists(string cSharpClassName);

  /// <summary>
  /// Checks the parameters by the handler.
  /// </summary>
  /// <param name="cSharpClassName">Full name of the C# class of the handler.</param>
  /// <param name="parameters">Parameters as a JSON object.</param>
  /// <returns>Error messages, empty if the parameters are valid.</returns>
  IEnumerable<string> GetParameterErrors(string cSharpClassName, string? parameters);
}
