namespace ShipLights.Models;

/// <summary>Which way she is going, as you can tell it from her lights.</summary>
public enum Motion { Towards, LeftToRight, RightToLeft, Away, NotMakingWay }

/// <summary>What you, a power-driven vessel making way, do about her.</summary>
public enum OwnAction { StandOn, HeadOnStarboard, GiveWayCrossing, GiveWayOvertaking, GiveWayPrivileged, KeepClearStationary, AlterToPort }

public enum Encounter { HeadOn, CrossingFromStarboard, CrossingFromPort, Overtaking, Stationary }

/// <param name="OwnCourse">Your course (true).</param>
/// <param name="Bearing">True bearing of her from you.</param>
/// <param name="Heading">Her heading (true).</param>
/// <param name="Range">Nautical miles.</param>
public sealed record Scenario(Vessel Vessel, double OwnCourse, double OwnSpeed, double Bearing, double Heading, double Speed, double Range, Encounter Encounter)
{
    /// <summary>Where you are as seen from her: degrees clockwise from her bow.</summary>
    public double Theta => Angles.Norm(Bearing + 180 - Heading);

    /// <summary>Her bearing relative to your bow, −180…180 (positive to starboard).</summary>
    public double RelativeBearing => Angles.Signed(Bearing - OwnCourse);

    public Picture Picture => Projection.Of(Vessel, Theta);

    public Motion Motion => Rules.MotionOf(Theta, Vessel.Moving);

    public IReadOnlyList<OwnAction> Actions => Rules.ActionsFor(Vessel.Kind, Theta, Vessel.Moving);

    /// <summary>Closest point of approach if neither of you alters: hours from now and distance in nautical miles.</summary>
    public (double Hours, double Distance) Cpa()
    {
        static (double X, double Y) Dir(double deg) => (Math.Sin(Angles.Rad(deg)), Math.Cos(Angles.Rad(deg)));
        var (bx, by) = Dir(Bearing);
        var (ox, oy) = Dir(OwnCourse);
        var (hx, hy) = Dir(Heading);
        var speed = Vessel.Moving ? Speed : 0;
        double px = Range * bx, py = Range * by;
        double wx = speed * hx - OwnSpeed * ox, wy = speed * hy - OwnSpeed * oy;
        var w2 = wx * wx + wy * wy;
        if (w2 < 1e-9) return (double.PositiveInfinity, Range);
        var t = Math.Max(0, -(px * wx + py * wy) / w2);
        return (t, Math.Sqrt(Math.Pow(px + wx * t, 2) + Math.Pow(py + wy * t, 2)));
    }
}

public static class Rules
{
    public static Motion MotionOf(double theta, bool moving)
    {
        if (!moving) return Motion.NotMakingWay;
        var t = Angles.Signed(theta);
        if (Math.Abs(t) <= Arcs.HeadOn) return Motion.Towards;
        if (Arcs.InSternArc(theta)) return Motion.Away;
        // You are on her starboard side (you see green): her bow points to your right.
        return t > 0 ? Motion.LeftToRight : Motion.RightToLeft;
    }

    /// <summary>The right answers for a power-driven vessel that has her in sight with risk of collision.</summary>
    public static IReadOnlyList<OwnAction> ActionsFor(VesselKind kind, double theta, bool moving)
    {
        var info = Kinds.Of(kind);
        var t = Angles.Signed(theta);
        if (!moving)
            return info.Privileged ? [OwnAction.KeepClearStationary, OwnAction.GiveWayPrivileged] : [OwnAction.KeepClearStationary];
        // Rule 13 comes before Rule 18: an overtaking vessel keeps clear of anyone.
        if (Arcs.InSternArc(theta)) return [OwnAction.GiveWayOvertaking];

        var powerRule = Math.Abs(t) <= Arcs.HeadOn ? OwnAction.HeadOnStarboard
            : t < 0 ? OwnAction.GiveWayCrossing   // you are on her port side: you see red, she is on your starboard side
            : OwnAction.StandOn;
        if (kind == VesselKind.ConstrainedByDraught)
            // Rule 18(d): avoid impeding her. Standing on is not an answer, the power-driven rules still are.
            return powerRule == OwnAction.StandOn ? [OwnAction.GiveWayPrivileged] : [OwnAction.GiveWayPrivileged, powerRule];
        if (info.Privileged) return [OwnAction.GiveWayPrivileged];
        return [powerRule];
    }

    public static string Text(Motion m) => m switch
    {
        Motion.Towards => "Coming straight towards you",
        Motion.LeftToRight => "Crossing from left to right",
        Motion.RightToLeft => "Crossing from right to left",
        Motion.Away => "Heading away from you",
        _ => "Not making way (stopped, at anchor or aground)",
    };

    public static string Text(OwnAction a) => a switch
    {
        OwnAction.StandOn => "Stand on: keep your course and speed",
        OwnAction.HeadOnStarboard => "Head-on: alter course to starboard",
        OwnAction.GiveWayCrossing => "Give way: she is crossing from your starboard side",
        OwnAction.GiveWayOvertaking => "Give way: you are overtaking her",
        OwnAction.GiveWayPrivileged => "Give way: her lights say she has priority over you",
        OwnAction.KeepClearStationary => "No crossing rule applies: she isn't moving, keep well clear",
        _ => "Alter course to port and pass ahead of her",
    };

    public static string Rule(OwnAction a) => a switch
    {
        OwnAction.StandOn => "Rule 17",
        OwnAction.HeadOnStarboard => "Rule 14",
        OwnAction.GiveWayCrossing => "Rules 15 and 16",
        OwnAction.GiveWayOvertaking => "Rule 13",
        OwnAction.GiveWayPrivileged => "Rule 18",
        OwnAction.KeepClearStationary => "Rules 8 and 18",
        _ => "Rules 14, 15 and 17(c)",
    };

    public static string Explain(OwnAction a, VesselKind kind) => a switch
    {
        OwnAction.StandOn =>
            "She is crossing from your port side and shows you her green sidelight. She must keep out of your way, so you stand on: keep your course and speed. Watch her, and act yourself if she does not.",
        OwnAction.HeadOnStarboard =>
            "You see both her sidelights (and any masthead lights in line): you are meeting head-on. Both vessels alter course to starboard and pass port to port.",
        OwnAction.GiveWayCrossing =>
            "She is on your starboard side and you see her red sidelight: you must keep out of her way. Alter to starboard (or slow down) early and clearly, and pass astern of her. Do not cross ahead of her.",
        OwnAction.GiveWayOvertaking =>
            "You see only her stern, so you are more than 22.5° abaft her beam, and you are faster: you are overtaking and must keep clear of her, whatever kind of vessel she is.",
        OwnAction.GiveWayPrivileged => kind == VesselKind.ConstrainedByDraught
            ? "She is constrained by her draught: you must not impede her safe passage. Act early and give her the deep water."
            : $"A power-driven vessel must keep out of the way of a vessel {PrivilegeWord(kind)}. Alter early and give her plenty of room.",
        OwnAction.KeepClearStationary =>
            kind == VesselKind.Aground
                ? "She is aground, so there is shallow water there. No give-way rule applies: stay well away from her."
                : "She is not making way, so there is no crossing, head-on or overtaking situation. You are the one moving: keep clear and pass at a safe distance.",
        _ => "Altering to port is the classic mistake: in a head-on or crossing situation you turn to starboard, and a stand-on vessel must not turn to port for a vessel on her port side.",
    };

    private static string PrivilegeWord(VesselKind kind) => kind switch
    {
        VesselKind.Sailing => "under sail",
        VesselKind.Trawler or VesselKind.Fishing => "engaged in fishing",
        VesselKind.NotUnderCommand => "not under command",
        _ => "restricted in her ability to manoeuvre",
    };

    /// <summary>"Red 40°" when you are 40° on her port bow, "green 120°", "right ahead", "right astern".</summary>
    public static string Aspect(double theta)
    {
        var t = Angles.Signed(theta);
        var a = Math.Round(Math.Abs(t));
        if (a <= 1) return "right ahead of her";
        if (a >= 179) return "right astern of her";
        return $"{(t > 0 ? "green" : "red")} {a:0}° (you are {a:0}° on her {(t > 0 ? "starboard" : "port")} {(a < 90 ? "bow" : a > 90 ? "quarter" : "beam")})";
    }

    /// <summary>"fine on your starboard bow (020°)".</summary>
    public static string RelativeBearingText(double rel)
    {
        var a = Math.Abs(rel);
        var side = rel > 0 ? "starboard" : "port";
        var where = a < 3 ? "right ahead"
            : a < 22.5 ? $"fine on your {side} bow"
            : a < 67.5 ? $"on your {side} bow"
            : a < 112.5 ? $"abeam to {side}"
            : a < 157.5 ? $"on your {side} quarter"
            : "astern";
        return $"{where} ({a:0}° {(a < 3 ? "" : side)})".Replace(" )", ")");
    }
}
