using System.Globalization;

namespace ShipLights.Models;

public static class Angles
{
    /// <summary>0 ≤ result &lt; 360.</summary>
    public static double Norm(double d)
    {
        d %= 360;
        return d < 0 ? d + 360 : d;
    }

    /// <summary>-180 &lt; result ≤ 180.</summary>
    public static double Signed(double d)
    {
        d = Norm(d);
        return d > 180 ? d - 360 : d;
    }

    public static double Rad(double d) => d * Math.PI / 180;

    /// <summary>Three-digit compass notation, e.g. 007.</summary>
    public static string Three(double d) =>
        ((int)Math.Round(Norm(d)) % 360).ToString("000", CultureInfo.InvariantCulture) + "°";
}

public enum LightColour { White, Red, Green, Yellow }

/// <summary>
/// One navigation light in the vessel's own frame: X forward of midships, Y to starboard, Z above the water (metres).
/// It shows over an arc that starts at <see cref="From"/> degrees from right ahead and runs clockwise for <see cref="Span"/> degrees.
/// </summary>
public sealed record NavLight(string Name, LightColour Colour, double X, double Y, double Z, double From, double Span, bool Flashing = false)
{
    public bool AllRound => Span >= 360;

    /// <summary>Is the light seen by an observer at <paramref name="theta"/> degrees from her bow (clockwise)?</summary>
    public bool VisibleFrom(double theta) => Span >= 360 || Angles.Norm(theta - From) <= Span;
}

/// <summary>The COLREG arcs (Annex I/Rule 21). Sidelights get a few degrees of overlap across the bow, as real screens do.</summary>
public static class Arcs
{
    public const double SidelightOverlap = 3;

    /// <summary>Within this many degrees of right ahead both sidelights show: she is head-on.</summary>
    public const double HeadOn = SidelightOverlap;

    public static NavLight Masthead(string name, double x, double z) =>
        new(name, LightColour.White, x, 0, z, 247.5, 225);

    public static NavLight Starboard(double x, double halfBeam, double z, string name = "Starboard sidelight") =>
        new(name, LightColour.Green, x, halfBeam, z, 360 - SidelightOverlap, 112.5 + SidelightOverlap);

    public static NavLight Port(double x, double halfBeam, double z, string name = "Port sidelight") =>
        new(name, LightColour.Red, x, -halfBeam, z, 247.5, 112.5 + SidelightOverlap);

    public static NavLight Stern(double x, double z, string name = "Sternlight") =>
        new(name, LightColour.White, x, 0, z, 112.5, 135);

    public static NavLight Towing(double x, double z) =>
        new("Towing light", LightColour.Yellow, x, 0, z, 112.5, 135);

    public static NavLight AllRound(string name, LightColour colour, double x, double y, double z, bool flashing = false) =>
        new(name, colour, x, y, z, 0, 360, flashing);

    /// <summary>The observer is in her stern arc (more than 22.5° abaft her beam).</summary>
    public static bool InSternArc(double theta)
    {
        var t = Angles.Norm(theta);
        return t > 112.5 && t < 247.5;
    }
}
