using ShipLights.Models;

// Checks the model logic without a browser. The exit code is the number of failed checks.
var failures = 0;
var checks = 0;
void Check(bool cond, string what)
{
    checks++;
    if (!cond) { failures++; Console.WriteLine("FAIL: " + what); }
}

string Sig(Vessel v, double theta) => Projection.Of(v, theta).Signature;
void SigIs(Vessel v, double theta, string expected)
{
    var got = Sig(v, theta);
    Check(got == expected, $"{v.Kind} {v.Length} m from {theta}°: expected \"{expected}\", got \"{got}\"");
}

// ---------- What each vessel shows ----------
var power = new Vessel(VesselKind.Power, 30, true);
SigIs(power, 0, "W/G R");      // head-on: green on your left, red on your right
SigIs(power, 60, "W/G");       // you are on her starboard bow
SigIs(power, 300, "W/R");
SigIs(power, 180, "W");        // sternlight only

var small = new Vessel(VesselKind.Power, 9, true, Variant: 1);
SigIs(small, 0, "W/G R");
SigIs(small, 180, "W");

var large = new Vessel(VesselKind.PowerLarge, 150, true);
SigIs(large, 0, "W/W/G R");
SigIs(large, 60, "W/W/G");
var p60 = Projection.Of(large, 60);
var aft = p60.Lights.Single(l => l.Light.Name.StartsWith("After"));
var fwd = p60.Lights.Single(l => l.Light.Name.StartsWith("Forward"));
Check(aft.Z > fwd.Z, "after masthead light is higher");
Check(fwd.Sx > aft.Sx, "seen from her starboard side her bow is to your right");

SigIs(new Vessel(VesselKind.Sailing, 15, true, 0), 0, "G R");
SigIs(new Vessel(VesselKind.Sailing, 12, true, 1), 0, "G R");
SigIs(new Vessel(VesselKind.Sailing, 12, true, 1), 90, "G");
SigIs(new Vessel(VesselKind.Sailing, 15, true, 2), 0, "R/G/G R");
SigIs(new Vessel(VesselKind.Trawler, 30, true, 0), 0, "G/W/G R");
SigIs(new Vessel(VesselKind.Trawler, 30, false, 1), 0, "W/G/W");
SigIs(new Vessel(VesselKind.Fishing, 20, true), 0, "R/W/G R");
SigIs(new Vessel(VesselKind.Fishing, 20, false), 0, "R/W");
SigIs(new Vessel(VesselKind.NotUnderCommand, 80, false), 45, "R/R");
SigIs(new Vessel(VesselKind.NotUnderCommand, 80, true), 0, "R/R/G R");
SigIs(new Vessel(VesselKind.RestrictedManoeuvre, 30, false), 0, "R/W/R");
SigIs(new Vessel(VesselKind.RestrictedManoeuvre, 30, true), 0, "W/R/W/R/G R");
SigIs(new Vessel(VesselKind.ConstrainedByDraught, 250, true), 0, "W/W/R/R/R/G R");
SigIs(new Vessel(VesselKind.Pilot, 18, true), 0, "W/R/G R");
SigIs(new Vessel(VesselKind.Hovercraft, 30, true), 0, "Y*/W/G R");
SigIs(new Vessel(VesselKind.Anchored, 30, false), 77, "W");
SigIs(new Vessel(VesselKind.Anchored, 120, false), 77, "W/W");
SigIs(new Vessel(VesselKind.Aground, 30, false), 77, "R/R/W");
SigIs(new Vessel(VesselKind.Towing, 30, true, TowLength: 150, TowedLength: 60), 0, "W/W/G R/G R");
SigIs(new Vessel(VesselKind.Towing, 30, true, TowLength: 250, TowedLength: 60), 0, "W/W/W/G R/G R");
SigIs(new Vessel(VesselKind.Towing, 30, true, TowLength: 150, TowedLength: 60), 180, "Y/W W");
// Dredger seen from ahead, obstruction to starboard: the reds are on her starboard side, which is on your left.
var dredgerAhead = Projection.Of(new Vessel(VesselKind.Dredger, 60, false, ObstructionSide: 1), 0);
var obstruction = dredgerAhead.Lights.Where(l => l.Light.Name.StartsWith("Obstruction")).ToList();
Check(obstruction.Count == 2 && obstruction.All(l => l.Sx < 0), "dredger obstruction lights on your left from ahead");

// ---------- Motion and action ----------
Check(Rules.MotionOf(0, true) == Motion.Towards, "head-on is towards");
Check(Rules.MotionOf(300, true) == Motion.RightToLeft, "red side: right to left");
Check(Rules.MotionOf(60, true) == Motion.LeftToRight, "green side: left to right");
Check(Rules.MotionOf(180, true) == Motion.Away, "stern: away");
Check(Rules.MotionOf(60, false) == Motion.NotMakingWay, "not making way");
Check(Rules.ActionsFor(VesselKind.Power, 0, true).SequenceEqual([OwnAction.HeadOnStarboard]), "power head-on: starboard");
Check(Rules.ActionsFor(VesselKind.Power, 300, true).SequenceEqual([OwnAction.GiveWayCrossing]), "power showing red: give way");
Check(Rules.ActionsFor(VesselKind.Power, 60, true).SequenceEqual([OwnAction.StandOn]), "power showing green: stand on");
Check(Rules.ActionsFor(VesselKind.Power, 180, true).SequenceEqual([OwnAction.GiveWayOvertaking]), "overtaking");
Check(Rules.ActionsFor(VesselKind.Sailing, 60, true).SequenceEqual([OwnAction.GiveWayPrivileged]), "sail showing green: still give way");
Check(Rules.ActionsFor(VesselKind.Sailing, 180, true).SequenceEqual([OwnAction.GiveWayOvertaking]), "overtaking sail: Rule 13 first");
Check(!Rules.ActionsFor(VesselKind.ConstrainedByDraught, 60, true).Contains(OwnAction.StandOn), "never stand on for CBD");
Check(Rules.ActionsFor(VesselKind.Anchored, 0, false).SequenceEqual([OwnAction.KeepClearStationary]), "anchored: keep clear");

// ---------- Look-alikes ----------
var astern = Accepted.For(new Scenario(power, 0, 15, 0, 0, 8, 1, Encounter.Overtaking));
Check(astern.Kinds.Contains(VesselKind.Anchored) && astern.Kinds.Contains(VesselKind.Sailing), "a lone white could be anchored or sailing");
Check(astern.Motions.Contains(Motion.NotMakingWay) && astern.Motions.Contains(Motion.Away), "a lone white: away or stopped");
var trawl = Accepted.For(new Scenario(new Vessel(VesselKind.Trawler, 30, true, 0), 0, 10, 0, 180, 3, 1, Encounter.HeadOn));
Check(trawl.Kinds.SetEquals([VesselKind.Trawler]), "green over white head-on is only a trawler");

// ---------- Generated scenarios ----------
var gen = new ScenarioGenerator(new Random(1234));
var byEncounter = new Dictionary<Encounter, int>();
for (var i = 0; i < 3000; i++)
{
    var s = gen.Next();
    byEncounter[s.Encounter] = byEncounter.GetValueOrDefault(s.Encounter) + 1;
    var tag = $"#{i} {s.Encounter} {s.Vessel.Kind} θ={s.Theta:0} rel={s.RelativeBearing:0}";
    switch (s.Encounter)
    {
        case Encounter.HeadOn:
            Check(s.Motion == Motion.Towards, tag + ": head-on is towards");
            break;
        case Encounter.CrossingFromStarboard:
            Check(s.RelativeBearing > 0 && s.Motion == Motion.RightToLeft, tag + ": from starboard, moving right to left");
            break;
        case Encounter.CrossingFromPort:
            Check(s.RelativeBearing < 0 && s.Motion == Motion.LeftToRight, tag + ": from port, moving left to right");
            break;
        case Encounter.Overtaking:
            Check(s.Motion == Motion.Away && s.OwnSpeed > s.Speed, tag + ": overtaking");
            break;
        case Encounter.Stationary:
            Check(s.Motion == Motion.NotMakingWay, tag + ": stationary");
            break;
    }
    if (s.Encounter is Encounter.CrossingFromPort or Encounter.CrossingFromStarboard or Encounter.HeadOn)
    {
        var (hours, dist) = s.Cpa();
        Check(hours > 0 && dist < 0.12 * s.Range, tag + $": on a collision course (CPA {dist:0.00} nm)");
    }
    var acc = Accepted.For(s);
    Check(acc.Kinds.Contains(s.Vessel.Kind) && acc.Motions.Contains(s.Motion) && s.Actions.All(acc.Actions.Contains), tag + ": accepts the truth");
    var kinds = gen.KindOptions(s, acc);
    Check(kinds.Count == 4 && kinds.Distinct().Count() == 4 && kinds.Contains(s.Vessel.Kind), tag + ": four kind options");
    Check(kinds.Count(acc.Kinds.Contains) == 1, tag + ": only one kind option is right");
    var pics = gen.PictureOptions(s);
    Check(pics.Count == 4 && pics.Select(p => p.Signature).Distinct().Count() == 4, tag + $": four different pictures ({pics.Count})");
    Check(pics.Count(p => p.Signature == s.Picture.Signature) == 1, tag + ": one right picture");
}
foreach (var e in Enum.GetValues<Encounter>())
    Check(byEncounter.GetValueOrDefault(e) > 50, $"generator makes {e} ({byEncounter.GetValueOrDefault(e)})");

Console.WriteLine($"{checks - failures}/{checks} checks passed.");
return failures;
