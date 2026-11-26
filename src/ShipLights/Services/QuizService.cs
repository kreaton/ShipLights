using ShipLights.Models;

namespace ShipLights.Services;

public sealed class Tally
{
    public int Asked { get; private set; }
    public int Right { get; private set; }

    public void Add(bool right)
    {
        Asked++;
        if (right) Right++;
    }

    public override string ToString() => $"{Right}/{Asked}";
}

/// <summary>Scores and the vessel types to ask about, kept for as long as the page is open.</summary>
public sealed class QuizService
{
    public ScenarioGenerator Generator { get; } = new(new Random());

    public HashSet<VesselKind> Enabled { get; } = Kinds.All.Select(k => k.Kind).ToHashSet();

    public Tally Kind { get; } = new();
    public Tally Motion { get; } = new();
    public Tally Action { get; } = new();
    public Tally Pick { get; } = new();

    public int Streak { get; set; }

    public Scenario Next() => Generator.Next(Enabled);
}
