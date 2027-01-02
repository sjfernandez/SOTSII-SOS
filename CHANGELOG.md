# Changelog

The main changes in each version, newest first. The [release pages](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/releases), from beta3 on, say what was tested and what wasn't.

## Unreleased

**New**
- Hover over a gray mission in a system's menu to see why you can't pick it. If your fleets are out of range, it says which one gets closest, how far away the system is and how far that fleet can go.
- The mission window says how many of your fleets can't go. Hover over the line to see which ones and why.

**Fixed**
- Starting a war no longer replaces the other empire's opinion of you with your opinion of them. That happened with a surprise attack, and each time you attacked a fleet you reacted to.
- When you put a Loa fleet together, removing one of several carriers leaves the battle riders on the others alone. It could empty another carrier's wing, so the rider count was wrong and you could add more than there was room for.
- If you start a colonize, evacuate, support or invade mission from a fleet's menu and pick another system, the window now picks a planet there. It used to keep the planet from the last system, so your fleet could fly to one system and settle a planet in another.
- In the same kind of window, you can still pick another system after you choose a new base. The window used to lock onto the system you were on until you closed it.
- Whether a fleet between stars can take a new mission now depends on how far it has to go: to the end of the leg it's on, then to the target. The game used to measure from the middle of the map, so a fleet on its way home could be refused a system nearby, or offered one that was too far.
- If you tell a fleet that's away from its base to support a colony there, it now flies home first. It used to stay where it was, and either help from there or do nothing.
- If you call off a deep space construction mission halfway, or the fleet you're chasing is destroyed, your fleet flies home from where it is. It could jump to the middle of the map.
- If you cancel a Loa accelerator mission on the turn you give it, the fleet stays where it is, or goes home if it's away from its base. It used to fly the route anyway.
- The list of a Loa fleet's ships is closer to what you'll get for your cubes. Battle riders are red if there aren't enough for their carrier, and don't use up cubes. If there aren't enough for the command ship, everything is red, because the fleet can't be built.
- The game doesn't crash anymore when you move the trade slider with the star map's Trade view on. The slider also keeps its notch as the colony grows, like it does in the normal view.
- If you move a colony's trade slider in the system view, it stays where you put it. If you'd set it on a notch before, the next turn used to move it back there.
- The evacuate and Loa accelerator windows don't offer a new base anymore. They said the fleet would move there after the mission, but it kept its old base.
- If you founded 2 colonies in one turn, clicking "hardened structures" in the second colony's window crashed the game. Fixed.
- The new colony window remembers which notch you put the trade slider on, like the star map does.
- If you patrol a fleet's own base, the window doesn't offer a new base anymore. A fleet at home never runs out of supplies, so the patrol didn't end and it never moved.
- If you pick another fleet while choosing a new base, the Confirm button works again and the mission time is right.
- If you choose a new base for a mission and open the base picker again, it keeps your choice. It used to switch to the mission's own system. You can click that system in the picker now if you want it.
- If you clear a new colony's name and press Enter, closing the warning no longer opens the turn's next window on top of the one you're using. The blank name isn't saved anymore either.
- The new station window had the same problem with a blank name, and that's fixed too. Closing the colony traps window no longer opens the turn's next window on top of the survey report.
- A new station keeps the name shown in its window, like "Naval Station". If you pressed OK without typing, it used to get its planet's name instead. Stations you already have keep their names.
- The game no longer crashes if the last news of the turn is about a self-sufficient colony whose fleet is gone.
- News about a station or treaty that's already gone no longer holds up the turn's next window.
- The game no longer crashes when news comes up about a star, colony or treaty that's already gone, like a survey report for a star that was destroyed the same turn.
- A battle report no longer crashes the game if the battle's star was destroyed later the same turn.
- The screen before a loaded game shows your empire's current systems, technologies and savings. It used to show the starting numbers of a new game.
- Enter works in the name boxes for a new ship design and a build order.
- The survey window doesn't show the "System Map" list anymore. It only ever had that one choice.
- Hotkeys work again after you name a ship design or a build order, or set the size of a Loa cube. They stayed dead until you left the screen.
- Letters you type after you close a build order's window don't change the ship's name anymore.
- The treaty window doesn't crash anymore if you type a limit, pick an armistice and type again.
- A number you type for a treaty can't end up as the amount of a gift or a penalty anymore.
- The download spells its folder names the way the game does. On Linux the old spelling made a second set of folders, so the game kept using some of its own screens and pictures instead of ours. If you've installed an earlier version on Linux, delete the extra folders first: `UI` in `assets/base` and `assets/eof`, `dreadnought` and `modules` in `assets/base/factions/hiver/models`, and `modules` in `assets/base/factions/tarkas/models`. Keep the ones spelled `ui`, `Dreadnought` and `Modules`. Windows isn't affected.

**Under the hood**
- The download has this one changelog. It replaces the separate patch notes for every version.

## v2.0.0-beta14 (2026-12-31)

**Fixed**
- The game doesn't crash anymore when a ship dies inside a Suul'ka's teleport bubble.
- When you sign a new relationship, an AI empire keeps its own opinion of you, and any goodwill your gift bought. Signing used to swap that for your opinion of them, which could go either way. Treaties that ended a war already kept it, unless the AI peace rule was set to No.
- AI ships use more of their psionic powers. Reflector, Invisibility, False Friend, Inspiration, Reveal, Block, Mirage and Wildfire never went off when the AI picked them. This makes AI Suul'ka tougher, and any AI ship with psionic modules.
- Destroying a fake ship made by Mirage or False Friend no longer changes what other empires think of you.
- A battle no longer replaces an empire's opinion of you with your opinion of them. The same goes for a broken treaty that lowers your relationship or starts a war.
- A fleet that takes on a new base after a mission can be ready for orders up to 2 turns sooner. It used to sit at its new base with nothing left to do. This helps AI fleets too.
- The news about recycled ships names the system when you recycle a whole fleet. It used to say "Ships have been recycled in ."
- The game doesn't crash anymore when a Loa fleet doesn't have enough battle riders of one design to fill a wing. That could happen when you picked the fleet's composition, or when it ran out of cubes partway through a wing.

**Looks**
- The mission screens have slate frames like the other main screens. They were orange and brown. The titles and list headings are still orange.
- So does the window where you react to a fleet. Its frame was bright blue and brown.

## v2.0.0-beta13 (2026-12-31)

**Fixed**
- Firing Tempest Arrays at a Suul'ka doesn't crash the game anymore when its reflect shield is up.

## v2.0.0-beta12 (2026-12-31)

**New**
- The diplomacy screen has a list of the empires you've met. Pick one to see its status, actions, history and espionage side by side. They used to be behind small arrows on each card that were easy to miss.
- The diplomacy cards and their windows have the same slate look as the other screens. Each empire's color is a stripe along the top and a frame around its portrait, so you can tell two empires of the same race apart.
- The window for offering a new relationship tells you when an AI empire is unlikely to agree. It means the chance is under 25% as things stand.

**Fixed**
- The diplomacy cards show how many points you can really spend on an empire, like "RDP 0 (140 to spend)". They only counted the points for that race and left out your general points, which are worth half.
- The crossed rifles that mark an empire that hates you now show in the Declare War, Surprise Attack and Lobby windows too.
- Declaring war, lobbying, requests and demands check the points you have for the empire you're dealing with. They used to check your points for your own race, so you could be stopped from using points you had, or go below zero by using ones you didn't. AI empires had the same mistake when declaring war or lobbying.
- The weapon list for limitation treaties shows proper names in alphabetical order. It used to show file names like Bal_APHvy_Driver, and it listed ammunition and monster weapons no empire can use.
- An AI empire only takes the money you offer with a treaty if it says yes. It used to take it first and keep it even if it said no.
- Gifts and fines in a treaty can't be negative anymore. An AI could say yes to one and pay you.
- You can't offer more money with treaties than you have. That counts your other offers that are still waiting for an answer.
- A treaty can't last a negative number of turns. That earned you diplomacy points, even if the other side said no. The cost on the Done button now changes with the length.
- Changing the type of treaty keeps the length and the gift you added. The gift used to stay on the list without being sent.
- Gifts and fines of 10,000,000 or more show the full number in all the treaty windows. It used to say 1E+07. Long penalty names aren't cut off anymore either.
- Long names fit in the treaty windows. Some limits, weapons and technologies were cut off in their lists, and so was the message about a broken treaty.
- Opening a gift or a fine to edit it keeps its amount. It used to go back to 50,000.
- The note that says an empire is unlikely to agree now takes your gift into account.
- AI empires turn down a limitation treaty if they already break the limit or can't afford the fine. They used to toss a coin without looking, so you could ask for a tiny fleet with a huge fine and collect the money next turn.
- Trade treaties with a length of 0 turns work. The window starts at 0, which means it never runs out, but trade never happened under one. Treaties like that in your old saves start working too.
- The treaty window warns you if you'd break a limitation treaty right away. You have to keep to the limit as well.
- You can scroll the long lists in the treaty window. They ran off the bottom of the screen, so you couldn't pick most weapons or technologies. Technologies are in alphabetical order too.
- Weapon limitation treaties work. They never caught anyone before. Now an empire breaks one if any ship in its fleets carries the weapon. Reserve ships, defense ships and Suul'ka don't count, and drones, boarding pods, shuttles and bio missiles are off the list. The treaty window tells you how many of your own ships have it, and an AI that signs stops designing ships with it. Weapon treaties signed before this version run out without being checked.

## v2.0.0-beta11 (2026-12-29)

**3D picture**

You'll see these most on ships up close in a battle. Each has an off switch in `bin\x86\uiscale.ini`.
- Edges are smoother, thin lines don't break up, and the rest of the picture isn't blurred. This needs Antialiasing (FXAA) ticked in the launcher.
- Corners and gaps on ships darken smoothly. The original drew near-black lines beside edges and stripes across flat hulls. This needs Ambient Occlusion ticked in the launcher.
- The shadows ships cast have soft edges. Thin ones used to come out as zigzags.
- Bright fins and engine flames keep their color. They used to turn into flat yellow and white, with a glow that was mostly red.

## v2.0.0-beta10 (2026-12-28)

**New**
- Game setup has a Game Rules button, where you can turn off the rule that lets AI empires make peace. It starts on Yes. With No, they weigh peace the way the original game did. The choice is saved with the game, and older saves count as Yes.

**Fixed**
- The turn no longer crashes when the Assimilation Plague takes over a colony that has no civilians yet.
- A plague on a race that's immune to it now ends on the next turn. It used to stay forever and stop the colony growing.
- The Xombie Plague no longer adds people to a colony once almost everyone is infected.
- Beast, Assimilation and Xombie plagues no longer wipe out a planet's infrastructure in one go. The damage now grows with the number of people infected, and the message tells you how much was destroyed.
- The Nano Plague wears infrastructure down instead of wiping it out on the first turn. It takes 1% the first turn, 2% the next, then 3%, until it burns out. The game now tells you how much it destroyed.
- An evacuation fleet based at a naval station with no colony in the system now takes people on to your nearest other colony, then returns to base. They used to vanish at the station.
- Evacuated people survive a retreat. If ships with people on board get away from a battle, they still bring them home. They used to vanish. If you lose transports, you only lose the people who don't fit on the ones that are left.
- A fleet that loses its home system moves to the nearest colony if there's room for it, and that's its new home. It used to be disbanded even when there was plenty of room.
- Recalling an evacuation fleet with people on board brings them home. They used to vanish. The fleet can't take a new mission until it has dropped them off.
- Evacuated people keep their species. They used to turn into whatever species lived at the destination. A fleet already carrying people in an older save finishes that trip the old way.
- Von Neumann collectors no longer count each haul twice.
- Free research from salvaged enemy weapons now stops at half the tech's cost, as intended. Before, it could pay for the whole tech.
- The battle windows now show a picture for a group of allies or enemies. The box used to be empty.
- Trade station warehouses no longer sell the same goods over and over. After a turn with goods left over, they could sell them again every turn for free. Now they keep for one extra turn, as the game says, even if you save and load. Goods that didn't fit on your freighters can be stored too.
- Loa now get their double research speed on asteroid monitor projects. Before, the project used up twice the budget too, so the bonus did nothing at 100% and could take another project's share.
- Special and salvage projects now get the share you set. Before, with two at 50% each, the second only got 25%, and the rest went back to normal research.
- Interdict missions now stop trade. Before, they did nothing to it. While your fleet is in the system, the trade station of an empire you're at war with can't export. AI empires don't use this mission, but they may send a fleet to break a blockade.
- Catching a fleet you were chasing started a war with every empire that had a colony, station or fleet in that system. Now it's only with the owner of the fleet you caught.
- Catching a fleet of an empire you were already at war with counted as declaring war again. That nudged your government each time, and set how much the two of you like each other to 500 out of 2,000, even if they hated you.
- Gifts of money or research to an AI empire counted twice toward how much it likes you. A gift of 1,000,000 added 120 in our test and now adds 70.

## v2.0.0-beta9 (2026-12-27)

**Speed**
- Late-game turns are about 10% faster. Three turns from a turn 200 save took 34 seconds instead of 37.
- Single player games no longer keep the change log that only multiplayer reads. A turn 200 save is about 2.4 MB smaller.

**Star map**
- New sky with a big turquoise nebula, a red cloud on the far side, and stars and tiny galaxies that turn redder the further away they are. Battle skies haven't changed.
- Node lines and Zuul tunnels go behind system names, badges and station icons, like fleet paths do. They still cross the homeworld star.
- The bright arcs on the left and right of the ring around systems you own are darker. The province capital icon matches.

**Battles between AI empires**

The game settles most of these with a quick calculation. It had mistakes that could hand the win to the wrong side:
- Damaged ships fought at full health, and came out of the battle repaired.
- Fleets could shoot at their own empire's gates and accelerators, and at empires they weren't at war with.
- A group of guns was multiplied by its size twice for missiles, torpedoes, point defense and bombing. For direct fire, only a ship's last group counted.
- Destroyed ships still bombed the planet.
- With several enemy fleets to choose from, the last one was never picked.
- If no colony was left in the system, every station there was destroyed, even a neutral empire's or the winner's own.
- Colonies nobody attacked still lost a turn of growth.

Direct fire is turned down to match, so about as many ships are lost as before: around 60% in 150 test pairings each from a turn 100 and a turn 200 save. Bombing is weaker.

**Fixed**
- The last trip of an evacuation dropped off a full load of people, even when fewer had boarded. People now go to the colony with the most room under its civilian population slider, too. A fleet already heading home in an older save still drops off a full load, once.
- If the evacuees' new home was a brand new colony with no civilians yet, everyone on board was lost.
- The game could crash when a counter-intel sting hit an empire that wasn't researching anything. The report also claimed their project was set back, and now says there wasn't one.
- Opening or closing a system, intel missions and battles in deep space showed raw text names like `*@GA_INTEL`. So did the Head Hunter admiral trait.
- The Combat Manager button is turned off in multiplayer, but stayed on when the host started from a saved game. Not tested in a multiplayer game.
- Trading with an AI empire roughly tripled how much it liked you every turn, so hatred turned to love in 2 turns. It now gains 5 points a turn on a scale of 2,000, plus the usual diplomacy bonuses.
- AI empires can agree to end a war. Before, declaring war took the victim's liking to zero, and their chance of accepting peace was multiplied by it. From turn 10 of a war they now weigh how long it has lasted, who's stronger, how many other wars they have and how much they like you. Each race still answers in its own way: Liir-Zuul are the easiest to talk to and Zuul hardly listen.
- The treaty window shows what each relationship costs, cheapest first, and starts on the cheapest. Neutral ends a war for 100 points, where Cease Fire costs 250. It also says how many points you can spend on that empire, and warns you when a war is too new for an AI to agree to end it.
- An AI empire that's losing or tired of a long war can offer you or another empire a truce, at most once every 10 turns.
- After a peace, an AI won't declare war again for at least 10 turns, and during those turns it refuses to surrender or hand over worlds or slaves. AI invasion fleets that are already on their way no longer attack an empire they've just made peace with, unless another of their enemies has a colony in that system. When a war ends, your own fleets call off any chase or invasion against that empire and go home. They used to carry on and start the war again, and an invasion counted as a betrayal. You can still attack during a peace by sending a fleet after it's signed.
- A fleet recalled halfway through a chase goes home from where it is. It used to fly on to the old meeting point first, and could then start its trip home from the wrong place on the map.
- One of the ways an AI empire picks a war was backwards: the more it liked you, the likelier it was to attack. At neutral the chance was 91% a turn, and it's now 9%. At 1,100 out of 2,000 or more it's zero. It mostly affected players using Hiver gates or Loa accelerators.
- A limit treaty could crash the game: when the window for a ban on one technology opened, or at the end of the turn if you sent a limit without picking what it covers. Done now stays off until you've picked.
- Demanding a system or a province also took the colonies a third empire had there.
- Treaty penalties: a diplomacy point fine now goes to the other side, losing trade works whichever side proposed the trade treaty, and a ban on a branch of research now binds the side that proposed it too.
- The windows and messages for limit treaties showed numbers instead of names, and could name the wrong empire.
- The bars on fleets and station lists were brighter than the ones on planets.

## v2.0.0-beta8 (2026-12-27)

The project's new name is Save Our SOTS2 Extended. It's the same mod, and the old GitHub links still work.

**Speed**
- Late-game turns are about 3 times faster again. A turn 200 save went from 36 seconds a turn to 12. It was 133 in beta4.
- Saves are a bit bigger in return, by about 3.5 MB at turn 200.

**New**
- The game suggests an unused name when you start a new single player game, and warns you before you reuse one, so its autosaves don't replace your last game's by accident.
- The Fleet Maintenance list on the build screen has a Stations line.

**Star map**
- New rings around systems you own, lighter and partly see-through.
- Redrawn province capital and homeworld icons.
- Sharper name plates and station icons.
- Free station slots show a broken ring with a plus sign.
- Fleet paths go behind names, icons and suns.
- New background with sharper stars, dark gas clouds and a Hubble photo of a galaxy.

**Fixed**
- Mission lists covered the title and the admiral on screens narrower than about 1840 pixels.
- "Due Next Turn" on the empire screen was cut off on short screens.
- The picture was blurry with Windows display scaling above 100%. `SharpScaling=0` in `uiscale.ini` goes back to the old way.
- Population damage on the weapon panel could lose its first digit.
- The battle report showed infrastructure as a long decimal.

## v2.0.0-beta7 (2026-12-26)

**Fixed**
- The game could freeze on the star map after a Suul'ka battle that ended with a teleport bubble up.
- A dead Suul'ka could hold on to its power and start new ones. Any ship's psionics now end when it dies.

## v2.0.0-beta6 (2026-12-26)

**Mission screens**
- The scrolling details box is now up to 3 short lists. Hover over a line to see what it means.
- The title says when the fleet arrives.
- Colonize shows when the planet will be fully developed, and Evacuate shows how long it'll take.
- The up and down arrows next to a ship work. They order extra ships for the mission, and you can see or cancel them in the build queue.
- Ships ordered by a mission cost the same production as ships from the build screen.

**Fixed**
- Evacuations lost the people they picked up and stopped after 1 trip.
- Loa fleets couldn't evacuate.
- Turns left on the star map now counts the wait for new ships, station building and supply trips.
- Fleets on their way home could show a negative number of turns left.
- Cut-off text on the diplomacy, build and station upgrade screens.
- "Nutrino", and lines like "1 Provinces".

**Looks**
- Calmer sliders in the options, game setup, lobby, salvage and special project screens.
- Slate boxes on game setup instead of red ones.
- Calmer supply, energy and crew bars on the ship design screen. The supply bar isn't covered up anymore.
- Readable greyed-out buttons and solid tooltips.
- SotSpedia's bright green is gone.

## v2.0.0-beta5 (2026-12-25)

**Speed**
- Late-game turns are about 3 times faster. The AI no longer simulates up to 500 turns of colony growth and throws the answer away.
- Faster route planning, with the same routes.

**Fixed**
- AI fleets showed internal names like DEFAULT_INVASION. Older saves get fixed when you load them.

## v2.0.0-beta4 (2026-12-24)

**New**
- The interface scales up on screens taller than 1080 pixels. Change the size in `bin\x86\uiscale.ini`.
- A dial for battle speed, with pause, under the battle clock.
- "Battle at" and the system's name in the bottom right of a battle.
- The Summary box is back on the empire screen.

**Looks**
- Softer colors on the research, empire and ship design screens.
- Quieter planet and colony bars.

## v2.0.0-beta3 (2026-12-22)

**New**
- An optional patch that lets the game use up to 4 GB of memory on 64-bit Windows, so long games are less likely to run out. It comes with an undo script.

**Looks**
- Dark slate panels, buttons and windows instead of bright teal and blue.
- Softer empire colors.
- Dimmer suns, nebulae and background stars on the star map.
- The selection ring is dimmer and stays sharp when you zoom out.
- The budget pie matches the slider next to it.

**Fixed**
- The "Equilibrium:" label in the Population Manager.
- The "Speed:" label in the Fleet Summary.

## v2.0.0-beta2 (2026-12-21)

**Fixed**
- Saves kept growing in long games. Old battle records and retired AI ship designs are now cleaned out.
- The game crashed if a fleet, design or empire had a `"` in its name.

## v2.0.0-beta1 (2026-12-21)

**Fixed**
- The game crashed entering combat if an autosave file was damaged. A failed save now leaves your last one alone.
- AI players made identical choices because they shared the same random numbers.
- The Von Neumann encounter could crash the game. Based on a partial fix by Saskia.
- Tarka admirals had no voice lines (Saskia).
- The station upgrade message had no sound (Saskia).

**Under the hood**
- Compiler warnings cleaned up (Rawrafox).

## v2.0.0-beta0 (2019-11-20)

zerk-js's version, which this mod started from. It builds on Rossinna's updates and WILLDIEH's original SOS.

## Rossinna's updates (April to November 2019)

- Merged SOS with PH's version, without PH's economy, tech and weapon changes.
- Turned AI trade back on.
- AI empires research shields, riders and cybernetics on purpose, use strike and invasion fleets more, and can attack several planets at once.
- Rebalanced burst ammo, burst torpedoes, the Ripper and the Blast Storm.
- Turned independent races off because of a random crash.

## The original SOS (March to April 2019)

WILLDIEH's patch, which started it all.

- AI players no longer share the same random numbers.
- Reworked how the AI handles budgets, trade, colonies, fleets, stations, research and ship design.
- Loa, Hiver, Morrigi and Zuul AI play more to their race's strengths.
- Finished counter-intelligence missions.
- Diplomacy: treaty answers are no longer a coin toss, lobbying shows your chance of success, and declaring war hurts relations.
- New events, like a gate being set up, and a warning when you end a turn with no research.
- Grappler modules for Zuul, Tarka and Hiver.
- Fixed missing sounds, icons and damage models.

WILLDIEH's [full notes](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/blob/v2.0.0-beta14/docs/patch-notes/SOS%20Patch%20Release%20Notes.txt) and [Rossinna's](https://github.com/sjfernandez/Save-Our-SOTS2-Extended/blob/v2.0.0-beta14/docs/patch-notes/RSlog.txt) are still on GitHub.

## Thanks

- WILLDIEH for SOS, Rossinna for keeping it alive, and zerk-js for beta0.
- NGC 1300 photo by NASA, ESA and The Hubble Heritage Team (STScI/AURA).
- SMAA is by Jorge Jimenez, Jose I. Echevarria, Belen Masia, Fernando Navarro and Diego Gutierrez.
