namespace ShipLights.Models;

/// <summary>One way of reading a light picture: she could be this kind of vessel, going this way, and you would do this.</summary>
public sealed record Interpretation(VesselKind Kind, Motion Motion, IReadOnlyList<OwnAction> Actions);

/// <summary>Every light picture any vessel can show, from every direction, so a question can accept every answer the lights allow.</summary>
public static class Catalog
{
    private static readonly Lazy<Dictionary<string, List<Interpretation>>> Map = new(Build);

    private static Dictionary<string, List<Interpretation>> Build()
    {
        var map = new Dictionary<string, List<Interpretation>>();
        foreach (var info in Kinds.All)
        foreach (var v in Kinds.Configurations(info.Kind))
        for (var theta = 0; theta < 360; theta++)
        {
            var sig = Projection.Of(v, theta).Signature;
            if (!map.TryGetValue(sig, out var list)) map[sig] = list = [];
            var motion = Rules.MotionOf(theta, v.Moving);
            var actions = Rules.ActionsFor(v.Kind, theta, v.Moving);
            if (!list.Any(i => i.Kind == v.Kind && i.Motion == motion && i.Actions.SequenceEqual(actions)))
                list.Add(new Interpretation(v.Kind, motion, actions));
        }
        return map;
    }

    public static IReadOnlyList<Interpretation> Matching(string signature) =>
        Map.Value.TryGetValue(signature, out var list) ? list : [];
}

/// <summary>The answers a question accepts, given what the lights can and cannot tell you.</summary>
public sealed record Accepted(IReadOnlySet<VesselKind> Kinds, IReadOnlySet<Motion> Motions, IReadOnlySet<OwnAction> Actions)
{
    public static Accepted For(Scenario s)
    {
        var kinds = new HashSet<VesselKind> { s.Vessel.Kind };
        var motions = new HashSet<Motion> { s.Motion };
        var actions = new HashSet<OwnAction>(s.Actions);
        foreach (var i in Catalog.Matching(s.Picture.Signature))
        {
            kinds.Add(i.Kind);
            // Another kind that looks the same may be going another way, and you would act for that.
            motions.Add(i.Motion);
            foreach (var a in i.Actions) actions.Add(a);
        }
        return new Accepted(kinds, motions, actions);
    }
}

public sealed class ScenarioGenerator(Random rng)
{
    private double Between(double lo, double hi) => lo + rng.NextDouble() * (hi - lo);

    private static double Sin(double deg) => Math.Sin(Angles.Rad(deg));

    public Scenario Next(IReadOnlyCollection<VesselKind>? kinds = null)
    {
        var pool = kinds is { Count: > 0 } ? kinds.ToList() : Kinds.All.Select(k => k.Kind).ToList();
        for (var attempt = 0; attempt < 500; attempt++)
        {
            var kind = pool[rng.Next(pool.Count)];
            if (TryBuild(kind) is { } s) return s;
        }
        throw new InvalidOperationException("Could not build a scenario.");
    }

    public Scenario? TryBuild(VesselKind kind)
    {
        var info = Kinds.Of(kind);
        var encounter = PickEncounter(info);
        var vessel = Kinds.Random(kind, rng, makingWay: encounter != Encounter.Stationary);
        var ownCourse = Math.Round(Between(0, 360)) % 360;
        var range = Math.Round(Between(1.0, 3.0), 1);
        var herSpeed = Math.Round(Between(info.MinKnots, info.MaxKnots) * 2) / 2;

        double rel, theta, ownSpeed;
        switch (encounter)
        {
            case Encounter.HeadOn:
                rel = Between(-3, 3);
                theta = Between(-Arcs.HeadOn + 0.8, Arcs.HeadOn - 0.8);
                ownSpeed = Math.Round(Between(8, 16));
                break;

            case Encounter.CrossingFromStarboard:
            case Encounter.CrossingFromPort:
            {
                // Constant bearing, closing range: in the triangle you–her–collision point,
                // her speed / your speed = sin(her bearing off your bow) / sin(your bearing off her bow).
                var beta = Math.Round(Between(15, 95));
                var a = Math.Round(Between(15, 105));
                if (beta + a > 165 || beta + a < 40) return null;
                ownSpeed = Math.Round(herSpeed * Sin(a) / Sin(beta) * 2) / 2;
                if (ownSpeed < 5 || ownSpeed > 22) return null;
                // Your speed is rounded for display; set hers so the bearing still stays steady.
                herSpeed = Math.Round(ownSpeed * Sin(beta) / Sin(a), 1);
                var starboard = encounter == Encounter.CrossingFromStarboard;
                rel = starboard ? beta : -beta;
                theta = starboard ? -a : a;   // from starboard you are on her port bow (you see red)
                break;
            }

            case Encounter.Overtaking:
                rel = Between(-20, 20);
                var drift = Between(-25, 25);
                theta = 180 + rel - drift;
                if (!Arcs.InSternArc(theta) || Math.Abs(Angles.Signed(theta)) < 125) return null;
                ownSpeed = Math.Round(herSpeed + Between(3, 8));
                if (ownSpeed > 22) return null;
                break;

            default:
                rel = Between(-60, 60);
                theta = Between(0, 360);
                ownSpeed = Math.Round(Between(8, 14));
                herSpeed = 0;
                break;
        }

        // Keep clear of the arc edges, where a light is on the point of showing or vanishing.
        if (encounter != Encounter.HeadOn && NearArcEdge(theta)) return null;

        var bearing = Angles.Norm(ownCourse + Math.Round(rel));
        var heading = Math.Round(Angles.Norm(bearing + 180 - theta));
        return new Scenario(vessel, ownCourse, ownSpeed, bearing, heading, herSpeed, range, encounter);
    }

    private static bool NearArcEdge(double theta)
    {
        var t = Math.Abs(Angles.Signed(theta));
        return Math.Abs(t - 112.5) < 5 || t < Arcs.HeadOn + 2;
    }

    private Encounter PickEncounter(KindInfo info)
    {
        if (!info.CanMove) return Encounter.Stationary;
        var options = new List<(Encounter E, double W)>
        {
            (Encounter.HeadOn, 0.18),
            (Encounter.CrossingFromStarboard, 0.32),
            (Encounter.CrossingFromPort, 0.32),
        };
        if (info.MaxKnots < 15) options.Add((Encounter.Overtaking, 0.12));
        if (info.CanStop) options.Add((Encounter.Stationary, 0.3));
        var roll = rng.NextDouble() * options.Sum(o => o.W);
        foreach (var (e, w) in options)
        {
            if ((roll -= w) <= 0) return e;
        }
        return options[^1].E;
    }

    /// <summary>The right vessel kind plus wrong ones that share colours with her picture, shuffled.</summary>
    public List<VesselKind> KindOptions(Scenario s, Accepted accepted, int count = 4)
    {
        var target = ColourCounts(s.Picture);
        var ranked = Kinds.All
            .Select(k => k.Kind)
            .Where(k => !accepted.Kinds.Contains(k))
            .Select(k =>
            {
                var configs = Kinds.Configurations(k).ToList();
                var other = configs.FirstOrDefault(v => v.Moving == s.Vessel.Moving) ?? configs[0];
                var counts = ColourCounts(Projection.Of(other, s.Theta));
                var shared = target.Keys.Sum(c => Math.Min(target[c], counts.GetValueOrDefault(c)));
                var diff = target.Keys.Union(counts.Keys).Sum(c => Math.Abs(target.GetValueOrDefault(c) - counts.GetValueOrDefault(c)));
                return (Kind: k, Score: shared * 2 - diff + rng.NextDouble() * 2.5);
            })
            .OrderByDescending(x => x.Score)
            .Select(x => x.Kind)
            .Take(count - 1)
            .ToList();
        ranked.Add(s.Vessel.Kind);
        return Shuffle(ranked);
    }

    /// <summary>
    /// The right picture and three wrong ones: the same vessel from the wrong side or end,
    /// or a similar vessel from the same direction. All four look different.
    /// </summary>
    public List<Picture> PictureOptions(Scenario s)
    {
        var right = s.Picture;
        var v = s.Vessel;
        var candidates = new List<Picture>
        {
            Projection.Of(v, 360 - s.Theta),
            Projection.Of(v, s.Theta + 180),
            Projection.Of(v, s.Theta + (rng.NextDouble() < 0.5 ? 90 : -90)),
        };
        if (v.Info.CanStop) candidates.Add(Projection.Of(v with { MakingWay = !v.MakingWay }, s.Theta));
        foreach (var k in KindOptions(s, Accepted.For(s), 5).Where(k => k != v.Kind))
        {
            var other = Kinds.Random(k, rng, v.MakingWay);
            candidates.Add(Projection.Of(other, s.Theta));
        }

        var picked = new List<Picture> { right };
        var seen = new HashSet<string> { right.Signature };
        // At least one other vessel and one wrong direction, then whatever is left.
        var otherKinds = candidates.Where(c => c.Vessel.Kind != v.Kind).OrderBy(_ => rng.Next()).ToList();
        var sameKind = candidates.Where(c => c.Vessel.Kind == v.Kind).OrderBy(_ => rng.Next()).ToList();
        foreach (var c in otherKinds.Take(1).Concat(sameKind.Take(1)).Concat(otherKinds.Skip(1)).Concat(sameKind.Skip(1)))
        {
            if (picked.Count == 4) break;
            if (c.Lights.Count == 0 || !seen.Add(c.Signature)) continue;
            picked.Add(c);
        }
        return Shuffle(picked);
    }

    private static Dictionary<LightColour, int> ColourCounts(Picture p) =>
        p.Lights.GroupBy(l => l.Light.Colour).ToDictionary(g => g.Key, g => g.Count());

    private List<T> Shuffle<T>(List<T> list)
    {
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }
}
