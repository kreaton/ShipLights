using System.Globalization;

namespace ShipLights.Models;

public enum VesselKind
{
    Power,
    PowerLarge,
    Sailing,
    Towing,
    Trawler,
    Fishing,
    NotUnderCommand,
    RestrictedManoeuvre,
    Dredger,
    ConstrainedByDraught,
    Pilot,
    Hovercraft,
    Anchored,
    Aground,
}

/// <param name="CanMove">She can be under way and making way.</param>
/// <param name="CanStop">She can also be shown not making way (her lights change).</param>
/// <param name="Privileged">A power-driven vessel must keep out of her way, or avoid impeding her (Rule 18).</param>
public sealed record KindInfo(
    VesselKind Kind, string Name, string Rule, string Lights, string Hint,
    double MinLength, double MaxLength, double MinKnots, double MaxKnots,
    bool CanMove, bool CanStop, bool Privileged);

/// <summary>A vessel with everything that decides her lights.</summary>
/// <param name="Variant">Power: 1 = under 12 m. Sailing: 0 sidelights + sternlight, 1 masthead tricolour, 2 with red over green. Trawler: 1 shows the masthead light.</param>
/// <param name="TowLength">Towing: stern of the tug to the after end of the tow (m).</param>
/// <param name="ObstructionSide">Dredger: +1 obstruction to starboard, -1 to port.</param>
public sealed record Vessel(
    VesselKind Kind, double Length, bool MakingWay, int Variant = 0,
    double TowLength = 0, double TowedLength = 0, int ObstructionSide = 1)
{
    public KindInfo Info => Kinds.Of(Kind);

    /// <summary>Under way and making way through the water.</summary>
    public bool Moving => MakingWay && Info.CanMove;

    public string Describe()
    {
        var m = Length.ToString("0", CultureInfo.InvariantCulture) + " m";
        var extra = Kind switch
        {
            VesselKind.Power when Variant == 1 => ", under 12 m",
            VesselKind.Sailing when Variant == 1 => ", lights in a masthead tricolour",
            VesselKind.Sailing when Variant == 2 => ", also showing red over green at the masthead",
            VesselKind.Towing => $", tow {TowLength.ToString("0", CultureInfo.InvariantCulture)} m long",
            VesselKind.Trawler when Variant == 1 && Length < 50 => ", showing the optional masthead light",
            VesselKind.Dredger => ObstructionSide > 0 ? ", obstruction on her starboard side" : ", obstruction on her port side",
            _ => "",
        };
        var way = Info.CanMove ? (MakingWay ? ", making way" : ", not making way") : "";
        return $"{Info.Name}, {m}{extra}{way}";
    }
}

public static class Kinds
{
    public static readonly IReadOnlyList<KindInfo> All =
    [
        new(VesselKind.Power, "Power-driven vessel under 50 m", "Rule 23(a)",
            "One masthead light, sidelights and a sternlight. Under 12 m she may show one all-round white light and combined sidelights instead.",
            "One white above a red and/or green: an ordinary motor vessel.",
            6, 48, 7, 20, true, false, false),
        new(VesselKind.PowerLarge, "Power-driven vessel 50 m or more", "Rule 23(a)",
            "Two masthead lights, the after one higher, sidelights and a sternlight.",
            "The two whites are range lights. In line: she is heading for you. The wider they open, the more of her side you see; the lower one is forward.",
            60, 300, 10, 20, true, false, false),
        new(VesselKind.Sailing, "Sailing vessel under way", "Rule 25",
            "Sidelights and a sternlight but no masthead light. Under 20 m they may be combined in a tricolour at the masthead. She may also show all-round red over green at the masthead.",
            "Colours with no white above them: sail. \"Red over green, sailing machine.\"",
            7, 35, 4, 7, true, false, true),
        new(VesselKind.Towing, "Power-driven vessel towing", "Rule 24(a)",
            "Two masthead lights in a vertical line (three if the tow is over 200 m), sidelights, a sternlight and a yellow towing light above it. The tow shows sidelights and a sternlight.",
            "Count the whites in the vertical line: two = tow under 200 m, three = over 200 m. Never pass between a tug and her tow.",
            25, 45, 5, 8, true, false, false),
        new(VesselKind.Trawler, "Vessel engaged in trawling", "Rule 26(b)",
            "All-round green over white, and a masthead light abaft and higher than the green (optional under 50 m). Sidelights and a sternlight only when making way.",
            "\"Green over white, trawling tonight.\"",
            15, 70, 2.5, 4.5, true, true, true),
        new(VesselKind.Fishing, "Vessel engaged in fishing (not trawling)", "Rule 26(c)",
            "All-round red over white. Sidelights and a sternlight only when making way.",
            "\"Red over white, fishing tonight.\"",
            12, 40, 1, 4, true, true, true),
        new(VesselKind.NotUnderCommand, "Vessel not under command", "Rule 27(a)",
            "Two all-round red lights in a vertical line. Sidelights and a sternlight only when making way, and never a masthead light.",
            "\"Red over red, the captain is dead.\"",
            25, 200, 1, 4, true, true, true),
        new(VesselKind.RestrictedManoeuvre, "Vessel restricted in her ability to manoeuvre", "Rule 27(b)",
            "All-round red, white, red in a vertical line. When making way also masthead light(s), sidelights and a sternlight.",
            "Red-white-red: her work keeps her from getting out of your way (cable laying, servicing a buoy, replenishing at sea…).",
            25, 150, 3, 8, true, true, true),
        new(VesselKind.Dredger, "Dredger / underwater operations", "Rule 27(d)",
            "Red-white-red, plus two all-round reds on the side with the obstruction and two all-round greens on the side where you may pass. Masthead light(s), sidelights and a sternlight when making way.",
            "Pass on the side with the two greens. The two reds mark the obstruction.",
            40, 120, 1, 3, true, true, true),
        new(VesselKind.ConstrainedByDraught, "Vessel constrained by her draught", "Rule 28",
            "Three all-round red lights in a vertical line, as well as the lights of a power-driven vessel.",
            "Three reds: she can only use the deep channel. Do not impede her.",
            150, 330, 8, 14, true, false, true),
        new(VesselKind.Pilot, "Pilot vessel on duty", "Rule 29",
            "All-round white over red at or near the masthead. Sidelights and a sternlight when under way.",
            "\"White over red, pilot ahead.\"",
            14, 25, 8, 14, true, false, false),
        new(VesselKind.Hovercraft, "Air-cushion vessel (hovercraft)", "Rule 23(b)",
            "The lights of a power-driven vessel plus an all-round flashing yellow light.",
            "A quick-flashing yellow above the white: an air-cushion vessel, and she is fast.",
            20, 48, 25, 40, true, false, false),
        new(VesselKind.Anchored, "Vessel at anchor", "Rule 30(a)",
            "Under 50 m: one all-round white light. 50 m or more: an all-round white forward and a lower one aft.",
            "White only and no colours: at anchor (or you are looking at someone's stern).",
            10, 250, 0, 0, false, false, false),
        new(VesselKind.Aground, "Vessel aground", "Rule 30(d)",
            "Her anchor light(s) plus two all-round red lights in a vertical line.",
            "Anchor lights with red over red: aground. The water is shallow there, stay well away.",
            25, 200, 0, 0, false, false, false),
    ];

    private static readonly Dictionary<VesselKind, KindInfo> ByKind = All.ToDictionary(k => k.Kind);

    public static KindInfo Of(VesselKind kind) => ByKind[kind];

    /// <summary>A random but typical vessel of the given kind.</summary>
    public static Vessel Random(VesselKind kind, Random rng, bool makingWay = true)
    {
        var info = Of(kind);
        double Len(double lo, double hi) => Math.Round(lo + rng.NextDouble() * (hi - lo));
        var length = Len(info.MinLength, info.MaxLength);
        var mw = info.CanMove && makingWay;
        switch (kind)
        {
            case VesselKind.Power:
                return rng.NextDouble() < 0.25
                    ? new Vessel(kind, Len(6, 11), mw, Variant: 1)
                    : new Vessel(kind, Len(15, 48), mw);
            case VesselKind.Sailing:
                var variant = length < 20 ? rng.Next(3) : (rng.NextDouble() < 0.7 ? 0 : 2);
                return new Vessel(kind, length, mw, Variant: variant);
            case VesselKind.Towing:
                var tow = rng.NextDouble() < 0.5 ? Len(100, 190) : Len(210, 300);
                return new Vessel(kind, length, mw, TowLength: tow, TowedLength: Len(40, 90));
            case VesselKind.Trawler:
                return new Vessel(kind, length, mw, Variant: length >= 50 || rng.NextDouble() < 0.5 ? 1 : 0);
            case VesselKind.Dredger:
                return new Vessel(kind, length, mw, ObstructionSide: rng.NextDouble() < 0.5 ? 1 : -1);
            case VesselKind.Anchored:
                return new Vessel(kind, rng.NextDouble() < 0.5 ? Len(10, 45) : Len(60, 250), false);
            default:
                return new Vessel(kind, length, mw);
        }
    }

    /// <summary>
    /// The configurations a kind can appear in, as far as her lights are concerned: every variant, both sides of 50 m and 12 m,
    /// making way and not. Used to find which other vessels would look exactly the same.
    /// </summary>
    public static IEnumerable<Vessel> Configurations(VesselKind kind)
    {
        var info = Of(kind);
        IEnumerable<Vessel> Sizes() => kind switch
        {
            VesselKind.Power => [new(kind, 9, true, 1), new(kind, 30, true)],
            VesselKind.PowerLarge => [new(kind, 150, true)],
            VesselKind.Sailing => [new(kind, 12, true, 0), new(kind, 12, true, 1), new(kind, 12, true, 2), new(kind, 25, true, 0)],
            VesselKind.Towing => [new(kind, 30, true, TowLength: 150, TowedLength: 60), new(kind, 30, true, TowLength: 250, TowedLength: 60)],
            VesselKind.Trawler => [new(kind, 30, true, 0), new(kind, 30, true, 1), new(kind, 60, true, 1)],
            VesselKind.Dredger => [new(kind, 40, true, ObstructionSide: 1), new(kind, 40, true, ObstructionSide: -1),
                                   new(kind, 80, true, ObstructionSide: 1), new(kind, 80, true, ObstructionSide: -1)],
            VesselKind.ConstrainedByDraught => [new(kind, 250, true)],
            VesselKind.Pilot => [new(kind, 18, true)],
            VesselKind.Hovercraft => [new(kind, 30, true)],
            _ => [new(kind, 30, true), new(kind, 120, true)],
        };
        foreach (var v in Sizes())
        {
            if (!info.CanMove) { yield return v with { MakingWay = false }; continue; }
            yield return v;
            if (info.CanStop) yield return v with { MakingWay = false };
        }
    }
}

/// <summary>Where each light sits on a vessel. Heights and positions are typical, not taken from a real ship.</summary>
public static class LightPlan
{
    public static double Beam(double length) => Math.Max(2.2, length / 6.5);

    private static double SideZ(double length) => length < 50 ? 1 + 0.1 * length : 6 + 0.05 * length;

    private static double Spacing(double length) => length < 20 ? 1.2 : 2.0;

    /// <summary>Fore-and-aft extent (aftmost, foremost) in her frame, tow included.</summary>
    public static (double Aft, double Fore) Extent(Vessel v) =>
        v.Kind == VesselKind.Towing ? (-v.Length / 2 - v.TowLength, v.Length / 2) : (-v.Length / 2, v.Length / 2);

    public static List<NavLight> For(Vessel v)
    {
        var L = v.Length;
        var big = L >= 50;
        var hb = Beam(L) / 2;
        var sideZ = SideZ(L);
        var sp = Spacing(L);
        var mastX = big ? 0.3 * L : 0.15 * L;
        var signalX = big ? 0.05 * L : mastX;
        var sternZ = 1 + 0.02 * L;
        var list = new List<NavLight>();

        // All-round lights in a vertical line, listed from the top down; returns the height of the top one.
        double Stack(double x, double baseZ, params (string Name, LightColour Colour)[] topDown)
        {
            for (var i = 0; i < topDown.Length; i++)
                list.Add(Arcs.AllRound(topDown[i].Name, topDown[i].Colour, x, 0, baseZ + (topDown.Length - 1 - i) * sp));
            return baseZ + (topDown.Length - 1) * sp;
        }

        void SidesAndStern()
        {
            if (L < 12)
            {
                // Combined lantern in the bow; the all-round white does the sternlight's job.
                list.Add(Arcs.Starboard(0.42 * L, 0.15, 1.0));
                list.Add(Arcs.Port(0.42 * L, 0.15, 1.0));
                return;
            }
            var sx = big ? -0.15 * L : 0.1 * L;
            list.Add(Arcs.Starboard(sx, hb, sideZ));
            list.Add(Arcs.Port(sx, hb, sideZ));
            list.Add(Arcs.Stern(-L / 2, sternZ));
        }

        // Returns the height of the highest masthead light.
        double Mastheads(double atLeast)
        {
            if (L < 12)
            {
                list.Add(Arcs.AllRound("All-round white light", LightColour.White, 0, 0, 2.5));
                return 2.5;
            }
            if (!big)
            {
                var z = Math.Max(sideZ + 2.5, atLeast);
                list.Add(Arcs.Masthead("Masthead light", mastX, z));
                return z;
            }
            var fz = Math.Max(sideZ + 3, atLeast);
            var az = fz + Math.Max(4.5, 0.03 * L);
            list.Add(Arcs.Masthead("Forward masthead light", mastX, fz));
            list.Add(Arcs.Masthead("After masthead light", -0.2 * L, az));
            return az;
        }

        var stackBase = sideZ + 1.5;
        var moving = v.Moving;

        switch (v.Kind)
        {
            case VesselKind.Power:
            case VesselKind.PowerLarge:
                Mastheads(0);
                SidesAndStern();
                break;

            case VesselKind.Hovercraft:
            {
                var top = Mastheads(0);
                SidesAndStern();
                list.Add(Arcs.AllRound("Flashing yellow light", LightColour.Yellow, mastX, 0, top + 1.5, flashing: true));
                break;
            }

            case VesselKind.Sailing:
            {
                var mastTop = Math.Clamp(1.25 * L, 8, 40);
                var sx = 0.35 * L;
                var sz = 1.2 + 0.02 * L;
                if (v.Variant == 1)
                {
                    list.Add(Arcs.Starboard(0.05 * L, 0.05, mastTop, "Tricolour: green sector"));
                    list.Add(Arcs.Port(0.05 * L, 0.05, mastTop, "Tricolour: red sector"));
                    list.Add(Arcs.Stern(0.05 * L, mastTop, "Tricolour: white sector"));
                    break;
                }
                list.Add(Arcs.Starboard(sx, hb * 0.8, sz));
                list.Add(Arcs.Port(sx, hb * 0.8, sz));
                list.Add(Arcs.Stern(-L / 2, 1.0));
                if (v.Variant == 2)
                {
                    list.Add(Arcs.AllRound("All-round red (masthead)", LightColour.Red, 0.05 * L, 0, mastTop));
                    list.Add(Arcs.AllRound("All-round green (masthead)", LightColour.Green, 0.05 * L, 0, mastTop - 1.5));
                }
                break;
            }

            case VesselKind.Towing:
            {
                var count = v.TowLength > 200 ? 3 : 2;
                var z0 = sideZ + 2.5;
                for (var i = 0; i < count; i++)
                    list.Add(Arcs.Masthead($"Masthead light {i + 1} of {count}", mastX, z0 + i * 2));
                SidesAndStern();
                list.Add(Arcs.Towing(-L / 2, sternZ + 2));

                var aftEnd = -L / 2 - v.TowLength;
                var tl = v.TowedLength;
                var bow = aftEnd + tl;
                var thb = Beam(tl) / 2;
                list.Add(Arcs.Starboard(bow - 0.1 * tl, thb, 2.5, "Tow: starboard sidelight"));
                list.Add(Arcs.Port(bow - 0.1 * tl, thb, 2.5, "Tow: port sidelight"));
                list.Add(Arcs.Stern(aftEnd, 1.5, "Tow: sternlight"));
                break;
            }

            case VesselKind.Trawler:
            {
                var top = Stack(mastX, stackBase, ("All-round green", LightColour.Green), ("All-round white", LightColour.White));
                if (v.Variant == 1 || big) list.Add(Arcs.Masthead("Masthead light (abaft the green)", -0.2 * L, top + 2.5));
                if (moving) SidesAndStern();
                break;
            }

            case VesselKind.Fishing:
                Stack(mastX, stackBase, ("All-round red", LightColour.Red), ("All-round white", LightColour.White));
                if (moving) SidesAndStern();
                break;

            case VesselKind.NotUnderCommand:
                Stack(signalX, stackBase, ("All-round red (NUC)", LightColour.Red), ("All-round red (NUC)", LightColour.Red));
                if (moving) SidesAndStern();
                break;

            case VesselKind.RestrictedManoeuvre:
            case VesselKind.Dredger:
            {
                var top = Stack(signalX, stackBase,
                    ("All-round red (RAM)", LightColour.Red), ("All-round white (RAM)", LightColour.White), ("All-round red (RAM)", LightColour.Red));
                if (v.Kind == VesselKind.Dredger)
                {
                    var side = v.ObstructionSide >= 0 ? 1 : -1;
                    var y = hb + 0.5;
                    for (var i = 0; i < 2; i++)
                    {
                        list.Add(Arcs.AllRound("Obstruction side: all-round red", LightColour.Red, signalX, side * y, stackBase + i * sp));
                        list.Add(Arcs.AllRound("Passing side: all-round green", LightColour.Green, signalX, -side * y, stackBase + i * sp));
                    }
                }
                if (moving)
                {
                    Mastheads(top + 2);
                    SidesAndStern();
                }
                break;
            }

            case VesselKind.ConstrainedByDraught:
            {
                var top = Stack(signalX, stackBase,
                    ("All-round red (CBD)", LightColour.Red), ("All-round red (CBD)", LightColour.Red), ("All-round red (CBD)", LightColour.Red));
                Mastheads(top + 2);
                SidesAndStern();
                break;
            }

            case VesselKind.Pilot:
                Stack(mastX, stackBase, ("All-round white (pilot)", LightColour.White), ("All-round red (pilot)", LightColour.Red));
                SidesAndStern();
                break;

            case VesselKind.Anchored:
            case VesselKind.Aground:
            {
                double anchorTop;
                if (L < 50)
                {
                    anchorTop = sideZ + 2;
                    list.Add(Arcs.AllRound("Anchor light", LightColour.White, 0.3 * L, 0, anchorTop));
                }
                else
                {
                    anchorTop = 6 + 0.06 * L;
                    list.Add(Arcs.AllRound("Forward anchor light", LightColour.White, 0.45 * L, 0, anchorTop));
                    list.Add(Arcs.AllRound("After anchor light (lower)", LightColour.White, -0.45 * L, 0, Math.Max(3, anchorTop - 4.5)));
                }
                if (v.Kind == VesselKind.Aground)
                    Stack(0, anchorTop + 1.5, ("All-round red (aground)", LightColour.Red), ("All-round red (aground)", LightColour.Red));
                break;
            }
        }
        return list;
    }
}
