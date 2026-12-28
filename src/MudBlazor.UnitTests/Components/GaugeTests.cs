// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using AwesomeAssertions;
using Bunit;
using NUnit.Framework;

namespace MudBlazor.UnitTests.Components
{
#nullable enable
    [TestFixture]
    public class GaugeTests : BunitTest
    {
        /// <summary>
        /// Exposes the read-only meter name and value without adding a tab stop.
        /// </summary>
        [Test]
        public void Gauge_ExposesMeterSemantics()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 40).Add(x => x.Label, "CPU"));

            var meter = comp.Find("[role=meter]");

            meter.GetAttribute("aria-label").Should().Be("CPU");
            meter.GetAttribute("aria-valuemin").Should().Be("0");
            meter.GetAttribute("aria-valuemax").Should().Be("100");
            meter.GetAttribute("aria-valuenow").Should().Be("40");
            meter.GetAttribute("aria-valuetext").Should().Be("40");
            meter.GetAttribute("aria-busy").Should().Be("false");
            meter.HasAttribute("tabindex").Should().BeFalse();
            comp.Find("svg").GetAttribute("aria-hidden").Should().Be("true");
        }

        /// <summary>
        /// Uses the caller's accessible name in preference to the visible label.
        /// </summary>
        [Test]
        public void Gauge_UserAriaLabel_OverridesLabel()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Label, "CPU").AddUnmatched("aria-label", "Server CPU"));

            comp.Find("[role=meter]").GetAttribute("aria-label").Should().Be("Server CPU");
        }

        [TestCase(-20, "0")]
        [TestCase(150, "100")]
        /// <summary>
        /// Clamps out-of-range values to the nearest endpoint.
        /// </summary>
        [TestCase(double.PositiveInfinity, "100")]
        public void Gauge_KeepsValueOnScale(double value, string expected)
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, value));

            comp.Find("[role=meter]").GetAttribute("aria-valuenow").Should().Be(expected);
        }

        /// <summary>
        /// Shows the original finite measurement without fraction rounding.
        /// </summary>
        [Test]
        public void Gauge_ShowsValueExactly()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 3.6).Add(x => x.Max, 5));

            comp.Find(".mud-gauge-value-text").TextContent.Should().Be("3.6");
        }

        /// <summary>
        /// Draws the value arc in proportion to the specified bounds.
        /// </summary>
        [Test]
        public void Gauge_ValueArc_CoversFractionOfScale()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 15).Add(x => x.Min, 10).Add(x => x.Max, 30));

            comp.Find(".mud-gauge-value").GetAttribute("stroke-dasharray").Should().Be("25 100");
        }

        /// <summary>
        /// Distinguishes the value and solid track by width rather than color alone.
        /// </summary>
        [TestCase(8, "4", "8")]
        [TestCase(16, "8", "16")]
        public void Gauge_SolidTrack_IsNarrowerThanValue(double strokeWidth, string trackWidth, string valueWidth)
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 40).Add(x => x.StrokeWidth, strokeWidth));

            var track = comp.Find(".mud-gauge-track");
            var value = comp.Find(".mud-gauge-value");
            track.GetAttribute("stroke-width").Should().Be(trackWidth);
            track.GetAttribute("stroke-dasharray").Should().BeNull();
            value.GetAttribute("stroke-width").Should().Be(valueWidth);
            track.GetAttribute("d").Should().Be(value.GetAttribute("d"));
        }

        /// <summary>
        /// Updates the drawn value when the parent changes the parameter.
        /// </summary>
        [Test]
        public async Task Gauge_ValueChange_Redraws()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 0));
            comp.FindAll(".mud-gauge-value").Should().BeEmpty();

            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Value, 60));

            comp.Find(".mud-gauge-value").GetAttribute("stroke-dasharray").Should().Be("60 100");
        }

        [TestCase(10, 10)]
        /// <summary>
        /// Shows an unavailable measurement for invalid scale bounds.
        /// </summary>
        [TestCase(100, 0)]
        public void Gauge_ScaleWithoutSpan_IsEmpty(double min, double max)
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 50).Add(x => x.Min, min).Add(x => x.Max, max).Add(x => x.Needle, true));

            comp.FindAll("[role=meter]").Should().BeEmpty();
            comp.Find("[role=status]").TextContent.Should().Contain("Value unavailable");
            comp.FindAll("[aria-valuemin], [aria-valuemax], [aria-valuenow], [aria-valuetext]").Should().BeEmpty();
            comp.FindAll(".mud-gauge-value, .mud-gauge-needle").Should().BeEmpty();
            comp.Markup.Should().NotContain("NaN").And.NotContain("Infinity");
        }

        /// <summary>
        /// Draws a valid half-circle path from left to right.
        /// </summary>
        [Test]
        public void Gauge_HalfCircle_DrawsFromLeftToRight()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.StartAngle, -90).Add(x => x.EndAngle, 90));

            comp.Find(".mud-gauge-track").GetAttribute("d").Should().Be("M 4 50 A 46 46 0 0 1 50 4 A 46 46 0 0 1 96 50");
        }

        /// <summary>
        /// Skips reversed, out-of-range and non-finite bands.
        /// </summary>
        [Test]
        public void Gauge_Ranges_SkipEmptyBands()
        {
            GaugeRange[] ranges =
            [
                new(0, 50, Color.Success),
                new(50, 100, Color.Error),
                new(70, 60, Color.Warning),
                new(120, 130, Color.Info),
                new(double.NaN, 50, Color.Info),
                new(20, double.PositiveInfinity, Color.Info)
            ];

            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Ranges, ranges));

            var bands = comp.FindAll(".mud-gauge-range");
            bands.Count.Should().Be(2);
            bands[0].ClassList.Should().Contain("mud-success-text");
            bands[1].ClassList.Should().Contain("mud-error-text");
        }

        /// <summary>
        /// Rotates the needle to the measured fraction.
        /// </summary>
        [Test]
        public void Gauge_Needle_PointsAtValue()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 50).Add(x => x.Needle, true));

            comp.Find(".mud-gauge-needle").GetAttribute("style").Should().Contain("rotate(0deg)");
        }

        /// <summary>
        /// Formats display text in the requested culture while keeping ARIA numeric values invariant.
        /// </summary>
        [Test]
        public void Gauge_FormatsWithCulture()
        {
            var comp = Context.Render<MudGauge>(p => p
                .Add(x => x.Value, 3.5)
                .Add(x => x.ValueFormat, "0.0")
                .Add(x => x.Culture, CultureInfo.GetCultureInfo("de-DE")));

            comp.Find(".mud-gauge-value-text").TextContent.Should().Be("3,5");
            comp.Find("[role=meter]").GetAttribute("aria-valuenow").Should().Be("3.5");
        }

        /// <summary>
        /// Replaces the default visible value and label with custom content.
        /// </summary>
        [Test]
        public void Gauge_ChildContent_ReplacesValueAndLabel()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Label, "CPU").AddChildContent("<b>busy</b>"));

            comp.Find(".mud-gauge-content b").TextContent.Should().Be("busy");
            comp.FindAll(".mud-gauge-value-text").Should().BeEmpty();
        }

        /// <summary>
        /// Applies the RTL layout class when the right-to-left cascade is enabled.
        /// </summary>
        [Test]
        public void Gauge_RightToLeft_AddsClass()
        {
            var comp = Context.Render<MudGauge>(p => p.AddCascadingValue("RightToLeft", true));

            comp.Find("[role=meter]").ClassList.Should().Contain("mud-gauge-rtl");
        }

        /// <summary>
        /// Supplies a localized fallback name for an otherwise unnamed meter.
        /// </summary>
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Gauge_WithoutLabel_HasFallbackName(string? label)
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Label, label));

            comp.Find("[role=meter]").GetAttribute("aria-label").Should().Be("Gauge");
        }

        /// <summary>
        /// A missing measurement never exposes an artificial numeric value.
        /// </summary>
        [Test]
        public void Gauge_NaNValue_IsUnavailable()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, double.NaN).Add(x => x.Needle, true));

            comp.FindAll("[role=meter], [aria-valuenow], .mud-gauge-value, .mud-gauge-needle").Should().BeEmpty();
            comp.Find("[role=status]").TextContent.Should().Contain("Value unavailable");
            comp.Markup.Should().NotContain("NaN");
        }

        /// <summary>
        /// Keeps the full precision of small finite scale values in ARIA attributes.
        /// </summary>
        [Test]
        public void Gauge_TinyScale_AriaPrecisionIsPreserved()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Max, 0.00001).Add(x => x.Value, 0.000005));

            var meter = comp.Find("[role=meter]");
            double.Parse(meter.GetAttribute("aria-valuemax")!, CultureInfo.InvariantCulture).Should().Be(0.00001);
            double.Parse(meter.GetAttribute("aria-valuenow")!, CultureInfo.InvariantCulture).Should().Be(0.000005);
            comp.Find(".mud-gauge-value").GetAttribute("stroke-dasharray").Should().Be("50 100");
        }

        /// <summary>
        /// Normalizes extreme finite bounds without overflow.
        /// </summary>
        [Test]
        public void Gauge_ExtremeScale_DoesNotOverflow()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Min, -double.MaxValue).Add(x => x.Max, double.MaxValue).Add(x => x.Value, 0).Add(x => x.Needle, true));

            comp.Find(".mud-gauge-value").GetAttribute("stroke-dasharray").Should().Be("50 100");
            comp.Find(".mud-gauge-needle").GetAttribute("style").Should().Contain("rotate(0deg)");
            comp.Markup.Should().NotContain("NaN").And.NotContain("Infinity");
        }

        /// <summary>
        /// Non-finite angle and stroke parameters use finite defaults for all geometry.
        /// </summary>
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Gauge_NonFiniteGeometry_UsesDefaults(double input)
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 50).Add(x => x.Needle, true)
                .Add(x => x.StartAngle, input).Add(x => x.EndAngle, input).Add(x => x.StrokeWidth, input));

            comp.Find(".mud-gauge-track").GetAttribute("stroke-width").Should().Be("4");
            comp.Find(".mud-gauge-value").GetAttribute("stroke-width").Should().Be("8");
            comp.Find(".mud-gauge-needle").GetAttribute("style").Should().Contain("rotate(0deg)");
            comp.Markup.Should().NotContain("NaN").And.NotContain("Infinity");
        }

        /// <summary>
        /// Extreme finite angle inputs are normalized before trigonometry.
        /// </summary>
        [Test]
        public void Gauge_ExtremeAngles_DoNotOverflow()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 50).Add(x => x.Needle, true)
                .Add(x => x.StartAngle, -double.MaxValue).Add(x => x.EndAngle, double.MaxValue));

            comp.FindAll(".mud-gauge-value, .mud-gauge-needle").Count.Should().Be(2);
            comp.Markup.Should().NotContain("NaN").And.NotContain("Infinity");
        }

        /// <summary>
        /// Loading shows a busy status and skeleton instead of announcing a value.
        /// </summary>
        [Test]
        public void Gauge_Loading_ShowsSkeletonInsteadOfMeter()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 40).Add(x => x.Loading, true).Add(x => x.Size, Size.Large));

            comp.FindAll("[role=meter], [aria-valuenow], .mud-gauge-svg, .mud-gauge-value-text").Should().BeEmpty();
            var status = comp.Find("[role=status]");
            status.GetAttribute("aria-label").Should().Be("Loading gauge");
            status.GetAttribute("aria-busy").Should().Be("true");
            status.ClassList.Should().Contain("mud-gauge-large");
            comp.FindAll(".mud-skeleton").Count.Should().Be(1);
        }

        /// <summary>
        /// Updates the existing gauge from a loading status back to a measured value.
        /// </summary>
        [Test]
        public async Task Gauge_Loading_OffByDefaultAndShowsValueWhenDone()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Value, 40).Add(x => x.Label, "CPU"));

            comp.FindAll(".mud-skeleton").Should().BeEmpty();
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Loading, true));
            comp.Find("[role=status]").GetAttribute("aria-label").Should().Be("CPU");
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Loading, false).Add(x => x.Value, 72));

            comp.FindAll(".mud-skeleton, [role=status]").Should().BeEmpty();
            comp.Find("[role=meter]").GetAttribute("aria-valuenow").Should().Be("72");
        }

        /// <summary>
        /// Custom loading content replaces the skeleton and normal child content only while loading.
        /// </summary>
        [Test]
        public async Task Gauge_LoadingContent_ReplacesSkeleton()
        {
            var comp = Context.Render<MudGauge>(p => p.Add(x => x.Loading, true)
                .Add(x => x.LoadingContent, builder => builder.AddMarkupContent(0, "<b>Fetching</b>"))
                .AddChildContent("<i>Measured</i>"));

            comp.Find(".mud-gauge-loading-content b").TextContent.Should().Be("Fetching");
            comp.FindAll(".mud-skeleton, .mud-gauge-content i").Should().BeEmpty();
            await comp.SetParametersAndRenderAsync(p => p.Add(x => x.Loading, false));

            comp.FindAll(".mud-gauge-loading-content").Should().BeEmpty();
            comp.Find(".mud-gauge-content i").TextContent.Should().Be("Measured");
        }
    }
}
