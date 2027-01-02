# The Awakening of Cthulhu

A single-player world-map strategy game by Lucid Labworks Studio. You are the hidden will behind a cult spread across eight world regions. Grow congregations, spend Influence, sacrifice followers for Dread, and prepare three ritual sites before the stars pass out of alignment, or before the world works out what you are.

The game is set in a lamp-lit cult archive from 1908 to 1926: the map is an old sea chart, each region is a case file, and threats arrive in dated dispatches. Every graphic and sound is generated in code.

## Status

- **Local 0.16.0** (`alignment-14`) adds [D29](docs/gdd/02_Game_Design/Contrarritual.md) to new Cthulhu games. A false trail, paid for in another cell, can draw Vale away from a clue. Four verified leads let the lodges race to seal R’lyeh. Existing campaigns keep their original ending rules. Every cell past the fourth adds world awareness when it is seeded: 2, 4, 6, then 8. Serious threats left unanswered in cells without an altar add awareness too. Three altars kept ready before the alignment shorten the final rite by up to three months. The start screen keeps a record of the eight endings, with no effect on the rules.
- **Version 0.15.1** (`alignment-13`) is live on itch.io. The interface is redrawn as an engraved 1908 archive, and every order states what it brings, costs and loses before you confirm it. Rules and saves are those of 0.15.0. Changes per build are in the [version log](docs/playtests/versiones.md).
- **Engine:** Unity 6.3 LTS (6000.3.25f1) since 0.5.0. Versions 0.2.0–0.4.0 were made in Godot 4.7. They stay in `godot/` and on the `godot` branch until that version is retired.
- **Release:** a free, short, complete game, released mainly on **Steam** as a desktop build (Linux now, Windows later).
- **Public demo:** the free browser demo is on [itch.io](https://shamanllamagames.itch.io/the-awakening-of-cthulhu), open without a password since 2026-11-24. The game is still in development. The [0.15.1 WebGL build](docs/playtests/itch-page.md) offers an optional GTC playtest until January 13, 2027 at 17:00 UTC. Choose **Play without sharing** to start without sending playtest data. Players can also leave feedback on itch.io.

The design, the decisions taken and the open questions are in the [GDD](docs/gdd/README.md), written in Spanish.

## Playing

1. Choose a difficulty, optionally enter a world seed, and click **Begin**. If a playtest is active, the game asks whether you want to join the first time you play. Both choices let you play.
2. Select a region on the map or open **Menu → Regions** to compare how many followers each site needs. Select **Plant the First Cell** in the case file to found your cult.
3. Click any region to open its case file. The **Region** tab groups actions under **CULT**, **RITES**, **OMENS** and **DEEP**. With a mouse, hover over an action to see its cost, risk and why it is unavailable, then click it. On a touch screen, the first tap explains the action and a button below performs it.
4. Dispatches above the chart are sorted by deadline. Select one to see the consequences and responses, or open **All** when the list overflows. On Normal, random checks occur every seven months during preparation and every four months from alignment onward. Easy and Hard keep four-month checks throughout. Inspector Vale and your own actions can draw attention between checks. The three basic responses are **OBSTRUCT**, **SCATTER** and **SILENCE**.
5. Inspector Vale has his own countdown and tab, even when an investigation targets the same region. Buy him off or use False prophecy to lead him to another cell.
6. The ledger below the chart distinguishes funded sites from ready ones. Select a site in the ledger to inspect support and preparation. On the map, a site seal opens Rites, a red warning opens the threat and a violet diamond opens Omens.
7. Story pages follow an agenda: the next one is announced beside the dispatches with what it will ask, and it stops the clock until you decide. Review the chronicle with **C**, from the menu or by clicking the latest entry above the chart.

| Key | Action |
|---|---|
| Space | Pause or resume |
| 1, 2 | Normal or fast speed |
| Esc | Close the case file or open the menu |
| G | Pause and compare all eight regions, including simultaneous threats and visits from Vale |
| Tab / Shift+Tab | Next or previous region |
| C, T, H | Chronicle, talents, guide |
| A | Review pending dispatches |
| F | Review the final rite during alignment |
| + / −, R | Zoom in or out, reset the map |
| Left / Right, Up / Down, Enter | Switch sections, select and confirm a case file action |
| Page Up / Page Down | Scroll a document |
| N | Dismiss the current note |

Actions take no time, so pausing to plan is expected. The game pauses when the window loses focus and saves after every action and month. **Return to title** keeps the run available under **Continue**. The title screen shows your next decision, nearest threat or progress toward the rite. Open **New game options** on compact screens to configure a new run. The game asks before replacing the previous run. On desktop, **Quit to desktop** is on the title screen. A save from an incompatible ruleset retires the unfinished run and keeps settings and playtest records. If saving fails, keep the window open to continue the current run. Reopening the game can restore an earlier save.

Adjust interface size (100–200 %) on the title screen or in **Menu → Settings**, alongside sound, motion and goals. **How to Play** includes a map legend and keyboard shortcuts. Open **GTC Playtest Lab** (or **Export data** when no lab is active) to export local data. Development builds also offer time controls there to advance 1, 12 or 120 months without granting resources.

## How it plays

- **Followers** are the cult. They recruit on their own, earn Influence, and carry ritual sites.
- **Influence** pays for recruiting, opening cells in neighbouring regions, hiding evidence, answering threats and converting prominent figures.
- **Dread** comes from sacrifice (40 followers for 25 Dread), omens and Madness. It pays for sites, manifestations and silencing.
- **Madness** is left in a region by manifestations (+20) and sacrifices (+10) and fades 1 a month. Each month a region yields Madness/20 Dread, and a preparing site there gains Madness/100 extra months (at 50, one month every two). It has a price: it raises threat pressure, and from 50 it draws occult threats to hidden cells and adds world awareness.
- **Awareness** is how much the world knows. It grows with the share of humanity that follows you and slows income and recruitment. At 100 the run is lost. Every action that raises it shows the amount in its price. Concealing evidence lowers it by 3, at a price that rises with awareness; that world effect then rests for 6 months in every region (9 on Hard), while local concealment keeps working. **Bury the record** lowers it by 5 for 50 Influence, plus 35 for every earlier burial (15 on Easy, 40 on Hard), and leaves +8 Exposure in that region. Manifestations draw less attention and convert more in mystical regions (Africa, Latin America) than in sceptical ones (Europe, North America).
- **Ritual sites** cost 40 Influence and 60, then 100, then 160 Dread, plus 1 Influence a month. Each needs 24 supported months to prepare (20 on Easy). A site is supported while a quarter of its region's population follows you: 75 followers in Oceania, 450 in South Asia.
- **Threats** grow out of exposure, public worship, sites and awareness. The file shows three basic responses, plus Devour memory and False prophecy once you have three ready sites.
  - **Obstruct:** 30 Influence per severity, and no further obstructing in that region for a year.
  - **Scatter:** free, but the cell hides for 8 months without recruiting, earning or advancing its site.
  - **Silence:** 20 Dread per severity, and world awareness rises.

  Obstructing or silencing protects the region for at least 5 months. A longer truce already in effect stays in place.
- **Omens and figures:** nightmares and eclipses give Dread or speed up a site. Converted celebrities and politicians help in secret until you reveal them.
- **The talent tree** replaces the doctrine. Three branches (Congregation, Hidden hand, Harbinger) hold four talents each: a root, two middle talents that exclude each other, and a capstone. Seals open with time (5 on Normal, 6 on Easy, 4 on Hard) and each talent costs more Influence than the last (40, 65, 90…; 30, 50, 70… on Easy), so no run takes the whole tree. Each branch ends in a capstone that changes how you win: **The Great Procession** (with five public regions when the rite begins, it lasts 8 months instead of 12, at a cost in awareness), **The world forgets** (once per run: −25 awareness and every threat cancelled, but every cell scatters for 6 months) and **Dreams of R'lyeh** (sacrifices leave twice the Madness and Madness spreads to neighbouring cells; during the rite, each sacrifice that keeps three sites supported advances it a month, two where Madness is 30+). Every talent shows what it has given you this run.
- **Restore the site:** an ignored occult threat takes 6 preparation months from a site (5 on Easy); you can buy back half of them for 30 Influence a month.
- **The Deep.** One prepared, supported altar lets you send whispers across the map or hasten a second altar at the cost of an occult inquiry. Two let you link neighbouring cells. Three let you devour an investigation or divert it to a neighbour. The case file lists each region’s advantage.
- **The ward.** Each month with at least one ready altar through month 200 adds one thread. A complete ward (48 months) shields your sites from the coordinated strike during the Breach.
- **The end:** after 200 months (September 1924) the alignment opens and the game pauses. With 100 Dread and three prepared, supported sites, begin the final rite and hold the sites for 12 months within the 24-month window. A scattered, unsupported or damaged site halts the rite until it recovers, and the rite band says which one. Choose a dream, face the Breach, then decide whether to consume a whole congregation in the Waking. Three altars must still stand at the last beat.

A run is about seven and a half minutes at 1×, plus pauses. The target is 15–30 minute sessions. The values are still being tuned with playtests. Common values are in [`Balance.cs`](unity/Assets/Awakening/Core/Rules/Balance.cs) and [`GameData.cs`](unity/Assets/Awakening/Core/Rules/GameData.cs).

## Development

Cthulhu is the only playable Old God. Each run carries its own [rules and catalog](unity/Assets/Awakening/Core/Rules/OldGod.cs). Each god supplies a [victory condition](unity/Assets/Awakening/Core/Rules/VictoryCondition.cs). Only Cthulhu requires sites and alignment. See the [integration guide](docs/gdd/08_Programacion_y_Technical_Design/Base_tecnica.md) and the [test-only second god](core-tests/Tests/OldGodTests.cs). Existing `alignment-10`, `alignment-11` and `alignment-12` runs resume under `alignment-13`. Saves without an Old God identifier use Cthulhu.

Close older desktop versions before opening this build. Only versions sharing the new writer lock can guarantee exclusive access. During a playtest, stopping participation cancels pending sends immediately. Wait for the save confirmation before closing. Earlier backups, recovery files, exports and records already received by GTC may still contain data.

You need:

- the .NET 8 SDK for the rule tests;
- Unity 6000.3.25f1 (6.3 LTS) to build and play from the editor.

Only LTS versions are used, and nothing marked experimental.

```bash
dotnet test core-tests/Tests                                       # rules, saves, playtest capture
dotnet run --project core-tests/Tools -- measure --seeds=48        # bot win rates per strategy
```

The rules in `unity/Assets/Awakening/Core/` do not depend on Unity, so they are tested with plain .NET. Builds, screenshots, the 60-combination layout check and web load measurement are in [unity/README.md](unity/README.md).

Every change to the game goes with its playtest record, in the same change:

- raise `bundleVersion` in `unity/ProjectSettings/ProjectSettings.asset`: minor for rules or balance, patch for UI or text;
- a rule or balance change needs a new ruleset;
- a change to actions, regions, doctrines or events needs a new playtest adapter;
- add an entry to the [version log](docs/playtests/versiones.md).

The details are in [CLAUDE.md](CLAUDE.md). A rule change also updates the GDD.

## Repository

| Path | Contents |
|---|---|
| `unity/Assets/Awakening/Core/` | Rules, saves, playtest capture and the game session, with no Unity dependencies |
| `unity/Assets/Awakening/Platform/` | Browser and desktop saves, playtest transport |
| `unity/Assets/Awakening/UI/` | Screens, case files, dialogs, the chart, palette and sound |
| `core-tests/` | `dotnet` tests and tools (bot measurement, recorded traces) |
| `docs/gdd/` | Game design document |
| `docs/playtests/` | Version log and playtest records |
| `docs/unity/` | Port plan and verification |
| `godot/` | Godot 0.4.0 version, kept as a reference |
| `src/` | Original React/TypeScript prototype, historical only |
| `scripts/` | Map geometry, WebGL template and web load measurement |

## Credits

A game by Lucid Labworks Studio. The map uses [Natural Earth](unity/Assets/Awakening/Licenses/NATURAL_EARTH.md) public-domain outlines. The fonts are IM Fell English, Old Standard TT and Courier Prime, under the SIL Open Font License ([licences](unity/Assets/Awakening/Licenses/)). The GDD adapts the GDD templates of Game Time Continuum, with permission.
