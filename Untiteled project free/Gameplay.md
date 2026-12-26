# Gameplay foundation

Open `Assets/Scenes/Gameplay.unity` to play the campaign prototype. Builds start here.
You start beside the bed in Room 13. Look at the bedroom door and press E to open it.
Cross the hall to the kitchen for the single-use apple and water on the counter.
E also operates the bathroom door and the switches in the bedroom, entry and kitchen.
Step clear of a swinging door if it stops. The front door stays shut until the landing is built.
The original `SampleScene` still has the chasing ball and repeatable pickups.
Both scenes include the session and menus. Check for the day timer in the top right after pressing Play.

## Controls

Use WASD, mouse look, left Shift to sprint, either Ctrl to crouch, Space to jump and E to interact.
Esc pauses play and opens the volume, sensitivity, field of view and PS1 Distortion controls.
Use the last row to adjust vertex movement, texture warping and dithering in 25% steps.
At 0% all three are off. The world stays at 240p and text stays at native resolution.
Resume to save these preferences between launches. The day timer shows elapsed minutes and seconds.
In the Unity editor or a development build, F1 opens Run Tools. You can also choose
Run Tools from the Esc menu if the keyboard or editor intercepts F1.
Run data stays in memory during the session. There is no disk checkpoint yet.

## Room 13

The scene uses `Assets/Prefabs/Room13Apartment.prefab`. The nested `room13.fbx` instance
is scaled uniformly to 0.08 and raised by 0.063541 so the floor is at Y = 0. The player
stays 3 units tall. The bedroom doorway has about 3.53 units of headroom, the chair seat is
about 1.08 units high and the kitchen counter is 1.38 units high.

Keep the wrapper at unit scale when editing the room. Box colliders, hinges, switches
and lights are separate from the model. If the FBX changes, check the door part names and
the fit of those colliders. Play Mode disables the imported fridge light and handles legacy
materials on this instance. The original model and its import settings stay shared.

## Indoor picture and sound

The bedroom light is warm and the entry light is cool. Fog stays off. The Gameplay camera
overrides the Retro Display defaults for the apartment. Room13Interior applies the point-filtered
shader to opaque surfaces at runtime. Glass, cutouts and emissive URP materials keep their shaders.

The bedroom rug and entry mat use soft steps. The kitchen and bathroom use tile steps.
Bare floors use the original walk and run sounds. The shallow FootstepSurface triggers in
Floor and ceiling only select clips. Keep their footprints separate when editing the room.
Player Sounds on the player controls step volume. For the fridge or either door, adjust
Volume and Range on the corresponding Spatial Sound component before entering Play Mode.
All of them follow Master Volume and pause with the game.

## Building another gameplay scene

Use the Player and SurvivalHUD prefabs, one EventSystem and the Game Session root.
Assign the player's SurvivalStats to the HUD and the HUD to PlayerInteractor.
The prefabs also look for their partner once if left unassigned.
Game Session keeps the current run across scene loads and discards duplicate session roots.
Set Seconds Per Day (default 720) and Fixed Seed (0 for random) before pressing Play.
The Player prefab drains 7 hunger and 9 thirst per active minute. Its Inspector rates are per second.

Use Run.Clock for world time and ActiveMinuteCompleted for events. SkipWorldTime advances
only the calendar. Choose Run.Roles, Run.Events or Run.Cosmetics for random draws so changes
to decor cannot change the mystery. Use SurvivalStats.Value for game decisions. HUD previews
affect only the visible meter.

## Checks

1. In Unity Test Runner, run the Edit Mode tests in Untitled.Core.Tests.
2. In Gameplay, pause while sprinting. Confirm the day timer, meters, player and audio stop.
   Check that moving the mouse, jumping and pressing E in the menu do nothing in the world.
3. Adjust the settings, resume and restart Play Mode. Check the settings survived.
4. In the editor or a development build, press F1. Advance a world minute and confirm active
   time stays fixed. Preview thirst at 5 and check the real meter in the panel. Clear the preview.
5. Eat an apple and restart with the same seed. Check for Day 1, fresh meters and pickups,
   the same seed, one listener, a single HUD and a working cursor.
6. In Gameplay, walk from the bed through the bedroom door without crouching. Operate
   each switch, try blocking the bathroom door and step clear. Walk back to the bedroom.
   Check the camera near the ceiling when jumping and near furniture when crouching.
7. Walk across the bedroom rug, hall, entry mat and kitchen. Listen for changes in the
   steps and a hum that grows near the fridge. Each door should click as it leaves the
   frame and when it closes. Blocking it mid-swing should be silent.
8. Compare 100% and 0% distortion while looking along the counter and at a light switch.
   Check the interaction prompts at both settings and verify the saved value after a restart.
9. In SampleScene, repeat the Esc and F1 checks. Also open Run Tools from the pause menu.
   Check the ball, 1.5-second pickup respawn and original movement.
