# Ship Lights

![Blazor WebAssembly](https://img.shields.io/badge/Blazor-WebAssembly-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-lightgrey)
![Installable web app](https://img.shields.io/badge/PWA-installable-lightgrey)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/kreaton/ShipLights?style=flat&logo=github&color=yellow)](https://github.com/kreaton/ShipLights/stargazers)

⭐ If Ship Lights helps you get ready for the water, [star it on GitHub](https://github.com/kreaton/ShipLights). It's free, made by one developer, and stars are how other people find it. I'd also be grateful if you [buy me a coffee ☕](https://www.buymeacoffee.com/phejndorf) to show your appreciation.

![Ship Lights: walking round a vessel to see which lights show from each direction](images/banner.png)

**Learn ships' navigation lights the way you meet them at sea: a few coloured dots on a black night.**

▶️ **Try it:** <https://kreaton.github.io/ShipLights/>

It is a Blazor WebAssembly app (.NET 10) that runs entirely in the browser, with no server or backend.

## What's in it

- **Identify**: you are a power-driven vessel on a given course, and you see a set of lights at a given bearing. Say what she is, which way she is going and what you do: stand on, alter to starboard, or give way because she is crossing from starboard, because you are overtaking, or because she has priority. Then the situation is shown from above: a head-up plan view with her light arcs and both tracks to the closest point of approach, plus the rule and a mnemonic ("red over red, the captain is dead").
- **Pick the lights**: the other way round. You get the plan view and a description of her, and pick which of four night pictures you would see from your bridge.
- **Explore**: choose any vessel, change her length or variant, and walk round her with a slider while the lights come and go.
- **Cheat sheet**: every vessel seen from ahead, from each side and from astern.

**Vessels:** power-driven (under 12 m, under 50 m, 50 m or more), sailing (sidelights and sternlight, masthead tricolour, red over green), towing (tow under and over 200 m), trawling, fishing, not under command, restricted in her ability to manoeuvre, dredging/underwater operations, constrained by her draught, pilot vessel, air-cushion vessel, at anchor and aground. Vessels that can stop are shown both making way and not.

### Honest answers

Some pictures cannot be told apart. A single white light can be a sternlight, an anchor light, or the all-round light of a small motor boat. The app works out every vessel and heading that would show exactly the same lights from where you are, and accepts all of them. It also tells you when this happens.

### Real situations

Crossing and head-on situations are real collision courses: the two speeds are set by the sine rule so the bearing stays steady, and the plan view shows where you would meet. The answers follow COLREG Rules 13 (overtaking), 14 (head-on), 15–17 (crossing, give-way and stand-on) and 18 (who keeps out of whose way). For example, overtaking a sailing vessel means you give way because you are overtaking, and a vessel fishing on your port side still has priority over you.

## Related app

**[Maritime Trainer](https://github.com/kreaton/MaritimeTrainer)** ([try it](https://kreaton.github.io/MaritimeTrainer/)) covers the rest of what you see and hear at sea: ICS signal flags, Morse code, the phonetic alphabet, IALA buoyage, light characteristics (Fl, Oc, Q…) and sector lights.

## Caveats

- This is a training aid. It does not replace the COLREGs (International Regulations for Preventing Collisions at Sea, 1972, as amended) or your national edition.
- You are always a power-driven vessel making way, in sight of the other vessel, in open water: no narrow channels or traffic separation schemes.
- Light positions and heights are typical, not taken from real ships, and the night view is not to scale.
- Not included: the deck lights of large anchored vessels, lights for fishing gear, pushing ahead and towing alongside, mine clearance, and sound and day signals.

## Project layout

```
ShipLights.slnx
src/ShipLights/
  Models/            Plain C#, no Blazor:
    Lights.cs          Arcs: masthead 225°, sidelights 112.5° (3° overlap across the bow), stern and towing 135°, all-round
    Vessels.cs         Each vessel's lights and where they sit (Rules 23–30)
    Projection.cs      The lights seen from any direction, and a signature for spotting look-alikes
    Rules.cs           Heading from the lights, and what you do (Rules 13–18)
    Quiz.cs            Builds situations, answer options and the accepted answers
  Components/        Night view (LightScene) and plan view (TopView), drawn as SVG
  Pages/             Identify, Pick the lights, Explore, Cheat sheet
  Services/          Scores for the session
  BuildInfo.cs       Version, build time and commit shown in the footer
  wwwroot/
    index.html       Host page, <base href>
    css/app.css      All styling
    manifest.webmanifest
    icons/           App icons and favicon, rendered from art/icon.svg
tests/ShipLights.Tests/
  Program.cs         Checks the model code without a browser
art/icon.svg         Source of the app icon
tools/
  make-icons.ps1     Renders the PNG icons from art/icon.svg
  make-banner.ps1    Takes the README banner (images/banner.png) from the running app
```

## Running locally

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/ShipLights
```

Then open http://localhost:5171.

Stop the app before building it again. A running dev server keeps the list of files it started with, and after a rebuild the page can hang while loading.

## Tests

```bash
dotnet run --project tests/ShipLights.Tests
```

The tests check what each vessel shows from each direction, the heading and action rules, and the look-alikes. They also generate 3000 random situations and check each one: a real collision course, the right answer accepted, and four different answer options. The exit code is the number of failed checks.

## Publishing

Pushing to `main` runs the tests, builds the app and deploys it to GitHub Pages (<https://kreaton.github.io/ShipLights/>) with [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml). The version is `1.0.<run number>`, set in [`Directory.Build.props`](Directory.Build.props).

Pages serves the app from `/ShipLights/`, so the workflow rewrites `<base href="/" />` in `index.html` to match.

## Icons and banner

Both are made with Windows PowerShell and headless Edge:

```bash
powershell -File tools/make-icons.ps1
powershell -File tools/make-banner.ps1   # with the app running on localhost:5171
```

## Changelog

See [CHANGELOG.md](https://github.com/kreaton/ShipLights/blob/changelog/CHANGELOG.md) for what changed in each deployed version. It is rebuilt from the commit history after every deploy (`.github/workflows/changelog.yml`).

## License & Authorship

This project is distributed under the terms of the [MIT License](LICENSE).

**AI authorship note:** Most of the source code in this repository was generated with AI coding agents (Claude Code), under my direction and review. Purely AI-generated material may not be eligible for copyright protection in some jurisdictions. To the extent any part of this project is protected by copyright, it is licensed under the MIT License, and the license's warranty and liability disclaimers apply to the project as a whole.

<!-- notices:start -->
### Independent development

Ship Lights is an independent, personal project developed by Per Hejndorf. It is not affiliated with, endorsed by or sponsored by the IMO, Microsoft or any other rights holder. Product names and logos are trademarks of their respective owners and are used only to identify the services and tools the project works with.

### Third-party notices and asset provenance

[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) lists every third-party library, font and online service the project uses, with version, licence, source and whether it was modified. It also records where the icons, images, audio and video came from and how they are licensed.
<!-- notices:end -->
