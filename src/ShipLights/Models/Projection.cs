using System.Text;

namespace ShipLights.Models;

/// <summary>A light as the observer sees it: Sx metres to the right of her centre, Z metres up, Depth metres further away.</summary>
public sealed record SeenLight(NavLight Light, double Sx, double Z, double Depth);

/// <summary>What an observer sees of a vessel at night from one direction.</summary>
/// <param name="Theta">Where the observer is, in degrees clockwise from her bow.</param>
/// <param name="Span">Her overall length, tow included; the drawing scales to it, so size does not give her away.</param>
/// <param name="MaxZ">Height of her highest light, seen or not.</param>
public sealed record Picture(Vessel Vessel, double Theta, IReadOnlyList<SeenLight> Lights, double Span, double MaxZ, string Signature);

public static class Projection
{
    /// <summary>
    /// Orthographic view of the vessel from an observer at <paramref name="theta"/> degrees from her bow.
    /// The observer's right-hand direction, in her frame, is (sin θ, −cos θ): from right ahead her port side is on your right.
    /// </summary>
    public static Picture Of(Vessel v, double theta)
    {
        theta = Angles.Norm(theta);
        var t = Angles.Rad(theta);
        var (sin, cos) = (Math.Sin(t), Math.Cos(t));
        var all = LightPlan.For(v);
        var (aft, fore) = LightPlan.Extent(v);
        var centre = (aft + fore) / 2 * sin;

        var seen = all
            .Where(l => l.VisibleFrom(theta))
            .Select(l => new SeenLight(l, l.X * sin - l.Y * cos - centre, l.Z, -(l.X * cos + l.Y * sin)))
            .ToList();

        var maxZ = all.Count == 0 ? 1 : all.Max(l => l.Z);
        return new Picture(v, theta, seen, fore - aft, maxZ, Signature(seen));
    }

    /// <summary>
    /// What the eye can actually tell apart: the colours, top to bottom, with lights at the same height read left to right.
    /// Two pictures with the same signature cannot be told apart at night. Example: "W/G R" is a white above green and red.
    /// </summary>
    public static string Signature(IReadOnlyList<SeenLight> seen)
    {
        if (seen.Count == 0) return "";
        var ordered = seen.OrderByDescending(s => s.Z).ToList();
        var groups = new List<List<SeenLight>>();
        foreach (var s in ordered)
        {
            if (groups.Count > 0 && groups[^1][0].Z - s.Z < 0.3) groups[^1].Add(s);
            else groups.Add([s]);
        }
        var sb = new StringBuilder();
        foreach (var g in groups)
        {
            if (sb.Length > 0) sb.Append('/');
            sb.AppendJoin(' ', g.OrderBy(s => s.Sx).Select(s => Token(s.Light)));
        }
        return sb.ToString();
    }

    private static string Token(NavLight l) => l.Colour switch
    {
        LightColour.White => "W",
        LightColour.Red => "R",
        LightColour.Green => "G",
        _ => "Y",
    } + (l.Flashing ? "*" : "");
}
