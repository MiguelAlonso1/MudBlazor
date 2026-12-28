// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.Resources;
using MudBlazor.Services;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor;

/// <summary>
/// Selects one value from a popup containing multiple text columns.
/// </summary>
/// <typeparam name="T">The type of the selected row and bound value.</typeparam>
public partial class MudDropDownDataGrid<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T> : MudBaseInput<T>
{
    private readonly string _elementId = Identifier.Create("dropdown-data-grid");
    private readonly string _popupId = Identifier.Create("dropdown-data-grid-popup");
    private readonly ParameterState<bool> _openState;
    private readonly ParameterState<int> _pageSizeState;
    private readonly ParameterState<Func<DropDownDataGridState, CancellationToken, Task<GridData<T>>>?> _serverDataState;
    private MudInput<string> _input = null!;
    private IReadOnlyList<T> _rows = [];
    private int _total;
    private int _page;
    private string _search = string.Empty;
    private int _activeRow = -1;
    private int _activeColumn;
    private bool _loading;
    private bool _loadFailed;
    private bool _lastOpen;
    private bool _disposed;
    private bool _keysRegistered;
    private bool _navigationKeys;
    private bool _stopEscape;
    private bool _reloadRequired;
    private bool _preventSpace;
    private bool _preventClearShortcut;
    private CancellationTokenSource? _loadCancellation;

    [Inject] private IKeyInterceptorService KeyInterceptorService { get; set; } = null!;

    /// <summary>
    /// Mirrors horizontal keyboard movement and paging controls.
    /// </summary>
    [CascadingParameter(Name = "RightToLeft")]
    public bool RightToLeft { get; set; }

    /// <summary>
    /// Supplies the rows to select from when loading data locally.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Data)]
    public IEnumerable<T>? Items { get; set; }

    /// <summary>
    /// Defines the ordered text columns shown in the popup.
    /// </summary>
    [Parameter, EditorRequired]
    [Category(CategoryTypes.FormComponent.Data)]
    public IReadOnlyList<DropDownDataGridColumn<T>> Columns { get; set; } = [];

    /// <summary>
    /// Returns the text displayed in the input for a selected item.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public Func<T?, string?>? ToStringFunc { get; set; }

    /// <summary>
    /// Compares the selected value with rows in the popup.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public IEqualityComparer<T?>? Comparer { get; set; }

    /// <summary>
    /// Enables searching by typing in the input while the popup is open.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public bool AllowFiltering { get; set; }

    /// <summary>
    /// Overrides the default case-insensitive search across local display columns.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public Func<T, string, bool>? QuickFilter { get; set; }

    /// <summary>
    /// The number of rows on each page, or zero to show all local rows.
    /// </summary>
    /// <remarks>Server data requires a positive page size. Defaults to zero.</remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public int PageSize { get; set; }

    /// <summary>
    /// Loads one server page for the current search text, returning rows with the total filtered count.
    /// </summary>
    /// <remarks>Cannot be combined with <see cref="Items"/>. The request is cancelled when replaced or closed.</remarks>
    [Parameter, ParameterState]
    [Category(CategoryTypes.FormComponent.Data)]
    public Func<DropDownDataGridState, CancellationToken, Task<GridData<T>>>? ServerData { get; set; }

    /// <summary>
    /// The maximum height of the popup in pixels.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Appearance)]
    public int MaxHeight { get; set; } = 320;

    /// <summary>
    /// Whether the popup is open.
    /// </summary>
    [Parameter, ParameterState]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public bool Open { get; set; }

    /// <summary>
    /// Occurs when the popup is opened or closed.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>
    /// Displays a clear button to reset the selected value. The button is hidden while searching.
    /// </summary>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Behavior)]
    public bool Clearable { get; set; }

    /// <summary>
    /// The message displayed when the search returns no rows.
    /// </summary>
    /// <remarks>Defaults to the localized no-records message.</remarks>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Appearance)]
    public string? NoRecordsText { get; set; }

    /// <summary>
    /// The message displayed when an asynchronous data request fails.
    /// </summary>
    /// <remarks>Defaults to the localized load-error message.</remarks>
    [Parameter]
    [Category(CategoryTypes.FormComponent.Appearance)]
    public string? LoadErrorText { get; set; }

    /// <summary>Initializes the dropdown and its parameter state.</summary>
    public MudDropDownDataGrid()
    {
        using var scope = CreateRegisterScope();
        _openState = scope.RegisterParameter<bool>(nameof(Open)).WithParameter(() => Open)
            .WithEventCallback(() => OpenChanged);
        _pageSizeState = scope.RegisterParameter<int>(nameof(PageSize)).WithParameter(() => PageSize)
            .WithChangeHandler(OnDataConfigurationChanged);
        _serverDataState = scope.RegisterParameter<Func<DropDownDataGridState, CancellationToken, Task<GridData<T>>>?>(nameof(ServerData))
            .WithParameter(() => ServerData).WithChangeHandler(OnDataConfigurationChanged);
    }

    private void OnDataConfigurationChanged() => _reloadRequired = true;

    private bool CanInteract => !GetDisabledState() && !GetReadOnlyState();
    private string? DisplayText => _openState.Value && AllowFiltering ? _search : ConvertSet(ReadValue);
    private bool HasNextPage => _pageSizeState.Value > 0 && (long)(_page + 1) * _pageSizeState.Value < _total;
    private string PageSummary
    {
        get
        {
            var first = _total == 0 ? 0 : ((long)_page * _pageSizeState.Value) + 1;
            var last = Math.Min((long)(_page + 1) * _pageSizeState.Value, _total);
            var culture = GetCulture();
            return Localizer[LanguageResource.MudDataGridPager_InfoFormat, first.ToString("N0", culture), last.ToString("N0", culture), _total.ToString("N0", culture)];
        }
    }
    private bool ActiveCellExists => _activeRow >= 0 && _activeRow < _rows.Count && _activeColumn >= 0 && _activeColumn < Columns.Count;
    private string CellId(int row, int column) => $"{_popupId}-{row}-{column}";
    private bool IsSelected(T item) => HasValue(ReadValue) && (Comparer ?? EqualityComparer<T?>.Default).Equals(ReadValue, item);
    private string RowClass(int row) => new CssBuilder("mud-dropdown-data-grid-row")
        .AddClass("mud-dropdown-data-grid-selected", IsSelected(_rows[row])).Build();

    private Dictionary<string, object?> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object?>(UserAttributes, StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "combobox",
                ["aria-haspopup"] = "grid",
                ["aria-expanded"] = _openState.Value ? "true" : "false",
                ["aria-controls"] = _openState.Value ? _popupId : null,
                ["aria-activedescendant"] = _openState.Value && ActiveCellExists ? CellId(_activeRow, _activeColumn) : null
            };
            if (AllowFiltering)
                attributes["aria-autocomplete"] = "list";
            if (Clearable && CanInteract && !attributes.ContainsKey("aria-keyshortcuts"))
                attributes["aria-keyshortcuts"] = "Alt+Delete";
            if (!attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby") && !string.IsNullOrWhiteSpace(Label))
                attributes["aria-label"] = Label;
            return attributes;
        }
    }

    protected override string? ConvertSet(T? input) => ToStringFunc is not null ? ToStringFunc(input) : base.ConvertSet(input);

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        if (Items is not null && _serverDataState.Value is not null)
            throw new InvalidOperationException("Items and ServerData cannot both be supplied.");
        if (_pageSizeState.Value < 0 || (_serverDataState.Value is not null && _pageSizeState.Value == 0))
            throw new InvalidOperationException("PageSize must be nonnegative and positive for server data.");

        if (_openState.Value && !CanInteract)
            await CloseMenuAsync();

        if (_openState.Value && (!_lastOpen || _reloadRequired))
        {
            _page = 0;
            _search = string.Empty;
            _lastOpen = true;
            _reloadRequired = false;
            await ReloadRowsAsync();
        }
        else if (_openState.Value && _serverDataState.Value is null)
        {
            RefreshLocalRows();
        }
        else if (!_openState.Value && _lastOpen)
        {
            ResetPopup();
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await KeyInterceptorService.SubscribeAsync(_elementId,
                new KeyInterceptorOptions("mud-input-slot",
                    new KeyOptions("ArrowDown", preventDown: "key+none"),
                    new KeyOptions("ArrowUp", preventDown: "key+none"),
                    new KeyOptions("Enter", preventDown: "key+none"),
                    new KeyOptions("Escape", subscribeDown: _openState.Value, stopDown: _openState.Value ? "key+none" : "none"), new KeyOptions("Delete", preventDown: Clearable && CanInteract ? "key+alt" : "none"),
                    new KeyOptions("ArrowLeft"), new KeyOptions("ArrowRight"),
                    new KeyOptions("Home"), new KeyOptions("End"), new KeyOptions("PageUp"), new KeyOptions("PageDown"),
                    new KeyOptions(" ", preventDown: AllowFiltering ? "none" : "key+none")), keys => keys.OnKeyDownLiteral("Escape", HandleKeyAsync));
            _stopEscape = _openState.Value;
            _preventSpace = !AllowFiltering;
            _preventClearShortcut = Clearable && CanInteract;
            _keysRegistered = true;
        }

        if (_keysRegistered && _preventSpace == AllowFiltering)
        {
            _preventSpace = !AllowFiltering;
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions(" ", preventDown: _preventSpace ? "key+none" : "none"));
        }

        var preventClearShortcut = Clearable && CanInteract;
        if (_keysRegistered && _preventClearShortcut != preventClearShortcut)
        {
            _preventClearShortcut = preventClearShortcut;
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("Delete", preventDown: _preventClearShortcut ? "key+alt" : "none"));
        }

        if (_keysRegistered && _stopEscape != _openState.Value)
        {
            _stopEscape = _openState.Value;
            // While open, receive Escape through the key interceptor so it cannot bubble to a parent dialog.
            await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions("Escape", subscribeDown: _stopEscape, stopDown: _stopEscape ? "key+none" : "none"));
        }

        var navigation = _openState.Value && (ActiveCellExists || !AllowFiltering);
        if (_keysRegistered && _navigationKeys != navigation)
        {
            _navigationKeys = navigation;
            foreach (var key in new[] { "ArrowLeft", "ArrowRight", "Home", "End", "PageUp", "PageDown" })
                await KeyInterceptorService.UpdateKeyAsync(_elementId, new KeyOptions(key, preventDown: navigation ? "key+none" : "none"));
        }
        await base.OnAfterRenderAsync(firstRender);
    }

    /// <inheritdoc />
    public override ValueTask FocusAsync() => _input.FocusAsync();

    /// <summary>Opens the selection popup and loads its first page.</summary>
    public async Task OpenMenuAsync()
    {
        if (!CanInteract || _openState.Value || _disposed)
            return;
        _lastOpen = true;
        _reloadRequired = false;
        _search = string.Empty;
        _page = 0;
        await _openState.SetValueAsync(true);
        await ReloadRowsAsync();
        if (!_disposed)
            StateHasChanged();
    }

    /// <summary>Dismisses the popup without changing the selected value.</summary>
    public async Task CloseMenuAsync()
    {
        if (!_openState.Value)
            return;
        ResetPopup();
        await _openState.SetValueAsync(false);
        if (!_disposed)
            StateHasChanged();
    }

    private async Task ToggleAsync()
    {
        if (_openState.Value)
            await CloseMenuAsync();
        else
            await OpenMenuAsync();
        if (CanInteract)
            await FocusAsync();
    }

    private void ResetPopup()
    {
        _lastOpen = false;
        _loadCancellation?.Cancel();
        _loadCancellation = null;
        _search = string.Empty;
        _page = 0;
        _activeRow = -1;
        _activeColumn = 0;
        _rows = [];
        _total = 0;
        _loading = false;
        _loadFailed = false;
    }

    private async Task SearchChangedAsync(string? value)
    {
        if (!CanInteract || !AllowFiltering || _disposed || _input?.IsClearing == true)
            return;
        if (!_openState.Value)
        {
            _lastOpen = true;
            _reloadRequired = false;
            await _openState.SetValueAsync(true);
        }
        _search = value ?? string.Empty;
        _page = 0;
        _activeRow = -1;
        _activeColumn = 0;
        await ReloadRowsAsync();
    }

    private void RefreshLocalRows()
    {
        var items = Items ?? [];
        if (AllowFiltering && !string.IsNullOrEmpty(_search))
            items = items.Where(item => QuickFilter?.Invoke(item, _search)
                ?? Columns.Any(column => column.Text(item)?.Contains(_search, StringComparison.CurrentCultureIgnoreCase) == true));
        var matches = items.ToList();
        _total = matches.Count;
        if (_pageSizeState.Value > 0)
        {
            _page = Math.Min(_page, Math.Max(0, (_total - 1) / _pageSizeState.Value));
            _rows = matches.Skip(_page * _pageSizeState.Value).Take(_pageSizeState.Value).ToList();
        }
        else
            _rows = matches;
        if (_activeRow >= _rows.Count || _activeColumn >= Columns.Count)
            _activeRow = -1;
    }

    private async Task ReloadRowsAsync()
    {
        _loadCancellation?.Cancel();
        _activeRow = -1;
        _activeColumn = 0;
        _loadFailed = false;
        var serverData = _serverDataState.Value;
        if (serverData is null)
        {
            _loadCancellation = null;
            _loading = false;
            RefreshLocalRows();
            return;
        }
        using var cancellation = new CancellationTokenSource();
        _loadCancellation = cancellation;
        _loading = true;
        _rows = [];
        try
        {
            var result = await serverData(new(_search, _page, _pageSizeState.Value), cancellation.Token);
            if (ReferenceEquals(_loadCancellation, cancellation) && !cancellation.IsCancellationRequested)
            {
                _rows = result.Items.Take(_pageSizeState.Value).ToList();
                _total = Math.Max(0, result.TotalItems);
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch
        {
            if (ReferenceEquals(_loadCancellation, cancellation) && !cancellation.IsCancellationRequested)
            {
                _total = 0;
                _loadFailed = true;
            }
        }
        finally
        {
            if (ReferenceEquals(_loadCancellation, cancellation))
            {
                _loadCancellation = null;
                _loading = false;
            }
        }
    }

    private async Task ChangePageAsync(int direction)
    {
        if (!_openState.Value || _loading || _pageSizeState.Value <= 0 || !CanInteract)
            return;
        if ((direction < 0 && _page > 0) || (direction > 0 && HasNextPage))
        {
            _page += direction;
            await ReloadRowsAsync();
        }
    }

    private async Task CommitAsync(T item)
    {
        if (!CanInteract || !_openState.Value || _loading)
            return;
        if (!IsSelected(item))
            await SetValueAndUpdateTextAsync(item);
        await CloseMenuAsync();
        await FocusAsync();
    }

    private async Task ClearSelectionAsync()
    {
        if (!CanInteract || !Clearable)
            return;
        await SetValueAndUpdateTextAsync(default);
        await CloseMenuAsync();
        await FocusAsync();
    }

    private async Task HandleBlurAsync(FocusEventArgs args)
    {
        await CloseMenuAsync();
        await OnBlurredAsync(args);
    }

    private async Task HandleKeyAsync(KeyboardEventArgs args)
    {
        if (!CanInteract)
            return;
        if (args.CtrlKey || args.MetaKey || (args.ShiftKey && args.Key != "Tab"))
            return;

        switch (args.Key)
        {
            case "ArrowDown":
            case "ArrowUp":
                if (args.AltKey && args.Key == "ArrowUp" && _openState.Value)
                {
                    await CloseMenuAsync();
                    break;
                }
                var wasOpen = _openState.Value;
                await OpenMenuAsync();
                if (!args.AltKey && _rows.Count > 0)
                    _activeRow = _activeRow < 0 || !wasOpen
                        ? (args.Key == "ArrowDown" ? 0 : _rows.Count - 1)
                        : Math.Clamp(_activeRow + (args.Key == "ArrowDown" ? 1 : -1), 0, _rows.Count - 1);
                break;
            case "Enter":
                if (ActiveCellExists && _openState.Value)
                    await CommitAsync(_rows[_activeRow]);
                else
                    await OpenMenuAsync();
                break;
            case "Escape":
            case "Tab":
                await CloseMenuAsync();
                break;
            case " " when !AllowFiltering:
                if (ActiveCellExists && _openState.Value)
                    await CommitAsync(_rows[_activeRow]);
                else
                    await OpenMenuAsync();
                break;
            case "Delete" when args.AltKey && Clearable:
            case "Delete" or "Backspace" when !AllowFiltering && !_openState.Value:
                await ClearSelectionAsync();
                break;
            case "ArrowLeft" or "ArrowRight" when ActiveCellExists:
                var delta = args.Key == "ArrowRight" ? 1 : -1;
                _activeColumn = Math.Clamp(_activeColumn + (RightToLeft ? -delta : delta), 0, Columns.Count - 1);
                break;
            case "Home" when ActiveCellExists:
                _activeColumn = 0;
                break;
            case "End" when ActiveCellExists:
                _activeColumn = Columns.Count - 1;
                break;
            case "PageDown" or "PageUp" when _openState.Value:
                await ChangePageAsync(args.Key == "PageDown" ? 1 : -1);
                if (_rows.Count > 0)
                    _activeRow = 0;
                break;
            default:
                if (AllowFiltering && args.Key.Length == 1)
                    _activeRow = -1;
                break;
        }
        await InvokeKeyDownAsync(args);
    }

    /// <inheritdoc />
    protected override async ValueTask DisposeAsyncCore()
    {
        _disposed = true;
        ResetPopup();
        if (_keysRegistered)
            await KeyInterceptorService.UnsubscribeAsync(_elementId);
        await base.DisposeAsyncCore();
    }
}
