# Gameplay foundation

Open `Assets/Scenes/Gameplay.unity` to play the campaign prototype. Builds start here.
The platform and table are temporary. Food and water are single-use in this scene.
The original `SampleScene` still has the chasing ball and repeatable pickups.
Both scenes include the session and menus. Check for the day timer in the top right after pressing Play.

## Controls

Use WASD, mouse look, left Shift to sprint, either Ctrl to crouch, Space to jump and E to interact.
Esc pauses play and opens the volume, sensitivity and field-of-view controls. Resume to keep
these preferences between launches. The day timer shows elapsed minutes and seconds.
In the Unity editor or a development build, F1 opens Run Tools. You can also choose
Run Tools from the Esc menu if the keyboard or editor intercepts F1.
Run data stays in memory during the session. There is no disk checkpoint yet.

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
6. In SampleScene, repeat the Esc and F1 checks. Also open Run Tools from the pause menu.
   Check the ball, 1.5-second pickup respawn and original movement.
