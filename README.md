# Ship Lights

**Learn ships' navigation lights the way you meet them: a few coloured dots on a black night.**

A Blazor WebAssembly app (.NET 10) that runs entirely in the browser, with no server or backend.

## What's in it

- **Identify**: you are a power-driven vessel on a given course; a set of lights bears so-and-so. Say what she is, which way she is going and what you do (stand on, alter to starboard, give way as the overtaking or burdened vessel…). The answer shows a head-up plan view of the situation, with her light arcs and both tracks to the closest point of approach, plus the rule and a mnemonic.
- **Pick the lights**: the other way round. You get the plan view and a description of her, and pick which of four night pictures you would see.
- **Explore**: choose any vessel, change her length or variant, and walk round her with a slider.
- **Cheat sheet**: every vessel from ahead, from each side and from astern.

Vessels covered: power-driven under and over 50 m (and under 12 m), sailing (with tricolour or red over green), towing (tow under and over 200 m), trawling, fishing, not under command, restricted in her ability to manoeuvre, dredging/underwater operations, constrained by her draught, pilot vessel, air-cushion vessel, at anchor and aground. Vessels that can stop are shown both making way and not.

### Honest answers

Some pictures cannot be told apart. A single white light is a sternlight, an anchor light, or the all-round light of a small motor boat. The app works out every vessel and heading that would show exactly the same lights from where you are, and accepts all of them. It also tells you when that happens.

## How it works

- `Models/Vessels.cs`: which lights each vessel carries and where they sit (forward/aft, port/starboard, height), following Rules 21–30. Positions are typical, not to scale.
- `Models/Lights.cs`: the arcs. Masthead 225°, sidelights 112.5° (with 3° overlap across the bow), sternlight and towing light 135°, all-round 360°.
- `Models/Projection.cs`: an orthographic view of the lights from any direction. It also builds a *signature* (the colours top to bottom, left to right) used to spot look-alikes.
- `Models/Rules.cs`: heading from the lights, and the action: Rule 13 overtaking, 14 head-on, 15 crossing, 17 stand-on, 18 responsibilities between vessels (18(d) for constrained by draught).
- `Models/Quiz.cs`: builds the situations. Crossing and head-on situations are real collision courses: speeds are set by the sine rule so the bearing stays steady.

## Running locally

```bash
dotnet run --project src/ShipLights
```

Then open http://localhost:5171.

## Tests

```bash
dotnet run --project tests/ShipLights.Tests
```

The tests check what each vessel shows from each direction, the heading and action rules, and the look-alikes. They also generate 3000 random situations and check each one: a real collision course, the right answer accepted, and four different answer options. The exit code is the number of failed checks.

## Caveats

This is a training aid. It does not replace the COLREGs (COLREG 1972 as amended) or your national edition. Simplifications: you are always a power-driven vessel making way, in sight of the other vessel, in open water (no narrow channels or traffic separation schemes). Deck lights of large anchored vessels, fishing gear lights, pushing/towing alongside, mine clearance, and sound and day signals are not included.
