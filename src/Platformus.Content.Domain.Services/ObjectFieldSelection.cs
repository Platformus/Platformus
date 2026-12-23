// SPDX-FileCopyrightText: Dmitry Sikorsky <dmitry@sikorsky.pro>
// SPDX-License-Identifier: Apache-2.0

namespace Platformus.Content.Domain.Services;

// The selected fields of the objects (see ObjectService): the object fields by keys and the members by IDs.
internal sealed record ObjectFieldSelection(HashSet<string> ObjectFieldKeys, HashSet<int> MemberIds);
