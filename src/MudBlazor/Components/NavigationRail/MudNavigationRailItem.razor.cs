using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor.State;
using MudBlazor.Utilities;

namespace MudBlazor
{
#nullable enable

    /// <summary>
    /// A primary navigation destination in a <see cref="MudNavigationRail"/>.
    /// </summary>
    public partial class MudNavigationRailItem : MudComponentBase, IDisposable
    {
        private readonly ParameterState<string?> _href;
        private readonly ParameterState<bool> _disabled;

        public MudNavigationRailItem()
        {
            using var scope = CreateRegisterScope();
            _href = scope.RegisterParameter<string?>(nameof(Href))
                .WithParameter(() => Href)
                .WithChangeHandler(OnDestinationChanged);
            _disabled = scope.RegisterParameter<bool>(nameof(Disabled))
                .WithParameter(() => Disabled)
                .WithChangeHandler(OnDestinationChanged);
        }

        [CascadingParameter]
        private MudNavigationRail? Parent { get; set; }

        internal string? Destination => string.IsNullOrEmpty(_href.Value) ? null : _href.Value;
        internal bool IsDisabled => _disabled.Value;
        protected bool Selected => !IsDisabled && Parent?.IsSelected(this) == true;

        protected string Classname => new CssBuilder("mud-nav-rail-item")
            .AddClass("mud-nav-rail-item-selected", Selected)
            .AddClass("mud-disabled", IsDisabled)
            .AddClass(Class)
            .Build();

        /// <summary>
        /// A stable destination identifier used for selection notifications.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public string? Id { get; set; }

        /// <summary>
        /// The destination URL; without a URL the item acts as an in-page selection button.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.List.Behavior)]
        public string? Href { get; set; }

        /// <summary>
        /// The visible destination label.
        /// </summary>
        /// <remarks>
        /// Supply an aria-label or aria-labelledby attribute for icon-only destinations.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public string? Text { get; set; }

        /// <summary>
        /// The destination icon.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public string? Icon { get; set; }

        /// <summary>
        /// Prevents activation and keyboard focus.
        /// </summary>
        [Parameter, ParameterState]
        [Category(CategoryTypes.List.Behavior)]
        public bool Disabled { get; set; }

        /// <summary>
        /// An optional badge displayed on the icon.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Appearance)]
        public NavigationBarBadgeParameters BadgeParameters { get; set; } = new();

        /// <summary>
        /// Occurs when an enabled destination is activated with its primary action.
        /// </summary>
        [Parameter]
        [Category(CategoryTypes.List.Behavior)]
        public EventCallback<MouseEventArgs> OnClick { get; set; }

        protected override void OnInitialized()
        {
            base.OnInitialized();
            Parent?.Register(this);
        }

        private void OnDestinationChanged() => Parent?.RequestRefresh();

        internal void RefreshSelection() => StateHasChanged();

        protected async Task OnActivatedAsync(MouseEventArgs args)
        {
            if (IsDisabled || args.Button != 0 || args.CtrlKey || args.MetaKey || args.ShiftKey || args.AltKey)
                return;

            // An ordinary link follows browser navigation; location changes update the selected item.
            if (Destination is null && Parent is not null)
                await Parent.ActivateAsync(this);

            await OnClick.InvokeAsync(args);
        }

        /// <summary>
        /// Removes the destination from its rail.
        /// </summary>
        public void Dispose() => Parent?.Unregister(this);
    }
}
