using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
#nullable enable

    [TestFixture]
    public class NavigationRailTests : BunitTest
    {
        /// <summary>
        /// The rail renders a named navigation region and destinations use native controls.
        /// </summary>
        [Test]
        public void NavigationRail_RendersNativeNavigation()
        {
            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.AddUnmatched("aria-label", "Primary");
                builder.Add(x => x.Color, Color.Secondary);
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Browse"));
                builder.AddChildContent<MudNavigationRailItem>(p => p
                    .Add(x => x.Href, "account")
                    .AddUnmatched("aria-label", "Account"));
                builder.AddChildContent<MudNavigationRailItem>(p => p
                    .Add(x => x.Text, "Disabled")
                    .Add(x => x.Href, "disabled")
                    .Add(x => x.Disabled, true));
            });

            comp.Find("nav").GetAttribute("aria-label").Should().Be("Primary");
            comp.Find("nav").ClassList.Should().Contain("mud-nav-rail-color-secondary");
            comp.Find("button").GetAttribute("type").Should().Be("button");
            comp.Find("button").TextContent.Should().Contain("Browse");
            comp.Find("a[href='account']").GetAttribute("aria-label").Should().Be("Account");
            var disabled = comp.Find("a.mud-disabled");
            disabled.HasAttribute("href").Should().BeFalse();
            disabled.GetAttribute("tabindex").Should().Be("-1");
            disabled.GetAttribute("aria-disabled").Should().Be("true");
            comp.FindAll("[role='tab'],[role='menuitem']").Should().BeEmpty();
        }

        /// <summary>
        /// Selection changes once per enabled destination and disabled activation is ignored.
        /// </summary>
        [Test]
        public async Task NavigationRail_SelectsEnabledDestinationOnce()
        {
            var values = new List<string?>();
            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.Add(x => x.OnSelectionChange, EventCallback.Factory.Create<string?>(this, id => values.Add(id)));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Id, "browse").Add(x => x.Text, "Browse"));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Disabled").Add(x => x.Disabled, true));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Profile"));
            });

            await comp.FindAll("button")[0].ClickAsync();
            await comp.FindAll("button")[0].ClickAsync();

            comp.Instance.GetSelectedItemId().Should().Be("browse");
            comp.FindAll("button")[0].GetAttribute("aria-current").Should().Be("true");
            comp.FindAll("button")[1].HasAttribute("disabled").Should().BeTrue();
            values.Should().Equal("browse");

            await comp.FindAll("button")[2].ClickAsync();
            comp.Instance.GetSelectedItemId().Should().Be("Profile");
            comp.FindAll("button")[0].HasAttribute("aria-current").Should().BeFalse();
            comp.FindAll("button")[2].GetAttribute("aria-current").Should().Be("true");
            values.Should().Equal("browse", "Profile");
        }

        /// <summary>
        /// Routing selects the most specific matching destination and observes segment boundaries.
        /// </summary>
        [Test]
        public async Task NavigationRail_MatchesInitialAndChangedLocation()
        {
            var navigation = Context.Services.GetRequiredService<NavigationManager>();
            navigation.NavigateTo("products/details#stock");

            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Products").Add(x => x.Href, "products"));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Stock").Add(x => x.Href, "products/details#stock"));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Account").Add(x => x.Href, "account"));
            });

            await comp.WaitForAssertionAsync(() =>
            {
                comp.Instance.GetSelectedItemId().Should().Be("Stock");
                comp.Find("a[href='products/details#stock']").GetAttribute("aria-current").Should().Be("page");
            });

            await comp.InvokeAsync(() => navigation.NavigateTo("products/details#other"));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetSelectedItemId().Should().Be("Products"));

            await comp.InvokeAsync(() => navigation.NavigateTo("productshelf"));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetSelectedItemId().Should().BeNull());

            await comp.InvokeAsync(() => navigation.NavigateTo("account?view=profile"));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetSelectedItemId().Should().Be("Account"));
        }

        /// <summary>
        /// A custom route matcher receives the base-relative path, query string and fragment.
        /// </summary>
        [Test]
        public async Task NavigationRail_CustomMatcherReceivesRelativeLocation()
        {
            var navigation = Context.Services.GetRequiredService<NavigationManager>();
            var seen = new List<string?>();
            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.Add(x => x.CustomHrefComparisonFunc, (Func<string?, string?, bool>)((location, href) =>
                {
                    seen.Add(location);
                    return location == "account?tab=security#details" && href == "account";
                }));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Account").Add(x => x.Href, "account"));
            });

            await comp.InvokeAsync(() => navigation.NavigateTo("account?tab=security#details"));
            await comp.WaitForAssertionAsync(() =>
            {
                seen.Should().Contain("account?tab=security#details");
                comp.Instance.GetSelectedItemId().Should().Be("Account");
            });
        }

        /// <summary>
        /// Disabling the selected item clears the selection and reports the change.
        /// </summary>
        [Test]
        public async Task NavigationRail_DisabledSelectedItemClearsSelection()
        {
            var values = new List<string?>();
            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.Add(x => x.OnSelectionChange, EventCallback.Factory.Create<string?>(this, id => values.Add(id)));
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Browse"));
            });

            await comp.Find("button").ClickAsync();
            await comp.FindComponent<MudNavigationRailItem>().SetParametersAndRenderAsync(p => p.Add(x => x.Disabled, true));
            await comp.WaitForAssertionAsync(() => comp.Instance.GetSelectedItemId().Should().BeNull());
            values.Should().Equal("Browse", null);
        }

        /// <summary>
        /// Toggling the rail updates its bound state without replacing or selecting destinations.
        /// </summary>
        [Test]
        public async Task NavigationRail_ExpansionPreservesSelectionAndInstance()
        {
            var expanded = false;
            var comp = Context.Render<MudNavigationRail>(builder =>
            {
                builder.Bind(x => x.Expanded, expanded, value => expanded = value);
                builder.AddChildContent<MudNavigationRailItem>(p => p.Add(x => x.Text, "Browse"));
            });

            await comp.Find("button").ClickAsync();
            var item = comp.FindComponent<MudNavigationRailItem>().Instance;
            await comp.InvokeAsync(() => comp.Instance.ToggleExpandedAsync());

            expanded.Should().BeTrue();
            comp.Find("nav").ClassList.Should().Contain("mud-nav-rail-expanded");
            comp.Instance.GetSelectedItemId().Should().Be("Browse");
            comp.FindComponent<MudNavigationRailItem>().Instance.Should().BeSameAs(item);

            // Simulate the parent reapplying the new bound value before it collapses the rail.
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Expanded, expanded));
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Expanded, false));
            comp.Find("nav").ClassList.Should().NotContain("mud-nav-rail-expanded");
            comp.Instance.GetSelectedItemId().Should().Be("Browse");
        }

        /// <summary>
        /// Modifier clicks on a native link do not select the item or fire its primary callback.
        /// </summary>
        [Test]
        public async Task NavigationRail_ModifierClickPreservesNativeLink()
        {
            var clicks = 0;
            var comp = Context.Render<MudNavigationRail>(builder => builder.AddChildContent<MudNavigationRailItem>(p => p
                .Add(x => x.Text, "Account")
                .Add(x => x.Href, "account")
                .Add(x => x.OnClick, EventCallback.Factory.Create<MouseEventArgs>(this, _ => clicks++))));

            await comp.Find("a").ClickAsync(new MouseEventArgs { CtrlKey = true });

            clicks.Should().Be(0);
            comp.Instance.GetSelectedItemId().Should().BeNull();

            await comp.Find("a").ClickAsync();
            clicks.Should().Be(1);
            comp.Instance.GetSelectedItemId().Should().BeNull();
        }
    }
}
