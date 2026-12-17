# Infinite Store: Animation Guide

This guide lists the animations the **player** and the **employees** need, how they switch between each other and how they connect to the [game rules](game-rules.md).

> **Status:** draft. **Required** clips are needed for the MVP, and **Later** clips are nice to have. Timings and parameter names are proposals until they are built.

## 1. Shared setup

| Item | Setting |
| --- | --- |
| Models | `Assets/Models/Characters/Player.fbx` (1.75 m) and `Employee.fbx` (2.1 m). Source: `asset/3d/player-one.glb` and `ikea-employee.glb`. |
| Rig | **Humanoid**, avatar built from each model. The editor script `Assets/Scripts/Editor/CharacterImportSettings.cs` sets this on import. |
| Bones | VRM-style names (`J_Bip_C_Hips`, `J_Bip_L_UpperArm` and so on). Check the avatar mapping in Rig → Configure after the first import. |
| Rest pose | A-pose. If Unity warns, use Configure → Pose → Enforce T-Pose. |
| Clip source | The models have no animations of their own. Any **humanoid** clips can be retargeted onto both, for example free humanoid animation libraries or clips made in Blender. The two characters can share clips. |
| Root motion | **Off.** Code moves the characters (the player controller and the employees' NavMeshAgent), and animations only play in place. |
| Files | Clips and Animator Controllers go in `Assets/Animations/Player/` and `Assets/Animations/Enemy/`. |

## 2. Player

The camera is first-person, so you rarely see your own body. The player model appears in:

- **your shadow** on the floor in your light
- **your legs and feet** when you look down
- **the start of the death sequence** when you are caught (your hands and body jerk in view, before the cut to black)

The camera itself never plays animation clips. Head bob and camera shake are done in code, so the view stays smooth and you can turn them off for motion sickness.

### Player clips

| Clip | When it plays | Speed it must match | Priority |
| --- | --- | --- | --- |
| `Idle` | Standing still | 0 m/s | Required |
| `Walk` | Moving without sprinting | 3 m/s | Required |
| `Sprint` | Holding sprint with stamina left | 6 m/s | Required |
| `CrouchIdle` | Crouched, not moving | 0 m/s | Required |
| `CrouchWalk` | Crouched and moving | 1.5 m/s | Required |
| `Caught` | An employee grabs you: your body jerks and drops | n/a | Required |
| `Exhausted` | Stamina hits zero: hunched breathing for a moment while you can only walk | 3 m/s | Later |
| `LookBack` | A quick glance over the shoulder while sprinting | 6 m/s | Later |

Walk and sprint speeds come from the game rules. Match the footfall rate to the movement speed so the feet don't slide.

### Player Animator

```text
            ┌──────────────────────────────┐
            │ Locomotion (blend tree)       │
            │  Speed 0 → Idle               │
            │  Speed 3 → Walk               │
            │  Speed 6 → Sprint             │
            └───────┬──────────────▲───────┘
         Crouch=true│              │Crouch=false
            ┌───────▼──────────────┴───────┐
            │ Crouch (blend tree)           │
            │  Speed 0   → CrouchIdle       │
            │  Speed 1.5 → CrouchWalk       │
            └──────────────────────────────┘
   Any State ──Caught (trigger)──▶ Caught (no exit)
```

| Parameter | Type | Set by |
| --- | --- | --- |
| `Speed` | float, m/s | Player controller, every frame (smoothed) |
| `Crouch` | bool | Crouch input |
| `Caught` | trigger | Employee catch event |

Transitions between Locomotion and Crouch blend in about 0.15 s.

## 3. Employees

Employees are tall and faceless, and they should move **almost** like people, which is what makes them unsettling. Suggested style:

- **Idle:** too still. Weight never shifts, and the head turns slowly, only now and then.
- **Patrol:** slow and stiff, arms barely swinging.
- **Chase:** fast, with the arms held straight down at the sides and the head locked on you.
- **Search:** sharp head snaps left and right, then a slow turn on the spot.

**Decided:** employees always walk and run upright. They never crawl or move on all fours.

### Employee clips

| Clip | Behavior state (game rules) | Speed it must match | Priority |
| --- | --- | --- | --- |
| `Idle` | Standing in a showroom, or waiting between patrol points | 0 m/s | Required |
| `PatrolWalk` | Patrolling the dark showrooms | about 1.5 m/s | Required |
| `ChaseRun` | Chasing you after spotting you | 4.0–6.0 m/s (rises over time, see the difficulty table) | Required |
| `Search` | Lost sight of you, searching where it last saw you | 0–1 m/s | Required |
| `Catch` | Reaches you: grabs forward with both arms | n/a | Required |
| `Notice` | The moment it spots or hears you: a sudden head turn before the chase starts (about 0.4 s) | 0 m/s | Required |
| `HeadTiltIdle` | An idle variation for a creepier look | 0 m/s | Later |

Chase speed rises from 4.0 to 6.0 m/s during a run. Use one `ChaseRun` clip and scale its playback speed with movement speed (the `Speed` parameter drives a multiplier), not a new clip for each speed. **Decided:** employees keep this same chase animation for the whole run, including after 8 minutes. There is no separate late-game chase clip.

Employees spawn out of view in the fog and return to the pool far behind you (see the game rules), so they **don't need spawn or despawn animations**.

### Employee Animator

```text
        Idle ◀──▶ PatrolWalk          (blend tree on Speed, 0 → 1.5)
          │
          │ Noticed (trigger)
          ▼
        Notice ──(clip ends)──▶ ChaseRun ──lost sight──▶ Search
                                   │                       │
                                   │ in reach              │ spots you again → Notice
                                   ▼                       │ gives up → Idle / PatrolWalk
                                 Catch (no exit)
```

| Parameter | Type | Set by |
| --- | --- | --- |
| `Speed` | float, m/s | NavMeshAgent velocity, every frame |
| `Noticed` | trigger | Perception: sight or sound detects you |
| `Chasing` | bool | AI state (true while chasing) |
| `Searching` | bool | AI state (true while searching) |
| `Catch` | trigger | AI: you are within reach |

The AI state machine decides the behavior, and the Animator only shows it. Never drive game logic (detection, catching) from animation events.

## 4. The death sequence

When an employee catches you:

1. The employee plays `Catch`, and the player plays `Caught`.
2. The camera snaps to face the employee's blank face, with a short camera shake.
3. The screen cuts to black after about 1 second.
4. The receipt death screen fades in (see [game rules, section 5](game-rules.md#5-how-you-lose)).

Player input is locked from step 1 on.

**Decided:** the death screen doesn't show the player model, and there is no third-person shot of your body. The view stays first-person until the cut to black. The death screen is a UI panel only, with no 3D or animation work.

## 5. Footsteps and sound

- **Animation events** on footfall frames play footstep sounds: loud for sprint, soft for walk, near-silent for crouch.
- **Detection noise** is not tied to these events. Game code decides how loud you are from your movement state, so the hunt rules still work when an employee is too far away to animate.
- Employee footsteps also use animation events, which lets you hear an employee in the fog before you see it.

## 6. Performance

Up to 12 employees can be active at once (see the game rules), so keep them cheap:

| Setting | Value |
| --- | --- |
| Animator culling mode | **Cull Update Transforms** for employees: off-screen employees stop updating their bones, but their logic keeps running. |
| Pooling | Employees are pooled. On respawn, reset the Animator (`Rebind`, then `Update(0)`) so a reused employee doesn't resume mid-catch. |
| Skin weights | 2 bones per vertex for employees (Project Settings → Quality), which is enough for low-poly. |
| Clip compression | Optimal keyframe reduction on all clips. |
| Allocations | Cache parameter IDs with `Animator.StringToHash`, and never pass string parameter names every frame. |
| Player model | Shadow-only parts can use a lower LOD if the player model needs to be cheaper. |

## 7. Open questions

None at the moment.
