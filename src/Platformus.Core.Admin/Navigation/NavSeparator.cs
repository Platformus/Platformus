// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Core.Admin;

/// <summary>
/// Line between the elements of the navigation menu (e.g. between the classes and the menus and the forms in the
/// Content dropdown). It's shown only between the visible items, so a dropdown never starts or ends with it, and there
/// are no two of them in a row.
/// </summary>
public class NavSeparator : NavElement
{
}
