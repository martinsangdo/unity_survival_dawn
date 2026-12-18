# Heroes by Fire — Survive Until Dawn

## Boss artwork

The ten transparent side-view sheets in `Assets/Resources/Bosses` are numbered in map order. Each 1536 × 1536 sheet has four 384 × 384 frames per row. From the top, the rows show idle, movement, attack and casting. Side poses face right and mirror horizontally. Each companion Vertical sheet contains north movement, south movement, north action and south action rows. Vertical idle holds the first pose. Vertical attacks and casts share a directional action row at their respective speeds. Each Death sheet contains eight poses in two rows, played once at 10 fps. See [artwork provenance](ARTWORK-PROVENANCE.md). Keep the point-filtered import settings and the ground line at 81% of the cell height when replacing art. The sheets contain original boss designs generated for this project.

`CharacterArt.Boss` loads the requested sheet. `UnitController` maps the existing combat animation clock to the new poses. Spell progress comes from `BossFight`. Use `-relayPreview -guidePreview -bossPreview` for a staged Night 96 screenshot.

## Finale nights

Every twelfth night brings a boss at 01:00 remaining. Defeat it before the timer reaches zero and protect the campfire until dawn. A surviving boss ends the run without a rescue or progression reward. The attack banner tells you whether to move inside or outside the marked ring.

| Night | Boss | Pattern |
|---|---|---|
| 12 | Briar Chief | Summons a pair of goblins, then targets a defender with thorns. |
| 24 | Tidecaller | Hits units beyond the camp ring, then fires two volleys. |
| 36 | Gilded Sentinel | Resists 75% of direct damage, then strikes nearby units. |
| 48 | Mire Witch | Drains health and casts mist that also damages beacons. |
| 60 | Siege Marshal | Rushes the fire, then bombs two marked spots. |
| 72 | Frost Giant | Slows movement before a close-range shatter attack. |
| 84 | Sand Wyrm | Burrows to a marked spot, then slows units outside camp. |
| 96 | Magma Titan | Drops two meteors and erupts around itself. |
| 108 | Fallen King | Summons armored guards, heals nearby enemies and slams the ground. |
| 120 | Lord of Shadows | Drains fuel, steals health, burrows and fires a volley. |

## Campaign map

From camp, open **Campaign map** to browse the route. The arrows show earlier or later nights, including locked regions. A gold emblem marks each boss night. Tap an unlocked number to select it in camp, or **Back to camp** to keep your current selection.

## Play in Unity

1. In Unity Hub add this directory as a local project. Select 6000.6.10f1. Let the editor resolve Packages/manifest.json and finish importing.
2. Open Assets/Relay.unity. The saved scene contains the camera and Relay bootstrap. The world and canvases appear in Play Mode.
3. In Game view choose 9:16 or 720 × 1280. Press Play, press **Start Night 1 with guide** or **Start without guide**. Arrows beside the night title let you switch between unlocked nights.
4. Drag to pan. On phones, spread two fingers on the map to zoom in or pinch to zoom out. Tap a tree to send a pawn. Tap the fire or **Refuel camp** to spend 10 wood on the central campfire. Beacons do not use fuel. Tap **Recruit** to see portraits and prices. Unavailable choices are dimmed.
5. Choose **Build** to start placing a beacon. Move the mouse over the map and click to place, or drag on the touchscreen and release. The ring shows coverage. Green means valid and red means blocked. Right-click, press Escape or tap **Cancel** to cancel. Tapping empty ground outside Build mode never starts placement. Select a defender, then tap a destination. Archers need camp or beacon light. A flare alone does not support an archer post. If the light goes out, the archer falls back toward camp.
6. Kill enemies or tap illuminated mines for gold. Recruit defenders with gold. Guardians (Night 13, 40 gold) intercept half of nearby allies’ damage. Healers (Night 37, 35 gold) restore nearby allies. Rangers (Night 61, 45 gold) need light and pierce aligned enemies. Unlocks follow the highest night reached, including on replays. Pick one card at midnight to resume the clock. At dawn, take the optional double reward before returning to camp.
7. Open **Camp upgrades** and tap a card to spend embers on a permanent upgrade. Press **Back to camp** to return. Each has five ranks. First Light is available once after losing the fire with less than 30 seconds remaining.

## First night and combat controls

The optional guide pauses for instructions, tree selection, refueling and recruitment. Time advances during wood delivery and combat. Skip continues the current night. Select Night 1 again in camp to replay it. Guided purchases use normal resources. Refueling tops out at 100%, so in regular play wait until about 78% before buying a 22% refill.

- Tap a knight to see sword reach in gold and chase range in green. Tap an archer to see bow range. Tap the same defender again to deselect.
- Tap an enemy to mark it in red. Defenders prioritize it while in range and otherwise attack nearby enemies. Tap the same enemy again to clear priority.
- The red arrow points from the camera toward the enemy nearest camp. The bar turns red and the flame pulses at 30% fuel. Gold pointers guide tutorial actions.
- Open the backpack to pause, claim emergency wood, reveal the map for eight seconds, center the camera, or open Help and Settings. Toggle action labels or enemy arrows in Settings. Preferences persist locally. Guided actions retain labels.
- Damaged units show health bars. Floating amounts show wood deliveries, enemy gold and mine pickups.

## Architecture and tuning

- Assets/Campaign.asset holds the 120 serialized NightData records, prices and progression coefficients. Edit this asset to balance the game. Generate() supplies defaults when creating a fresh campaign. Keep sizes within the 40 × 40 navigation buffer and durations within the 210-second HUD cache.
- Specialist waves alternate with standard waves beginning on Night 13. Goblin archers, armored goblins, barrel bombers, shamans and brutes debut on Nights 13, 25, 49, 73 and 85. Maps 9 and 10 add escorts and elite pairs.
- NightPlan.cs contains one matching layout and wave plan per record. Keep both lists in campaign order. Maps 6–10 use ExpansionTerrain for terrain masks and pixel tiles. Progression uses the asset length. Existing saves at Night 60 unlock Night 61 on their next Night 60 victory.
- GameManager owns the simulation clock. Prep, defeat, victory and card selection suspend simulation. Tick advances light, waves, actors, effects and end conditions. A tie at zero seconds favors dawn only if no boss is pending.
- Board creates Ground_Tilemap and Colliders_Tilemap. River Crossing splits winding rivers around bridged islands. Gold Hollows has winding mountain ridges with two passes. Board checks row masks for clear paths and uses a reusable breadth-first queue around obstacles. Units move by transform and consult the same blocked cells as the collision map. Trees and friendly units allow passage.
- Art loads Assets/Resources/TinySwords.png at 64 PPU with point filtering. LightPulse animates the flames and uses a separate radial SpriteMask. Darkness is a masked 235/255 black overlay. Damage digits, sparks and masks are generated separately.
- The runtime preallocates 5 workers with carried logs, 8 defenders, 25 enemy slots, 24 beacons and 128 shared effects. Recruiting and spawning share the 30-actor limit. The pool recycles enemy instances with a generation counter so old arrows cannot hit a reused slot.
- Hud uses uGUI, safe-area anchors and cached numeric labels. CameraPanController uses legacy touch and mouse input. Leave Active Input Handling set to Input Manager or Both.
- AdManager events grant offline rewards immediately. No SDK, network service or ad impression is involved. Each reward is limited to one use per run. The interstitial event has no subscriber.
- PlayerPrefs key relay.v1 stores JSON. Wins bank remaining gold above the free starting allowance and unlock the next night. Losses leave the previous bank intact. Camp purchases and double rewards save immediately. No mid-run checkpoint is stored.

## Mobile builds

1. Install Android Build Support with SDK, NDK and OpenJDK or iOS Build Support in Unity Hub for this editor version.
2. In File → Build Profiles select the target and switch platform. Check that Assets/Relay.unity is enabled first in the scene list.
3. Android and iOS both use `com.xufagroup.heroesbyfire`. Set the version and signing details in Player Settings. Keep landscape-only auto-rotation and the included 2D URP quality profiles.
4. For Android use Build And Run with a connected device. For iOS export an Xcode project, select the signing team and run on a device.
5. Profile on hardware with a busy final wave. Check touch cancellation, notches, resume behavior, GC Alloc, frame time and thermal throttling. The requested 60 fps is a target. Device performance is unmeasured.

## Repeatable checks

Close the editor for this project and run from this directory on macOS.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.6.10f1/Unity.app/Contents/MacOS/Unity
"$UNITY" -batchmode -nographics -projectPath "$PWD" -executeMethod RelayChecks.Run -logFile "$PWD/relay-check.log"
```

The runner enters Play Mode and exits itself. It uses a separate relay.test save. Look for RELAY CHECKS PASSED. It exercises every layout, bridge and cliff routing, spawning, harvesting, purchasing, reward guards, midnight, defeat, rescue, progression and longer simulations. The longer checks require night one victory and terminal outcomes for act finales. They do not establish difficulty balance.

To render a landscape preview, omit `-nographics` and append `-relayPreview`. This writes Logs/landscape.png using a 960 × 540 render target and camera-space UI.

## Artwork

[Pixel Frog — Tiny Swords](https://pixelfrog-assets.itch.io/tiny-swords), download **TS_old version_CC0 Licensed**, Update 010, [CC0](https://creativecommons.org/publicdomain/zero/1.0/). This license identification applies to the old edition only. Source archive SHA-256 is `e4d79bd4514bad153cfa1cc8f4c8d8bf10ed39bf69bd98b83bdc46c03d14bb9c`.

The atlas uses blue human units, red torch and TNT goblins, a purple running torch goblin for scouts, a goblin tower, a gold mine, trees, arrows, wood and terrain. Fire frames are composited over a log for camp and a stump for beacons. CharacterArt shares the frame layout between the editor baker and runtime. The 2048 × 2048 sheet holds 228 character and effect frames alongside the environment. UnitController advances clips using simulation time, so opening the perk screen pauses the action. Workers carry the log over their raised hands and swing the axe faster with chop upgrades.

Knights alternate sword strikes, archers aim in five directions with horizontal mirroring, and torch goblins and scouts use directional swings. The first strike now has a visible windup. Melee contact occurs after 3/14 second, arrows release after 4/12 second, and sappers detonate after 7/14 second. Losing range before contact can interrupt a strike. Attack intervals include windup. Defeated units return to the pool immediately. The boss defeat sequence or ordinary Tiny Swords skull effect plays independently. Sappers that detonate play an explosion instead.

Append `-relayMotion` to the graphical `-relayPreview` command to capture eight seconds of staged combat at 18 fps in Logs/Motion. The preview injects enemies early for inspection and does not alter the campaign.

The baked atlas is included. To regenerate it, extract the PNGs from the archive into Logs/ts with flattened paths, ignoring __MACOSX. Then run the following with Unity closed and UNITY set as above.

```sh
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -executeMethod TinySwordsAtlas.Bake
```


## Interface artwork

Assets/Resources/Interface.png contains Tiny Swords CC0 button frames, parchment, portraits, wood, gold and fire alongside custom pixel symbols for Build, Recruit, the backpack and night. To rebuild it from the same extracted source PNGs as the world atlas, run the atlas command above with `-executeMethod InterfaceAtlas.Bake`. The gameplay UI is in Hud.Actions.cs and Hud.Guidance.cs. Add `-guidePreview` to the graphical preview command to capture the menus, tutorial and targeting states.

Rebuild the second character atlas with `TinySwordsAtlas.BakeReinforcements` using the same source directory. Add `-guidePreview -rosterPreview` to the graphical preview command for locked and unlocked recruitment screenshots.
