# Room 13 playtest

Open `Assets/Scenes/Gameplay.unity` to play the campaign prototype. Builds start here.
You start beside the bed in Room 13. Look at the bedroom door and press E to open it.
Cross the hall and press E to take the apple and water on the kitchen counter. Press I to inspect or consume them.
E also operates the bathroom door and the switches in the bedroom, entry and kitchen.
Step clear of a swinging door if it stops. Use E on the front door across from the window and walk out onto Floor 3.
The original `SampleScene` still has the chasing ball and repeatable pickups.
Both scenes include the session and menus. Read stats in the notebook beside the laptop or enable the HUD with F1.

## Starting a new run

Open **Esc → New Run** or choose **New Run** on the landing. Select a mode and press **Begin**.
This discards the current attempt without granting a reward. The last sleep checkpoint
survives until the next successful save. The controls below describe the default keys.

| Mode | Rules |
| --- | --- |
| Basic | The default campaign. Roles are drawn for each run. All ordinary systems and one active disturbance at a time are available. |
| Strategist | Select a repeatable seed. The floor guide and notebook name the manager. Residents keep neutral dispositions while trust is tracked. The deduction board counts matching sources. Starting Night Windows spends the day's single attempt. A match earns $60 even at maximum mastery. Safe work stays available. |
| Speedrun | Select a seed and solve the observer pass mystery. File a correct conclusion from the notebook to stop the timer and see the result. Each seed has its own local personal best. |

Strategist and Speedrun use 720-second days, fixed $60 Night Windows payouts and the same three seeds.
They disable dice, Tarot, disturbances, specialty goods, privacy and stat boosters. Gifts and normal
food still work. Basic retains its own payout range and optional modifiers.

Speedrun measures unscaled time during active play. Pausing, reading menus, loading and the world
time skipped by sleep do not advance it. The timer appears even with the stat HUD hidden.
Use the Floor 1 pass notice, speak to the witness or get the archived statement, then listen at
the Floor 4 call box from Day 3. Check both records in the notebook. A wrong filing delays
the next attempt until tomorrow. Sleeping in the same session preserves eligibility.
Loading a checkpoint from disk makes the run practice. Developer shortcuts, practice runs and
other endings cannot set a best. The local record is for personal comparison.

## Controls

Use WASD, mouse look, left Shift to sprint, either Ctrl to crouch, Space to jump and E to interact.
Esc pauses play and opens the volume, sensitivity, field of view and PS1 Distortion controls.
Use PS1 Distortion to adjust vertex movement, texture warping and dithering in 25% steps.
At 0% all three are off. The default world image is 240p. Text renders at native resolution.
Resume to save these preferences between launches. The day timer shows elapsed minutes and seconds.
In the Unity editor or a development build, F1 opens Run Tools. You can also choose
Run Tools from the Esc menu if the keyboard or editor intercepts F1.
Menus freeze both clocks. E closes interaction screens, I toggles pockets and Esc closes menus.
Only the Gameplay scene has apartment progression. After finishing a run, the next launch opens the landing.
Choose Esc, Continue, Load to restore a previous wake-up before making a new checkpoint.

### Preferences

- **Esc → Controls** changes movement, jump, crouch, sprint, interaction and pockets. Select an action and press a key. Esc cancels capture. Clear a conflict by assigning the old action to a free key first. Reset Keys restores the defaults. Both Ctrl keys share a binding.
- **Tab** or the right bumper selects the next menu button. Use arrows or the controller stick to navigate, then Enter or Submit to activate. Controller support covers menu navigation. Movement and looking use keyboard and mouse.
- **Esc → Display** changes resolution, window mode, frame pacing, world detail and interface scale. Try Settings starts a 15-second confirmation. Esc, focus loss or timeout restores the old display. Fullscreen and resolution changes need a standalone player for verification.
- **Esc → Encounters** controls challenge timing, encounter captions, reduced effects and player sounds. The last setting scales the Inspector volume. Master Volume affects all sources.
- **Esc → Credits → Diagnostics** shows version, seed, day, display information, a frame sample and the local save path. See [Release.md](Release.md) for standalone checks and open questions.

## From the apartment to the street

Turn left outside the front door and head for the stairs. Read the guide on the left with E.
Facing the flights, left climbs and right descends. Turn around at the half landing to finish
each floor. Follow the floor signs back to HOME. Stand clear of the outward swing.
The player can walk the entire building without a loading screen, a jump or a crouch.

- Floor 1 has Nadia's counter, a noticeboard opposite it, mailboxes closer to the entrance and the street door for story endings.
- Floor 2 has Darius's green dice table. Floor 4 has Iris's reading table and candles after minute 08.
  Press E at either table while its host is home. You can also ask to play in conversation.
- Floor 3 has four doors. Knock with E and accept an invitation during posted hours. Visit Mara,
  Elena and Luca's household, Victor or Alex. The adult hosts keep different hours. The door
  swings inward and closes behind you once you're clear. Press E on the door from inside to
  leave at any hour. You can also close an open door with E. Knock again for your next visit.
- Hours follow the twelve-minute building clock, scaled with Seconds Per Day. Look at a host,
  table, fixture or the guide and press E. Press E or Esc again to return to the hallway view.

Tenement on the apartment wrapper builds the floors in Play Mode. HouseMesh combines boxes
per room and keeps collision shapes separate. Each flight has one smooth ramp collider. The
front door uses the imported panel and handle. Its hinge state survives sleep like the others.

## Neighbours and the notebook

Use E on a resident to talk. Pick a response on the left. The speaker's name, portrait
and words appear along the bottom. The gold line below their words shows your notes
and changes to trust or social connection. Press E or Esc to leave.

The building clock runs from 00 to 12. The floor guide by
each stairwell lists visiting hours. Hosts can also be met outside their rooms.

- Look for Mara with her tote in the hall at 00 and near the street door at 01. At home
  she sketches and reads. Inspect the open sketchbook on the small table.
- Victor collects the post at 00. His weather radio lights up from 03 to 08.
- Alex leaves at 01 and returns through the lobby at 04. His stove runs from 05 to 08.
- Elena and Luca leave together at 02 and stop for groceries at 05. Luca has family dialogue
  and a toy train. Only adults can receive roles, give evidence or appear on the board.
- Nadia, Darius and Iris have activities outside their usual rooms. Use the counter directly
  for food and water at any time. The parlour tables also let you reach their hosts during business hours.

The notebook beside the laptop opens on Stats. People shows reputation, disposition and
the current favour. Case File keeps observations, impressions and records on separate pages.
E and Esc close the whole notebook from any page. Turning pages keeps the clock paused.

### Relationships

Greet someone once a day for +1 trust. Routine contact increases social connection by up to
6 a day. Friendly chats can also restore 0.5 base sanity per person, up to 2 each day.
No meaningful contact costs 3 social at midnight. Mood changes during a day. Disposition
follows trust, with Friendly at +25 and Angry at -25. A five-point margin prevents rapid flips.

Give one item from your pockets per person per day. A favourite adds 10 trust and another
suitable gift adds 5. The receipt loses that unit. An accepted favour sends you to a specified
floor guide. Pin the note by the end of tomorrow for +8 trust. Missing the deadline costs 4.
Prying costs 8 and ends the conversation for the day. An apology repairs up to 5 negative
trust once a day. An unwelcome visitor can always leave. Passing on an invitation costs nothing.

### Following the missing pass

1. Read Pass Notice on the Floor 1 noticeboard. The register gives two possible signers.
2. Ask the named witness about the pass from Day 2. A signed copy at the mailboxes from
   Day 3 works even if the witness refuses to talk. It counts as the same source.
3. From Day 3, visit the call box opposite Tarot on Floor 4. Finish any active call box job
   first and interact again. The dispatch recording explains what the pass was for.
4. Return to Case File in the notebook. Compare the register with the postal seal. Choose
   a resident or No Resident and confirm, or leave the question open. A wrong report costs
   15 trust with the person named or the manager for a false clearance. Retry the next day.
   Solving the case leaves the rest of the run playable.

The district office independently reviews Night Windows activity. Read District Mail at
the mailboxes. Suspicion thresholds are 25, 50, 75 and 90. Take days off to bring risk down.
Reaching 90 opens a district summons with the first piece of evidence. Acknowledge it
or stand down for three days. Ordinary paid work stays available. A day without Night
Windows reduces suspicion. Getting below 90 closes the case. While a warning is active,
another action that adds suspicion requires confirmation and can lead to arrest.

### Replaying cases

The role stream chooses one of seven adults in 85% of runs and the outside desk in 15%.
The manager is drawn independently and can be the agent. The manager's name is on the rent
screen. Friendly personal standing or established job trust can earn the one-time rent grace.
In the editor, Test Hostile on Game Session enables a separate 5% warning trial on new runs.
It excludes Luca and the agent. Standard play leaves this trial off.

The schedules use short walking routes and timed changes of location between shifts.
Travel between floors happens offstage. The clock reconstructs each route after a reload.
Version 3 checkpoints add mode and elapsed race time. Versions 1 and 2 resume as Basic.
Loading a version 1 checkpoint keeps its job trust and draws the case once. Back up the save
folder before switching to an older branch. Older builds cannot read the new checkpoint format.
Use the same seed in F1 to replay a role draw. The Edit Mode suite covers the two fixed
cases, all adult and manager combinations, no-agent runs and missed interviews.

## One day in Basic

1. Aim at the desk or laptop and press E. Sort three parcels by street initial for $16 once
   per day. Use the ledger to check the opening $150 and every payment or purchase.
2. Night Windows asks you to copy a row of lit windows. Click the bottom row to change
   a window and its neighbours. Submit once. Start charges suspicion even if you leave.
   The first three attempts cost 5, 10 and 20. Further attempts cost 20 each.
   Wins pay $20 to $100 and add 5 mastery. A day without attempts clears 3 suspicion.
   At 50 mastery recovery doubles. At 80 the specialty shop offers a seven-day privacy
   subscription. At 100 payouts increase by 25%, rounded down to whole dollars.
   Check District Mail on Floor 1 for investigation notices.
3. Press E at the fridge. Click an item to see its current benefit. Buy puts one in storage,
   Take moves one to your pockets and Store puts one back. The counter apple counts as
   a healthy meal. The fridge offers single groceries. The shop also takes bulk and mail orders.
4. The day lasts 12 minutes. Press E at the bed and select 3 to 6 minutes. Check the
   wake day and time before confirming. Sleep skips world time without ticking active
   needs. It refills stamina. With both hunger and thirst at least 10 it restores up to 2
   base sanity once per day. Poor sleep increases critical and isolation drain by 25%.
5. Sleep saves the resulting wake-up in room13.xml in Application.persistentDataPath.
   A validated replacement keeps the previous checkpoint in room13.xml.bak. Continue
   tries the backup if needed. Quitting discards changes made since the last sleep.
   Rent of $300 is due every 30 days starting on Day 30. Watch the deadline on unpaid bills.
   Pay at the board, or the game retries payment on the next day change.

## Shopping, jobs and rent

The shop counter across from the ground-floor noticeboard works with E even when Nadia
is away. Look down at the register or ask Nadia. Other Goods lists limited stock, refreshed
daily. Food and water never sell out. The apartment fridge still offers one-unit purchases.
For bulk orders, delivery, returns and non-food items use the ground floor.

1. Select an item and adjust quantity from 1 to 5. Carry Now checks pocket space before
   charging. Mailbox reserves a parcel for 60 world seconds, including time spent asleep.
   Use Cancel or E before confirming to leave the order unpaid. Each order has its own receipt.
2. Watch for the delivery notice. The brass mailbox bank is on the wall between the board
   and the street door. Select a receipt and Collect. The post holds eight pending parcels.
   Uncollected parcels stay there across sleep and reload. Free up space or request a refund.
   Pockets hold 24 units including non-food goods. The fridge holds 36 food and drink units.
3. Open Receipts at the shop to return unused items. Refunds include matching stock in the
   fridge and cancel pending parcels. Confirm the amount. Partial use of a bulk purchase
   reduces its refund. An opened six-dose box is no longer returnable. The computer ledger
   records income, purchases, collections, refunds and rent.
4. I opens Pockets. Other Goods shows consumables and stored supplies. The fictional pill
   replenishes comfort up to 25, with ten active minutes between uses. Cigarettes pause
   passive needs-related sanity drain for one active minute. After ten in a week each
   extra use costs three sanity. Offer gifts in conversation. Buy $8 pet food for the ribbon snake.
5. The noticeboard has three jobs. Take one at a time. Check I for your current objective.
   Use E at each target. Unfinished progress survives sleep. Use Drop Job on the board to
   give up an assignment. The next day resets completed jobs. Each pays once per day,
   adds eight trust with the client and the manager and adds no suspicion.
   - Cleaning pays $16. Take the mop next to the board. Look down at three marked spills
     between the stair end and the street door. Clean them in any order.
   - The parcel run pays $20. Visit the mailboxes first and take the job parcel to the
     shelf opposite the dice room on Floor 2. Personal mail stays separate.
   - The call box pays $12. Find it opposite Tarot on Floor 4. Press the colored buttons
     in the written order. Mistakes reset the sequence without charging money.
6. Read Rent at the board or mailboxes. The game reminds you on Days 23 and 29, then
   every 30 days. It collects $300 at the start of Day 30 and every 30 days thereafter.
   When short, earn the difference and use Pay, or let the next rollover retry payment.
   Without friendly standing, Day 30 is your final warning and Day 31 is the deadline.
   With Friendly trust, the first shortfall adds two days, moving the deadline to Day 33.
   The warning states the deadline. Sleep can cross it. Eviction ends the tenancy and
   offers a fresh run or quit. It does not replace your previous sleep checkpoint.

### Economy checks

The Edit Mode suite includes a 60-day simulation with eight active minutes and four
minutes of sleep each day. It uses both starter supplies, buys healthy meals and water at
35 or lower, and completes cleaning and delivery daily without Night Windows or sprinting.
The expected balances after the day's food and work are $306 on Day 7, $446 on Day 30 and
$722 on Day 60. Both rents are paid. This models affordability, not real travel or player speed.
Completion screens show actual elapsed active seconds for timing each route.

In Play Mode, verify both directions on every staircase, door clearance, shop and mail
at different times, a full backpack at collection, a partial refund, and a save halfway
through a job. Compare the receipt list and balances after Continue. Test the final
warning with insufficient funds and again after four completed jobs. The old SampleScene
does not use the building, jobs or rental screens.

### Survival

The HUD warns at 35. Below 10, hunger costs 0.5 sanity and thirst costs 1 sanity per active
minute. Sprinting lasts 14 seconds from full stamina. Each two seconds spent sprinting costs
1 extra thirst. Exhaustion costs 5 more and locks sprint for 20 seconds while stamina recovers.
A healthy meal costs $8 and restores 35 hunger and 5 comfort. Comfort caps at 25 and fades
by 1 per active minute. Water costs $4 and restores up to 100 thirst. A $5 cheap meal restores
50 hunger. The fifth in a row costs 2 sanity, then each additional one costs 1. A healthy meal
resets the streak. A day without contact costs 3 social points. Parcel work counts as contact.
The HUD warns on day eight below 30 social. After ten such days, isolation costs 3 sanity per
day until social exceeds 50.

## Disturbances and accessibility

In Gameplay, each completed minute of active play gets one roll. Menus and skipped sleep
time never roll. Effective sanity includes comfort, calm, fright and The Devil. The odds
at or above 80, 60, 40, 20 and 0 are 0%, 1%, 3%, 6% and 10% respectively. Day 1 has
only ambient events. In Basic, major events start at least 120 active seconds apart with
a limit of two starts per day. Events never overlap. Sleep ends a disturbance before saving.

Use Esc > Encounters for captions, reduced effects and standard, double or unlimited time.
At the warning you can step away safely. The journal and I > Status & Cards always show
real values. Reduced effects hides misleading readings, duplicate totals and extra warping.
High-threat challenges explicitly warn of run loss before you enter. They leave the previous
sleep checkpoint available. An ordinary failure costs at most temporary sanity.

- **A Second Key** compares two illustrations of the apartment. Mark three changed objects,
  then take the door whose seal matches the real room. This puzzle has no deadline.
- **Afterimage** gives 25 seconds to match three signs from left to right with clicks or
  A, S and D. Esc holds the timer. Continue, switch to untimed or wake up safely.
- **Gamma** changes shop prices by 5–15% for one active minute. Prices round up per unit.
  Trust the confirmation, ledger and real receipt. Night Windows shows any extra rejection
  risk. Darius refunds an interrupted game before rolling.
- **HoleCake** borrows a neighbour's voice. Compare the claim with a known fact or leave.
  Shouting can cost five social points if overheard. A phantom never contributes evidence.
- **TheCook** reduces restoration for one active minute. The thirst reading can become
  uncertain once per day. Check the serving preview. A damaged order offers a free
  replacement at the mailboxes or a refund for what you paid.
- **TheShadow** waits near the bed for up to two active minutes. Approach the figure,
  wait it out or check the record. A dream warning at bedtime lets you stay awake.
- **Mummy** patrols the apartment hall. Hold Ctrl to keep quiet and stay out of sight.
  Reach the lit refuge at the hall window or leave through the front door within 40 seconds.
  First contact costs up to ten temporary sanity and gives five seconds of grace. You can
  also leave the patrol from Status & Cards.

Use **Check the Record** in Status & Cards to dismiss Gamma, TheCook or TheShadow early.
Judgment is a timed card effect. It occupies the single modifier slot for its full term.

## Iris and Darius

**Iris, Floor 4, 04–12.** Choose a neighbour in case The Hermit turns up, then pay $100
in game cash for a single daily reading. Iris deals three different cards from a deck of
15, excluding conflicts and active cards. The Fool and The Star show any replacements
before the effects begin. Accepting or leaving the spread applies the cards once.
Check Status & Cards for the current effects and the Card Album for previous discoveries.
Timed cards count down at day changes. The Hanged Man's calm fades by one point per
active minute. The Sun can hint at a red scarf. It cannot confirm evidence or invent an agent.

**Darius, Floor 2, 03–11.** Choose a stake between $5 and $1,000. Higher die wins.
A tie returns the stake. Gross wins and losses have separate $1,000 daily limits.
The maximum stake also respects cash on hand and the space left under both limits.
Bad luck affects The Star's rescue chance. It never changes the faces on the dice.

## Specialty shop and pet care

At mastery 80, press E at the laptop and choose **Specialty Shop**. Check each offer for
price, delivery and risk. The privacy service starts immediately. Collect other purchases
at the Floor 1 mailboxes after 60 world seconds. Refunds leave the recorded suspicion in place.

| Item | Cost | Effect |
| --- | ---: | --- |
| Privacy service | $120 | Seven days of half attempt risk and double recovery on days off. Adds 5 suspicion. |
| Silver cross | $180 | One charge. Adds 5 suspicion. Equip it at home using I > Gear & Pet. |
| Ribbon snake | $160 | Collection installs a tank in the bedroom. |
| Cinder bead | $90 | Single use. Up to 15 comfort for 10 thirst. |
| Hollow coin | $140 | Single use. Up to 8 base sanity for 15 hunger. |

Press E at the tank or use **Gear & Pet** at home. Feed once per day for up to 2 base
sanity and 3 comfort. The tank, care date and ward state belong to this tenancy.
A ward breaks only when a high-threat dream or patrol failure would end the run.
Ordinary failures, safe exits, arrest, eviction and story endings leave the charge alone.
Every challenge still has a safe response without a ward.

## Finishing and reviewing a run

- Use the Floor 1 street door. Leave with the signed record after solving the case,
  take the bus from Day 30 with rent paid, or meet the man by the lift. The conversation
  with Him is optional. Leave at any time or take the lamp to unlock another ending.
- At Day 100, finish or continue in Endurance. Continuing keeps the same run and score.
- Choose **Esc > Run & Collection** to preview a score or confirm End Run. Review your
  outcome, evidence, choices, achievements and point breakdown. The landing lets you
  inspect rewards, adjust settings, load your checkpoint or confirm New Run.
- A new run starts at the bed with a fresh seed. Toggle Loop Details to disable the
  familiar welcome line. This setting has no effect on the case, clock, meters or odds.

The score starts at 1,000. Score Details lists every adjustment, the raw sum and the
result capped at 500–1,500. Only the better cash bonus applies. Arrest and fatal encounter
deductions are mutually exclusive. Seven consecutive calendar days with cheap food cost
25 points. A day without cheap food breaks the sequence. Earlier saves lack complete
history. Their score sheets flag this and omit unverifiable full-run food and meter bonuses.

## Collection and reward rules

Reach Day 7 or solve the pass mystery, then finish the run to earn one box. Replaying a
sleep checkpoint cannot grant a second box for that run. Early failure or reset alone
earns nothing. Achievements unlock their own pieces for specific milestones.

| Final score | Box | Common | Rare | Epic | Legendary |
| --- | --- | ---: | ---: | ---: | ---: |
| 500–749 | Common | 50% | 35% | 15% | 0% |
| 750–999 | Uncommon | 45% | 35% | 20% | 0% |
| 1,000–1,249 | Rare | 40% | 40% | 19% | 1% |
| 1,250–1,499 | Very Rare | 30% | 40% | 25% | 5% |
| 1,500 | Epic (SSS) | 20% | 30% | 40% | 10% |

The Rare row assigns the draft's five missing percentage points to Rare items.
A box draws an unowned piece within its rarity. If the set is complete, it grants a
stamp. Trade three stamps for any missing box item. The 16 box pieces and 12 achievement
pieces are cosmetic. Inspect them, move them among three framed bedroom displays, remove
one or restore the empty wall. Right-click to replay an inspection or listen to the phone.
Reduced Effects disables the inspection movement.

The collection, last review, completed run IDs, unclaimed boxes and wall arrangement live
in `collection.xml` with a backup beside the bed save. Sleeping and restoring checkpoints
leave the collection intact. If a save error appears, use Retry in Collection.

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
Player Sounds on the player controls step volume. For the fridge or any home door, adjust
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
only the calendar. Choose Run.Roles, Run.Events, Run.Work, Run.Chance or Run.Cosmetics for random draws so changes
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
10. In Gameplay, play Night Windows. In editor and development builds use Test Match or
    Test Miss before Submit to check rewards and failure. Start another attempt and leave.
    Confirm the risk remains and that a day without attempts lowers it.
11. Open a door, switch off a light, eat a meal and store water. Sleep into Day 2, note
    your balances, change a few things and use Continue. Confirm that the room and
    supplies match the checkpoint, including the absence of collected counter items.
12. In the editor or a development build, use F1 > Encounter Tests. Set base sanity to 15
    and trigger each encounter. Previews bypass the day and cooldown checks and affect
    the current run. Check the safe exits, both patrol escapes and a paused dream.
13. Try a high-threat dream with a sleep checkpoint. Verify that losing offers a reload.
    Check reduced effects against TheCook and compare the journal with the optional HUD.
14. Visit both tables during their shifts. Close a reading with E and check the album and
    ledger. Compare the stake and balance after a tie. Sleep, reload and verify that
    unexpired cards, the remaining daily limits and the latest reading survive.
15. Use F1 > Progression in the editor or development build. Give yourself mastery and
    funds, buy a cross and the snake, advance the world clock one minute and collect both.
    Buy feed, go home, equip the cross and try feeding twice on the same day.
16. Use the high-threat ward test. Fail the dream and check the spent charge, then try
    an unprotected high-threat failure. Check the summons, cancel a risky action and verify
    that a confirmed second risk leads to arrest. Try the Day 30 and Day 100 shortcuts.
17. Use an ordinary run to test rewards. Time skips from F1, meter refills, forced board
    results and progression or encounter tests disable rewards for that run. Opening F1,
    previewing thirst or changing HUD visibility is safe. Check a box, move a display,
    reload the old checkpoint and verify the same run cannot claim twice.
