# Infinite Store: Game Rules

This guide explains how a game of **Infinite Store** plays: the world, the goal, the threats and how you lose. For player and employee animations, see the [animation guide](animations.md).

> **Status:** draft. Each rule is marked **Decided** (agreed for the MVP) or **Proposed** (a suggestion that still needs sign-off). **Later** marks ideas kept out of the MVP. Change a rule's tag once it is agreed.

## 1. Premise

You wake up inside a furniture store just as it closes. The lights are still on, but each time the hunt gets harder another bank of them shuts off, until only a few emergency lights are left. The showrooms repeat forever in every direction. There is no way out. The store's faceless employees are still on shift, and they are hunting you. **Keep running and stay alive as long as you can.**

## 2. The world

| Rule | Status |
| --- | --- |
| The store is **always closed**. There is no day cycle and no open hours. | Decided |
| The store is one endless open floor, divided into a grid of showrooms. Each grid cell is **12 m × 12 m** and holds one showroom. | Decided |
| There are three showroom types: **living room**, **bedroom** and **kitchen**. | Decided |
| Showrooms have **no walls and no doors** around them. You can walk from any showroom into its neighbor in any direction. (Short decorative wall panels can stand inside a showroom; see below.) | Decided |
| **Fog** hides everything past a short distance. You only ever see the showrooms around you. | Decided |
| Each showroom's furniture is randomized: which pieces appear, where they stand and what color they are. | Decided |
| Showrooms load and unload out of sight, so you never see them appear or vanish. | Decided |
| The showrooms **within 2 cells of yours** are always loaded (a 5 × 5 block, at least 24 m in every direction). That is more than the employees' sight range (16 m at most) and the spawn distance (18 m at most), so an employee always has floor under it. | Decided |
| A showroom unloads once it is **more than 3 cells away**. The gap between the load and unload distances stops showrooms from reloading when you walk back and forth along an edge. | Decided |
| Each showroom is marked by its own floor material, a rug, its furniture grouping and the ceiling light fixtures above it. After lights out, most fixtures are dark. Only a few run on emergency power (see Lighting and fog). | Decided |
| Pillars and tall furniture (wardrobes, bookshelves, shelving) break up sightlines. An occasional **low partition** (about waist height) blocks an employee's view only while you crouch behind it. | Decided |
| About **one showroom in three** has a low partition, 2–3 m long. A showroom never has more than two, and a partition never blocks a walking lane. Partitions are spread out on purpose, so crouching behind one is a lucky escape, not a safe place to wait. | Decided |
| **Decorative wall panels** stand alone inside some showrooms, like display backdrops. They are short (one or two panels wide), never close off a showroom, never touch another panel to form a corner or dead end, and always leave room to walk around them. Like pillars, they block movement and line of sight. | Decided |
| **Exit signs** hang from the ceiling here and there and glow faintly. They only glow and don't cast real light, so they don't count toward the light limit. They are decoration only: they point nowhere, and following them never leads out. They are a false hope, since there is no exit. | Decided |
| Each run uses a **new random seed**. Within a run, a showroom you come back to looks the same as before. | Decided |
| Furniture is solid: it blocks your movement and the employees' line of sight. | Decided |
| Furniture is always placed with clear walking lanes, so you are never boxed in and employees can always path to you. | Decided |

### Lighting and fog

| Rule | Status |
| --- | --- |
| After lights out (see below), the main lights are off. A few ceiling lights run on emergency power: dim, and some of them flicker. | Decided |
| Only about one showroom in four has a lit emergency light. To keep the game fast in WebGL, at most 4 of them cast real light at once (the ones nearest you). The rest only glow. | Decided |
| **A soft light always surrounds you** and lights a small area around you. You can't turn it off, and you don't need a flashlight or batteries. | Decided |
| The light around you reaches about 6–8 m. Beyond it the fog is thick and dark, and you can make out shapes up to your current visible distance: 12 m at the start of a run, shrinking to 8 m (see the difficulty table). | Decided |

The game uses plain distance fog, not volumetric smoke, because volumetric effects are too expensive in WebGL.

### Lights out

| Rule | Status |
| --- | --- |
| **Every run starts with the store fully lit.** **Every ceiling fixture is on and works like an emergency light** (it glows, hums and lights the floor around it), the showrooms are bright and the fog is a pale haze, not darkness. The title screen shows the store lit too. | Decided |
| **The lights stay on for the whole first minute**, then one bank shuts off **each time the hunt gets harder**: at 1:00, 3:00, 5:00 and 8:00 (see the difficulty table), so there are **4 banks**. The last bank goes off at **8:00**. The store is never fully dark. **The final state is the current lighting, unchanged**: from 8:00 on, the ambient light, fog color, emergency lights and your own light are exactly what the game uses today. The main lights are off, about one showroom in four still has a lit emergency light (some flicker), and the soft light around you stays on. The main lights never come back. | Decided |
| Each fixture belongs to one bank, picked from the run's seed, so the banks are scattered across the store, not one area at a time. Each bank that goes off makes the whole store darker by one step. | Decided |
| Each bank shuts off with a loud **clunk**, like a breaker switching off somewhere in the store. The fixtures in that bank go dark at once, with no fade. | Decided |
| Lights out only turns off the main lights. The emergency lights are not in any bank: they stay on through the whole run, exactly as they work now, and after 8:00 they are the only fixtures still lit. | Decided |
| Lights out changes only how bright the store looks. Your visible distance and the employees' sight range stay exactly as the other rules set them. Main lights that are still on share the **4-light limit** with the emergency lights: the 4 nearest lit fixtures of either kind cast real light, and the rest only glow. Store-wide ambient light adds the rest of the brightness. | Decided |
| The lights-out timer follows your survival time, so it stops while the game is paused. | Decided |

Every step up in difficulty comes with a bank of lights going out, so you can see and hear the hunt getting harder. By 8:00, when the late game starts, the store is down to its emergency lights.

## 3. Your goal: run and survive

| Rule | Status |
| --- | --- |
| **There is no exit.** The store never ends, and you can't win by escaping it. | Decided |
| **Run from the store and stay alive.** The run ends only when you are caught. | Decided |
| **Your score is your survival time**, shown as a timer (for example 07:42). Nothing else counts toward it. The timer stops while the game is paused. | Decided |
| **The hunt gets harder over time:** more employees, faster employees, employees that see further, and thicker fog. | Decided |

### Difficulty over time

| Time survived | Employees in play | Employee chase speed | Your visible distance | Employee sight range | Status |
| --- | --- | --- | --- | --- | --- |
| 0:00–1:00 | 2 | 3.5 m/s | 12 m | 12 m | Decided |
| 1:00–3:00 | 4 | 4.0 m/s | 11 m | 13 m | Decided |
| 3:00–5:00 | 6 | 5.0 m/s | 10 m | 14 m | Decided |
| 5:00–8:00 | 8 | 5.5 m/s | 9 m | 15 m | Decided |
| 8:00 and later | One more every 30 s, up to 12 | 6.0 m/s | 8 m | 16 m | Decided |

For comparison, the player walks at 3 m/s, crouches at 1.5 m/s and sprints at 6 m/s. After 8 minutes the employees match your sprint, so you can no longer just outrun them. By then they can also see twice as far as you can.

**The late game is deliberately deadly.** After 8 minutes a chase can't really be escaped: an employee runs as fast as you sprint, so it reaches the corner you ducked behind before it has been out of sight for 3 seconds. From then on, survival depends on not being spotted at all. Most runs should end somewhere around 8–10 minutes, which makes every second past that a real achievement.

## 4. Employees (the enemy)

| Rule | Status |
| --- | --- |
| Employees are tall, faceless figures in store uniforms. | Decided (theme) |
| Employees are the **only threat**. The store itself doesn't move or change to catch you. | Decided |
| They are **always hostile**. They patrol the dark showrooms at a walk (**1.5 m/s**) looking for you. | Decided |
| They hunt by **sight** (a vision cone, blocked by pillars and furniture) and by **sound** (sprinting can be heard up to **15 m** away, walking up to **4 m**, and crouching up to **1.5 m**, so an employee only hears you crouch when it is almost on top of you). | Decided |
| At the start of a run, an employee can only see as far as the fog lets you see. If you can't see it, it can't see you. | Decided |
| **Employee sight grows over time.** As the fog thickens your view shrinks, but theirs keeps growing, so late in a run they can spot you before you see them. | Decided |
| Once an employee spots you, it chases you until it loses sight of you for **3 seconds**. While chasing, its vision cone widens from 120° to **160°**, so breaking line of sight around a pillar or tall furniture still works. It then searches where it last saw you for about **10 seconds** before it goes back to patrolling. During that search it ignores your footsteps and only spots you by sight, so it can't follow you by sound. | Decided |
| New employees keep spawning out in the fog, so staying in one place for long gets dangerous. | Decided |
| **The number of employees is capped** so the game doesn't lag. There are never more active employees than the cap (12 in the difficulty table), however long you survive. | Decided |
| Employees come from a **pool** that is created once when the run starts. Spawning reuses a pooled employee, and nothing is created or destroyed during play. | Decided |
| An employee that falls far behind you (more than **24 m** away, past both the fog and its own sight range) and isn't chasing you goes back to the pool. So does any employee standing in a showroom that unloads. It then respawns ahead of you in the fog. This keeps the pressure near you without adding employees. | Decided |
| Employees spawn about 2 m beyond **both** your current visible distance and their own sight range (see the difficulty table), so you never see one appear and it can't spot you the moment it spawns. The spawn distance grows with their sight: about 14 m at the start of a run and about 18 m after 8 minutes. | Decided |

**Model:** `asset/3d/ikea-employee.glb`, exported to Unity as `Assets/Models/Characters/Employee.fbx` (2.1 m tall). It is a rigged humanoid with no animations yet. It needs idle, patrol walk, notice, chase run, search and catch clips (see the [animation guide](animations.md)).

## 5. How you lose

| Rule | Status |
| --- | --- |
| **If an employee catches you, you die** and the run ends (game over). An employee catches you when it gets within **1.2 m** of you (arm's reach). It then lunges in to about 0.5 m, right in your face. | Decided |
| No health bar and no second chances: one catch means death. | Decided |
| The view stays first-person through the catch: the employee grabs you, the camera snaps to its blank face, then it cuts to black. There is no third-person shot of your body. | Decided |
| After the cut to black, the **death screen** fades in as a crumpled store receipt (see below). | Decided |
| Your best time is saved on your device (local storage, since there is no backend) and shown on the receipt. | Decided |

### Death screen

```text
      INFINITE STORE
   ──────────────────────
   TIME IN STORE    07:42
   BEST TIME        09:15
   ──────────────────────
   THANK YOU FOR SHOPPING
      PLEASE COME AGAIN

   [ Try again ]   [ Menu ]
```

| Rule | Status |
| --- | --- |
| **Time in store** is your survival time for this run, which is your score. | Decided |
| **Best time** is your longest survival time saved on this device. A new record is marked (for example "NEW BEST"). | Decided |
| **Try again** starts a new run straight away with a new seed. **Menu** returns to the main menu. | Decided |
| Extra flavor lines such as "Showrooms passed" or "Employees met" can be printed on the receipt later. They never count toward the score. | Later |

## 6. What you can do

You carry **no tools and no items**. All you can do is walk, sprint and crouch.

| Rule | Status |
| --- | --- |
| **No tools:** no flashlight, no weapons, no pickups. | Decided |
| **Stamina:** sprinting uses stamina. It refills whenever you are not sprinting: walking, crouching or standing still. If you stop sprinting before it runs out, you can sprint again right away with what is left. **If it runs out completely, you can't sprint again until the bar is full.** | Decided |
| **No hiding spots:** you can't get inside furniture. To lose an employee, break its line of sight behind pillars, furniture or wall panels, or crouch behind a low partition, and keep moving. | Decided |
| Your sprint is faster than an employee's chase (until late in a run, when they catch up; see the difficulty table), but it is loud and draws other employees toward you. Walking and crouching are quiet but slower than an employee. | Decided |
| A full stamina bar lasts about 8 seconds of sprinting and refills from empty in about 10 seconds. Running out therefore means about 10 seconds with no sprint, which is often deadly late in a run. | Decided |

**Model:** `asset/3d/player-one.glb`, exported to Unity as `Assets/Models/Characters/Player.fbx` (1.75 m tall). It is a rigged humanoid with no animations yet. The camera is first-person, so you mostly see this model in your shadow, in your legs when you look down and at the start of the death sequence.

## 7. Controls

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move | W A S D | Left stick |
| Look | Mouse | Right stick |
| Sprint | Left Shift | Left stick press |
| Crouch | C | B / Circle |
| Pause | Esc or P | Start |

Controls go through the Input System actions in `Assets/InputSystem_Actions.inputactions`, which now has exactly these actions and bindings.

- **Crouch is C, not Ctrl.** The game runs in a browser, and Ctrl+W (crouch while moving forward) would close the tab.
- **The game also pauses whenever the mouse is released.** In a browser, Esc first releases the locked mouse cursor and may never reach the game, so losing the mouse must pause the game too. P is a backup pause key.

## 8. Open questions

None right now.
