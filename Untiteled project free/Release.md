# Windows playtest for phases 19 and 20

This is a test candidate for Unity 6000.3.8f1. Public distribution is pending standalone testing,
hardware measurements and permission review. The project version, company and product identifiers are
unchanged to keep existing player data in place.

## Reproducible checks

1. Open the project in Unity. Run the Edit Mode suite in **Window → General → Test Runner**.
   Check the Console after import. Save the Gameplay scene before building.
2. Run **Tools → Untitled → Check campaign**. It checks startup order, the campaign settings,
   missing references and scripts, input and HUD wiring, apartment interactions, and whether
   the player capsule starts inside a solid collider. The editor inspects an unopened scene
   in a preview and closes it afterwards.
3. With Windows x86-64 active, select **Tools → Untitled → Build and run Windows playtest**.
   The command builds only Gameplay in a new timestamped directory under Builds.
   SampleScene remains available for editor tests. **Build Windows playtest** creates
   the same player without starting it.
4. Play for at least 12 active seconds and quit normally. Keep the editor open for the result.
   The check looks for the non-development startup marker, a frame sample, a clean process exit
   and common errors in playtest.log. It cannot certify performance or a complete playthrough.
   Logs and the dependency review list can contain local paths. Keep them out of public packages.
5. Check the build on a separate Windows installation with a fresh OS user. Use a copy of
   existing save data for migration and damage tests. Preserve originals.

## Evidence and outstanding checks

| Area | Checked in the development workspace | Still needed in Unity or a standalone build |
| --- | --- | --- |
| Basic | A deterministic simulation using two safe jobs, seven active minutes and five minutes of sleep per day reached Day 7 at 42 minutes and Day 100 at 11 h 33 min. Rent cleared on Days 30, 60 and 90. | Measure a first playthrough with normal exploration, interruptions, missed jobs and the four-floor route. Target 42–63 minutes to Day 7. |
| Modes | Separate seed records, neutral standings, fixed work pay, attempts, off-site and resident conclusions, practice reloads, shortcut exclusion and late endings. | Start each mode, change seeds, check the board and verify the timer and best time in the actual player. |
| Saves | Version 1 migration tests and checkpoint and collection data written by the previous branch revision. Backup recovery and preservation of two unreadable collection files. | Exit during a preview, reopen, check interrupted saves, file permissions and a separate fresh-install profile. |
| Controls and UI | Menu simulations cover capturing, conflicts, reset, prompts, key toggles, player/audio pause, distortion and display keep/timeout. | Exercise actual keyboard layouts, gamepad navigation, focus changes, fullscreen and windowed at 4:3, 16:9 and ultrawide. Confirm readable UI at 90–120%. |
| Scene | Serialized links, spawn, apartment routes, four floors, stair turns, swinging door geometry, resident positions and audio references. | Walk into table edges while jumping. Check stair landings and blocked doors, look for light leaks, listen to cues and confirm captions with sound off. |
| Public controls | A C# compile without editor or development symbols excluded the developer menu and shortcut labels. | Confirm F1 is inert, the camera and cursor restore after sleep, and all endings return to the landing in the actual player. |

The automated simulations used a C# runner and local Unity API substitutes. Editor API compilation,
import, shader compilation, physical display changes and Windows performance still require the real engine.
For the lower-end test, record CPU, GPU, RAM, window size, selected world detail and pacing. Compare
180 and 240 lines in the apartment and busy hallways. Inspect long frames while opening doors
and reloading. The built-in measurement samples the first ten active seconds after a two-second
warm-up and reports average FPS and p95 frame time. Values at or above 250 ms share the last bin.

## Credits and rights review

Use the generated review-dependencies.txt as a starting inventory. It includes the campaign
dependencies and Resources folders. Check the final build report, package dependencies and
embedded model materials too. A repository entry alone does not establish redistribution rights.

| Source | Review status |
| --- | --- |
| Project design and code | Credits use the repository owner's handle and disclose Codex assistance. Confirm the preferred credit and contributor permissions before publishing. |
| Assets/models, especially room13.fbx | Confirm source, commercial permissions and required attribution for the apartment, imported meshes, images and embedded textures. Other apartment models may be unused. |
| Assets/Resources/Room13UI | Check permission for the supplied alphabet, decorations, interaction art and stat images plus the notebook artwork. Check whether translated prompts need fresh art. |
| Assets/PlayerSounds, Hallway, Materials and AsseturiCiordite | Verify the provenance of clips, image textures, legacy models and materials. Check Resources even when the scene has no direct reference. |
| Liberation Sans | The repository contains the SIL Open Font License 1.1. The playtest builder includes the notice. Keep it with redistributed font assets. |
| TextMesh Pro sprites | The builder copies the bundled EmojiOne attribution. Confirm any applicable terms if those sprites ship. |
| Unity, rendering and packages | Review engine and package notices, the mobile dependency resolver license and any enabled third-party services. Check whether Ads and Analytics packages are needed and what is enabled in the built player. |

English is the only supported language. **Tools → Untitled → Export English text review** creates
Builds/Review/english.tsv with candidate script literals and source locations. Review dynamic fragments,
format arguments, singular and plural forms, scene text and image lettering by hand. The sheet includes
some internal identifiers. A translated edition also needs glyph coverage and UI layout tests.

For bugs, record the reproduction steps, mode, seed, day, floor, build and display settings from
**Esc → Credits → Diagnostics**. Review local logs for personal information before attaching them.
Resolve save loss, startup failures and blocked routes first. Keep Hell and its weekly events for
the post-release plan. Any future store footage should show only implemented features.
