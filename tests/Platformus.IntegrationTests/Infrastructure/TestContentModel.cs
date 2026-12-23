// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.IntegrationTests.Infrastructure;

/// <summary>
/// Classes of the content tests: <see cref="Tour"/> has the members of all the types, <see cref="Category"/> and
/// <see cref="Tag"/> are the related classes (a single and a multiple relation).
/// </summary>
public record TestContentModel(TestClass Tour, TestClass Category, TestClass Tag);
