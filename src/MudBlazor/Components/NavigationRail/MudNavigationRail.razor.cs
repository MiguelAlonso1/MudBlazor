using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using MudBlazor.Extensions;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
#nullable enable

    /// <summary>
    /// Presents primary navigation destinations in a compact or expanded vertical rail.
    /// </summary>
    public partial class MudNavigationRail : MudComponentBase, IDisposable
    {
        private readonly ParameterState<bool> _expanded;
        private readonly List<MudNavigationRailItem> _items = new();
        private MudNavigationRailItem? _selectedItem;
        private Func<string?, string?, bool>? _previousComparer;
        private bool _refreshPending = true;
        private bool _disposed;

        public MudNavigationRail()
        {
            using var scope = CreateRegisterScope();
            _expanded = scope.RegisterParameter<bool>(nameof(Expanded))
                .WithParameter(() => Expanded)
                .WithEventCallback(() => ExpandedChanged);
        }

        [Inject]
        private NavigationManager NavigationManager { get; set; } = null!;

        protected string Classname => new CssBuilder("mud-nav-rail")
            .AddClass("mud-nav-rail-expanded", _expanded.Value)
            .AddClass($"mud-nav-rail-color-{Color.ToStringFast(true)}")
            .AddClass(Class)
            .Build();

        protected string? Stylename => Style;

        /// <summary>
        /// Places the destination labels beside their icons instead of below them.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.List.Appearance)]
        public bool Expanded { get; set; }

        /// <summary>
        /// Occurs when the expanded state changes through <see cref="ToggleExpandedAsync"/>.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public EventCallback<bool> ExpandedChanged { get; set; }

        /// <summary>
        /// The color used for the selected destination.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// Content placed above the destinations, such as a logo or primary action.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public RenderFragment? HeaderContent { get; set; }

        /// <summary>
        /// The destination items displayed in this rail.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public RenderFragment? ChildContent { get; set; }

        /// <summary>
        /// Occurs when the selected destination changes; its identifier is null when no destination is selected.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public EventCallback<string?> OnSelectionChange { get; set; }

        /// <summary>
        /// Determines whether the base-relative location, including its query and fragment, matches an item's Href.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public Func<string?, string?, bool>? CustomHrefComparisonFunc { get; set; }

        /// <summary>
        /// Toggles compact or expanded presentation.
        /// </summary>
        public async Task ToggleExpandedAsync()
        {
            await _expanded.SetValueAsync(!_expanded.Value);
            StateHasChanged();
        }

        /// <summary>
        /// Returns the selected destination's Id, or its Text when Id is not set.
        /// </summary>
        public string? GetSelectedItemId() => _selectedItem?.Id ?? _selectedItem?.Text;

        protected override void OnInitialized()
        {
            base.OnInitialized();
            NavigationManager.LocationChanged += OnLocationChanged;
        }

        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            if (!Equals(_previousComparer, CustomHrefComparisonFunc))
            {
                _previousComparer = CustomHrefComparisonFunc;
                _refreshPending = true;
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            // Wait for children to register so a less specific link does not transiently become selected.
            if (_refreshPending && !_disposed)
            {
                _refreshPending = false;
                await RefreshSelectionAsync();
            }
        }

        internal void Register(MudNavigationRailItem item)
        {
            if (_disposed || _items.Contains(item))
                return;

            _items.Add(item);
            RequestRefresh();
        }

        internal void Unregister(MudNavigationRailItem item)
        {
            if (!_items.Remove(item))
                return;

            RequestRefresh();
        }

        internal void RequestRefresh()
        {
            if (_disposed)
                return;

            _refreshPending = true;
            StateHasChanged();
        }

        internal bool IsSelected(MudNavigationRailItem item) => ReferenceEquals(_selectedItem, item);

        internal Task ActivateAsync(MudNavigationRailItem item)
            => _items.Contains(item) && !item.IsDisabled ? SelectAsync(item) : Task.CompletedTask;

        private void OnLocationChanged(object? sender, LocationChangedEventArgs args)
        {
            if (!_disposed)
                _ = InvokeAsync(RequestRefresh);
        }

        private Task RefreshSelectionAsync()
        {
            var location = NavigationManager.ToBaseRelativePath(NavigationManager.Uri);
            var current = NavigationManager.ToAbsoluteUri(location);
            MudNavigationRailItem? match = null;
            var bestScore = -1;

            foreach (var item in _items)
            {
                if (item.IsDisabled || string.IsNullOrEmpty(item.Destination))
                    continue;

                var score = MatchScore(item.Destination, current, location);
                if (score > bestScore)
                {
                    match = item;
                    bestScore = score;
                }
            }

            if (match is null && _selectedItem is { IsDisabled: false, Destination: null } && _items.Contains(_selectedItem))
                return Task.CompletedTask;

            return SelectAsync(match);
        }

        private int MatchScore(string href, Uri current, string location)
        {
            if (CustomHrefComparisonFunc is { } compare)
                return compare(location, href) ? 0 : -1;

            if (!Uri.TryCreate(new Uri(NavigationManager.BaseUri), href, out var target)
                || target.Scheme != current.Scheme
                || !string.Equals(target.Authority, current.Authority, StringComparison.OrdinalIgnoreCase))
                return -1;

            var path = target.AbsolutePath.TrimEnd('/');
            var actual = current.AbsolutePath.TrimEnd('/');
            var exact = string.Equals(path, actual, StringComparison.OrdinalIgnoreCase);
            var child = path.Length > 0 && actual.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase);
            if ((!exact && !child) ||
                (target.Fragment.Length > 0 && !string.Equals(target.Fragment, current.Fragment, StringComparison.Ordinal)))
                return -1;

            return path.Length + (target.Fragment.Length > 0 ? 10000 : 0);
        }

        private async Task SelectAsync(MudNavigationRailItem? item)
        {
            if (_disposed || ReferenceEquals(item, _selectedItem))
                return;

            var previous = _selectedItem;
            _selectedItem = item;
            if (previous is not null && _items.Contains(previous))
                previous.RefreshSelection();
            item?.RefreshSelection();
            await OnSelectionChange.InvokeAsync(GetSelectedItemId());
        }

        /// <summary>
        /// Releases the navigation event subscription.
        /// </summary>
        public void Dispose()
        {
            _disposed = true;
            NavigationManager.LocationChanged -= OnLocationChanged;
        }
    }
}
