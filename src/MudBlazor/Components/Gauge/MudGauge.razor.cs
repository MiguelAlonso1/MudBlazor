// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using Microsoft.AspNetCore.Components;
using MudBlazor.Utilities;

namespace MudBlazor
{
    /// <summary>
    /// Shows one measurement on a curved scale, such as a load, a score or a temperature.
    /// </summary>
    /// <seealso cref="MudProgressCircular"/>
    public partial class MudGauge : MudComponentBase
    {
        private const double DefaultStartAngle = -135;
        private const double DefaultEndAngle = 135;
        private const double DefaultStrokeWidth = 8;
        private const double RangeWidth = 3;
        private const double RangeGap = 1.5;

        protected string Classname =>
            new CssBuilder("mud-gauge")
                .AddClass($"mud-gauge-{Size.ToString().ToLowerInvariant()}")
                .AddClass($"mud-{Color.ToString().ToLowerInvariant()}-text")
                .AddClass("mud-gauge-with-needle", Needle)
                .AddClass("mud-gauge-rtl", RightToLeft)
                .AddClass(Class)
                .Build();

        /// <summary>
        /// Whether the layout is right-to-left, which mirrors the scale.
        /// </summary>
        [CascadingParameter(Name = "RightToLeft")]
        public bool RightToLeft { get; set; }

        /// <summary>
        /// The value shown by the gauge.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>.  Values outside <see cref="Min"/> and <see cref="Max"/> are drawn at the nearest end.  A <see cref="double.NaN"/> value is unavailable.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Behavior)]
        public double Value { get; set; }

        /// <summary>
        /// The lowest value of the scale.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>0</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Behavior)]
        public double Min { get; set; }

        /// <summary>
        /// The highest value of the scale.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>100</c>.  Both bounds must be finite and this value must be greater than <see cref="Min"/>; otherwise the gauge is unavailable.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Behavior)]
        public double Max { get; set; } = 100;

        /// <summary>
        /// The name of what is measured.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  Shown under the value and used as the accessible name.  Set this, or an <c>aria-label</c> or <c>aria-labelledby</c> attribute, to identify the measurement rather than the generic fallback name.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Behavior)]
        public string? Label { get; set; }

        /// <summary>
        /// The colored bands drawn along the scale.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  Ranges with non-finite or reversed bounds are omitted.  Describe the meaning of ranges in text as well as color.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public IReadOnlyList<GaugeRange>? Ranges { get; set; }

        /// <summary>
        /// The color of the value arc. The needle uses the theme text color for contrast.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Color.Primary"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public Color Color { get; set; } = Color.Primary;

        /// <summary>
        /// The size of the gauge.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="Size.Medium"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public Size Size { get; set; } = Size.Medium;

        /// <summary>
        /// The angle where the scale starts, in degrees clockwise from the top.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>-135</c>. Non-finite values use this default.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public double StartAngle { get; set; } = DefaultStartAngle;

        /// <summary>
        /// The angle where the scale ends, in degrees clockwise from the top.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>135</c>.  Non-finite values use this default. The arc covers at most a full circle.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public double EndAngle { get; set; } = DefaultEndAngle;

        /// <summary>
        /// The thickness of the value arc, in units of a 100 unit wide drawing.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>8</c>.  Non-finite values use this default. Finite values are kept between <c>1</c> and <c>25</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public double StrokeWidth { get; set; } = DefaultStrokeWidth;

        /// <summary>
        /// Shows a needle pointing at the value.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public bool Needle { get; set; }

        /// <summary>
        /// Shows the value in the middle of the gauge.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>true</c>.  Ignored when <see cref="ChildContent"/> is set.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public bool ShowValue { get; set; } = true;

        /// <summary>
        /// The format applied to the displayed value.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>.  A standard or custom numeric format string.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public string? ValueFormat { get; set; }

        /// <summary>
        /// The culture used to format the displayed value.
        /// </summary>
        /// <remarks>
        /// Defaults to <see cref="CultureInfo.InvariantCulture"/>.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public CultureInfo Culture { get; set; } = CultureInfo.InvariantCulture;

        /// <summary>
        /// Shows a placeholder while the measurement is being loaded.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>false</c>.  Replaces the value, scale and <see cref="ChildContent"/> without changing the gauge size.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Behavior)]
        public bool Loading { get; set; }

        /// <summary>
        /// Custom content displayed while loading.
        /// </summary>
        /// <remarks>
        /// Defaults to <c>null</c>, which displays a <see cref="MudSkeleton"/>. Do not place interactive controls in this content.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public RenderFragment? LoadingContent { get; set; }

        /// <summary>
        /// Custom content shown in the middle of the gauge.
        /// </summary>
        /// <remarks>
        /// Replaces the value and label.  A meter hides its content from screen readers, so do not put controls here.
        /// </remarks>
        [Parameter]
        [Category(CategoryTypes.Gauge.Appearance)]
        public RenderFragment? ChildContent { get; set; }

        private bool HasValidScale => double.IsFinite(Min) && double.IsFinite(Max) && Max > Min;

        private bool HasMeasurement => HasValidScale && !double.IsNaN(Value);

        private double EffectiveStartAngle => FiniteOrDefault(StartAngle, DefaultStartAngle) % 360;

        private double Sweep => Math.Clamp(FiniteOrDefault(EndAngle, DefaultEndAngle) - FiniteOrDefault(StartAngle, DefaultStartAngle), 0, 360);

        private double Thickness => Math.Clamp(FiniteOrDefault(StrokeWidth, DefaultStrokeWidth), 1, 25);

        private double RangeRadius => 50 - (RangeWidth / 2);

        private double ValueRadius => Ranges is { Count: > 0 }
            ? 50 - RangeWidth - RangeGap - (Thickness / 2)
            : 50 - (Thickness / 2);

        // Clamped directly rather than rebuilt from the fraction, which would turn 3.6 into 3.5999999999999996.
        private double ClampedValue => Math.Clamp(Value, Min, Max);

        private string ValueText => ClampedValue.ToString(ValueFormat, Culture);

        private string NeedleStyle => new StyleBuilder()
            .AddStyle("transform", $"rotate({Format(EffectiveStartAngle + (Fraction(Value) * Sweep))}deg)")
            .Build();

        private static double FiniteOrDefault(double value, double fallback) => double.IsFinite(value) ? value : fallback;

        // Halving the operands avoids an infinite span for bounds near opposite extremes of double.
        private double Fraction(double value)
        {
            if (!HasValidScale || double.IsNaN(value))
            {
                return 0;
            }

            var clamped = Math.Clamp(value, Min, Max);
            var span = Max - Min;
            return double.IsFinite(span)
                ? (clamped - Min) / span
                : ((clamped / 2) - (Min / 2)) / ((Max / 2) - (Min / 2));
        }

        private static string FormatAria(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        // Drawn as two halves because a single SVG arc cannot describe a full circle.
        private static string Arc(double radius, double start, double end)
        {
            var r = Format(radius);
            return $"M {Point(radius, start)} A {r} {r} 0 0 1 {Point(radius, (start + end) / 2)} A {r} {r} 0 0 1 {Point(radius, end)}";
        }

        private static string Point(double radius, double degrees)
        {
            var radians = degrees * Math.PI / 180;
            return $"{Format(50 + (radius * Math.Sin(radians)))} {Format(50 - (radius * Math.Cos(radians)))}";
        }

        private static string Format(double value) => Math.Round(value, 3).ToString(CultureInfo.InvariantCulture);
    }
}
