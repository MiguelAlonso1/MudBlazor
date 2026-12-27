using AwesomeAssertions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor.Extensions;
using MudBlazor.Resources;
using NUnit.Framework;

#nullable enable

namespace MudBlazor.UnitTests.Components;

[TestFixture]
public class DropDownDataGridTests : BunitTest
{
    private static IReadOnlyList<DropDownDataGridColumn<string>> Columns =>
        [new("Name", value => value), new("Length", value => value.Length.ToString())];

    /// <summary>
    /// Clicking a row commits the selected item and closes the popup.
    /// </summary>
    [Test]
    public async Task SelectByRowClickUpdatesValueAndClosesPopup()
    {
        var provider = Context.Render<MudPopoverProvider>();
        string? value = null;
        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Items, new[] { "Paris", "Madrid" })
            .Add(x => x.Columns, Columns)
            .Add(x => x.ValueChanged, item => value = item));

        await component.InvokeAsync(() => component.Instance.OpenMenuAsync());

        component.Find("input[role=combobox]").GetAttribute("aria-expanded").Should().Be("true");
        provider.Find("table[role=grid]").GetAttribute("aria-readonly").Should().Be("true");
        await provider.FindAll("tbody tr")[1].ClickAsync();
        value.Should().Be("Madrid");
        component.Find("input[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");
        provider.FindAll("table[role=grid]").Should().BeEmpty();
    }

    /// <summary>
    /// Keyboard movement references a grid cell and Enter commits its row.
    /// </summary>
    [Test]
    public async Task KeyboardNavigationReferencesGridCellAndCommits()
    {
        var provider = Context.Render<MudPopoverProvider>();
        string? value = null;
        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Items, new[] { "Paris", "Madrid" })
            .Add(x => x.Columns, Columns)
            .Add(x => x.ValueChanged, item => value = item));

        await component.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        var input = component.Find("input[role=combobox]");
        var active = input.GetAttribute("aria-activedescendant");
        active.Should().NotBeNullOrEmpty();
        provider.Find($"[id='{active}']").TextContent.Should().Be("Paris");
        await input.KeyDownAsync(new KeyboardEventArgs { Key = "ArrowRight" });
        active = component.Find("input[role=combobox]").GetAttribute("aria-activedescendant");
        provider.Find($"[id='{active}']").TextContent.Should().Be("5");
        await component.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });
        value.Should().Be("Paris");
    }

    /// <summary>
    /// Filtering and dismissal leave the committed selection unchanged.
    /// </summary>
    [Test]
    public async Task FilteringAndEscapePreservePreviouslySelectedValue()
    {
        var provider = Context.Render<MudPopoverProvider>();
        var changes = 0;
        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Value, "Paris")
            .Add(x => x.Items, new[] { "Paris", "Madrid", "Rome" })
            .Add(x => x.Columns, Columns)
            .Add(x => x.AllowFiltering, true)
            .Add(x => x.PageSize, 1)
            .Add(x => x.ValueChanged, _ => changes++));

        await component.InvokeAsync(() => component.Instance.OpenMenuAsync());
        await component.Find("input[role=combobox]").InputAsync("Madrid");
        provider.Find("tbody tr").TextContent.Should().Contain("Madrid");
        await component.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        changes.Should().Be(0);
        component.Find("input[role=combobox]").GetAttribute("value").Should().Be("Paris");
    }

    /// <summary>
    /// A read-only selector cannot open its popup.
    /// </summary>
    [Test]
    public async Task ReadOnlyDoesNotOpen()
    {
        Context.Render<MudPopoverProvider>();
        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.ReadOnly, true)
            .Add(x => x.Columns, Columns));

        await component.InvokeAsync(() => component.Instance.OpenMenuAsync());
        component.Find("input[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");
    }

    /// <summary>
    /// The native input clear button removes the selected value without opening the grid or fetching server data.
    /// </summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task ClearButtonClearsSelectionWithoutOpeningGrid(bool allowFiltering)
    {
        var provider = Context.Render<MudPopoverProvider>();
        var requests = 0;
        var changes = 0;
        Task<GridData<string>> Load(DropDownDataGridState state, CancellationToken token)
        {
            requests++;
            return Task.FromResult(new GridData<string> { Items = ["Paris"], TotalItems = 1 });
        }

        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Value, "Paris")
            .Add(x => x.Columns, Columns)
            .Add(x => x.ServerData, Load)
            .Add(x => x.PageSize, 1)
            .Add(x => x.Clearable, true)
            .Add(x => x.AllowFiltering, allowFiltering)
            .Add(x => x.ValueChanged, _ => changes++));

        await component.Find(".mud-input button.mud-input-clear-button").ClickAsync();

        changes.Should().Be(1);
        requests.Should().Be(0);
        component.Instance.GetState(x => x.Value).Should().BeNull();
        component.Find("input[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");
        provider.FindAll("table[role=grid]").Should().BeEmpty();
        component.FindAll(".mud-input-clear-button").Should().BeEmpty();
    }

    /// <summary>
    /// Editable combobox users can clear the committed selection from the keyboard.
    /// </summary>
    [Test]
    public async Task EditableComboboxAltDeleteClearsSelection()
    {
        var provider = Context.Render<MudPopoverProvider>();
        var changes = 0;
        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Value, "Paris")
            .Add(x => x.Items, new[] { "Paris", "Madrid" })
            .Add(x => x.Columns, Columns)
            .Add(x => x.Clearable, true)
            .Add(x => x.AllowFiltering, true)
            .Add(x => x.ValueChanged, _ => changes++));

        component.Find("input[role=combobox]").GetAttribute("aria-keyshortcuts").Should().Be("Alt+Delete");
        await component.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "Delete", AltKey = true });

        changes.Should().Be(1);
        component.Instance.GetState(x => x.Value).Should().BeNull();
        component.Find("input[role=combobox]").GetAttribute("aria-expanded").Should().Be("false");
        provider.FindAll("table[role=grid]").Should().BeEmpty();
    }

    /// <summary>
    /// Server paging and filtering preserve the previously selected value.
    /// </summary>
    [Test]
    public async Task ServerDataReceivesSearchAndPageWithoutChangingSelection()
    {
        var provider = Context.Render<MudPopoverProvider>();
        var requests = new List<DropDownDataGridState>();
        Task<GridData<string>> Load(DropDownDataGridState state, CancellationToken token)
        {
            requests.Add(state);
            return Task.FromResult(new GridData<string>
            {
                Items = [$"{state.SearchText}{state.Page}"],
                TotalItems = 2
            });
        }

        var component = Context.Render<MudDropDownDataGrid<string>>(parameters => parameters
            .Add(x => x.Label, "Cities")
            .Add(x => x.Value, "Paris")
            .Add(x => x.Columns, Columns)
            .Add(x => x.ServerData, Load)
            .Add(x => x.AllowFiltering, true)
            .Add(x => x.PageSize, 1));

        await component.InvokeAsync(() => component.Instance.OpenMenuAsync());
        await component.Find("input[role=combobox]").InputAsync("City");
        await component.Find("input[role=combobox]").KeyDownAsync(new KeyboardEventArgs { Key = "PageDown" });
        requests.Should().Equal(new DropDownDataGridState("", 0, 1), new DropDownDataGridState("City", 0, 1), new DropDownDataGridState("City", 1, 1));
        provider.Find("tbody tr").TextContent.Should().Contain("City1");
        component.Instance.GetState(x => x.Value).Should().Be("Paris");
    }
    /// <summary>
    /// Default empty messages and page ranges use the configured localizer; explicit messages override it.
    /// </summary>
    [Test]
    public async Task EmptyMessageAndPageSummaryAreLocalized()
    {
        var interceptor = new Mock<ILocalizationInterceptor>();
        interceptor.Setup(x => x.Handle(It.IsAny<string>(), It.IsAny<object[]>())).Returns((string key, object[] _) => new LocalizedString(key, key));
        interceptor.Setup(x => x.Handle(LanguageResource.MudDropDownDataGrid_NoRecords))
            .Returns(new LocalizedString(LanguageResource.MudDropDownDataGrid_NoRecords, "Aucun résultat"));
        interceptor.Setup(x => x.Handle(LanguageResource.MudDataGridPager_InfoFormat, It.IsAny<object[]>()))
            .Returns((string key, object[] args) => new LocalizedString(key, string.Format("{0} à {1} sur {2}", args)));
        Context.Services.AddSingleton(new InternalMudLocalizer(interceptor.Object));

        var provider = Context.Render<MudPopoverProvider>();
        var comp = Context.Render<MudDropDownDataGrid<string>>(p => p
            .Add(x => x.Label, "Cities")
            .Add(x => x.Items, new[] { "Paris", "Madrid", "Rome" })
            .Add(x => x.Columns, Columns)
            .Add(x => x.PageSize, 2)
            .Add(x => x.AllowFiltering, true));

        await comp.InvokeAsync(() => comp.Instance.OpenMenuAsync());
        provider.Find(".mud-dropdown-data-grid-pager [role=status]").TextContent.Should().Be("1 à 2 sur 3");

        await comp.Find("input[role=combobox]").InputAsync("unmatched");
        provider.Markup.Should().Contain("Aucun résultat");
        provider.Find(".mud-dropdown-data-grid-pager [role=status]").TextContent.Should().Be("0 à 0 sur 0");

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.NoRecordsText, "Custom empty"));
        provider.Markup.Should().Contain("Custom empty");
    }

    /// <summary>
    /// Default server failure text is localized and can be overridden.
    /// </summary>
    [Test]
    public async Task LoadErrorUsesLocalizedDefaultAndOverride()
    {
        var interceptor = new Mock<ILocalizationInterceptor>();
        interceptor.Setup(x => x.Handle(It.IsAny<string>(), It.IsAny<object[]>())).Returns((string key, object[] _) => new LocalizedString(key, key));
        interceptor.Setup(x => x.Handle(LanguageResource.MudDropDownDataGrid_LoadError))
            .Returns(new LocalizedString(LanguageResource.MudDropDownDataGrid_LoadError, "Échec du chargement"));
        interceptor.Setup(x => x.Handle(LanguageResource.MudDataGridPager_InfoFormat, It.IsAny<object[]>()))
            .Returns(new LocalizedString(LanguageResource.MudDataGridPager_InfoFormat, "0"));
        Context.Services.AddSingleton(new InternalMudLocalizer(interceptor.Object));
        var provider = Context.Render<MudPopoverProvider>();
        var comp = Context.Render<MudDropDownDataGrid<string>>(p => p
            .Add(x => x.Label, "Cities")
            .Add(x => x.Columns, Columns)
            .Add(x => x.PageSize, 1)
            .Add(x => x.ServerData, (_, _) => Task.FromException<GridData<string>>(new InvalidOperationException("Request failed"))));

        await comp.InvokeAsync(() => comp.Instance.OpenMenuAsync());
        provider.Find("[role=alert]").TextContent.Should().Be("Échec du chargement");

        await comp.SetParametersAndRenderAsync(p => p.Add(x => x.LoadErrorText, "Custom failure"));
        provider.Find("[role=alert]").TextContent.Should().Be("Custom failure");
    }

}
