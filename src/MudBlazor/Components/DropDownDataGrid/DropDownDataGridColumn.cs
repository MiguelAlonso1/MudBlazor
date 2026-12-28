// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor;

/// <summary>
/// A text column in a dropdown data grid.
/// </summary>
/// <typeparam name="T">The type of row displayed in the dropdown.</typeparam>
/// <param name="Title">The column heading.</param>
/// <param name="Text">The function that returns the cell's display text.</param>
public sealed record DropDownDataGridColumn<T>(string Title, Func<T, string?> Text);
