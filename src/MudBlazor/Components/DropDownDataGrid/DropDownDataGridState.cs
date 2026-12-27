// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor;

/// <summary>
/// The requested search and page for a dropdown data grid using server-side data.
/// </summary>
/// <param name="SearchText">The entered search text.</param>
/// <param name="Page">The zero-based page index.</param>
/// <param name="PageSize">The maximum result count for this page.</param>
public sealed record DropDownDataGridState(string SearchText, int Page, int PageSize);
