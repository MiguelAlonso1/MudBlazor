// Copyright (c) MudBlazor 2021
// MudBlazor licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace MudBlazor
{
    /// <summary>
    /// A colored band drawn along the scale of a <see cref="MudGauge"/>.
    /// </summary>
    /// <param name="From">The value where the band starts.</param>
    /// <param name="To">The value where the band ends.</param>
    /// <param name="Color">The color of the band.</param>
    public sealed record GaugeRange(double From, double To, Color Color);
}
