# Project Structure

Folder layout of the Unity game (`games/ikea-horror-game/`) and the website (`web/`), and what goes where.

## Unity project root

```text
games/ikea-horror-game/
├── Assets/            # All game content (tracked)
├── Packages/          # manifest.json + packages-lock.json (tracked)
├── ProjectSettings/   # Unity project settings (tracked)
├── Library/           # Generated cache (ignored)
├── Logs/              # Editor logs (ignored)
├── Temp/              # Editor temp files (ignored)
└── UserSettings/      # Per-user editor settings (ignored)
```

## Assets

```text
Assets/
├── Scripts/
│   ├── Core/            # Game manager, bootstrap, game state, events
│   ├── Player/          # First-person controller, camera look, stamina
│   ├── Rooms/           # Room template component, doorways, room bounds
│   ├── Generation/      # Infinite grid, chunk loading/unloading, seeded RNG
│   ├── Furniture/       # Furniture placement, spawn points, randomization
│   ├── Enemy/           # Employee AI: patrol, perception, chase, attack
│   ├── Interaction/     # Raycast interaction, doors, pickups
│   ├── Lighting/        # Flashlight, flickering lights, light culling
│   ├── Audio/           # Ambience, footsteps, enemy audio cues
│   ├── UI/              # HUD, pause menu, death screen
│   ├── Data/            # ScriptableObject types (RoomTemplateData, FurnitureData)
│   ├── Utilities/       # Object pooling, extensions, helpers
│   └── Editor/          # Editor-only tools (room builders, validators)
│
├── Prefabs/
│   ├── Rooms/           # LivingRoom, Bedroom, Kitchen room prefabs
│   ├── Furniture/
│   │   ├── LivingRoom/  # Sofa, coffee table, TV stand, armchair, bookshelf
│   │   ├── Bedroom/     # Bed, nightstand, wardrobe, dresser
│   │   ├── Kitchen/     # Counters, sink, stove, fridge, dining set
│   │   └── Shared/      # Lamps, rugs, shelves, signage used in every room
│   ├── Player/          # Player rig with camera and flashlight
│   ├── Enemy/           # Faceless employee
│   ├── Lighting/        # Ceiling fluorescent panels, light fixtures
│   └── UI/              # HUD and menu prefabs
│
├── Models/              # Imported meshes (.glb / .fbx), exported from Blender
│   ├── Furniture/
│   ├── Characters/      # Player, employee
│   └── Environment/     # Walls, floors, ceilings, doorframes
│
├── Materials/           # URP Lit materials
│   ├── Environment/
│   ├── Furniture/
│   └── Characters/
│
├── Textures/            # Albedo, normal, emission maps
│   ├── Environment/
│   ├── Furniture/
│   └── Characters/
│
├── Animations/          # Animator controllers and clips
│   ├── Player/
│   └── Enemy/           # Idle, walk, run, attack
│
├── Audio/
│   ├── Music/           # Background tension tracks
│   ├── SFX/             # Footsteps, doors, flashlight click, enemy sounds
│   └── Ambience/        # Store hum, PA announcements, fluorescent buzz
│
├── Data/                # ScriptableObject asset instances
│   ├── RoomTemplates/   # One asset per room type
│   └── Furniture/       # Furniture spawn tables per room type
│
├── Shaders/             # Custom shaders / Shader Graphs
├── VFX/                 # Particles (dust, flicker sparks)
├── UI/
│   ├── Sprites/         # Icons, crosshair
│   └── Fonts/
├── Scenes/              # Game scenes (main menu, store, test scenes)
├── Settings/            # URP pipeline assets, renderers, volume profiles
└── InputSystem_Actions.inputactions   # Input System action map
```

## Conventions

- **Scripts:** one class per file, file name = class name, organized by feature folder.
- **Editor code** goes only in `Scripts/Editor/` (or a `<Feature>/Editor/` subfolder) so it is stripped from builds.
- **Prefabs vs Models:** `Models/` holds raw imported meshes. `Prefabs/` holds the configured objects (colliders, scripts, materials) that the game actually spawns.
- **Data:** the type lives in `Scripts/Data/` and its `.asset` instances live in `Data/`.
- **Meta files:** always commit `.meta` files together with their assets and folders.
- **Source art:** Blender files and raw exports live outside Unity in `asset/2d` and `asset/3d`. Copy finished models into `Models/`.
- **Empty folders** are not tracked by Git. They show up in the repo once they contain a file.

---

## Website: `web/`

Kept deliberately small: one page that presents the game and embeds the Unity WebGL build.

```text
web/
├── public/
│   ├── images/          # Screenshots, logo, background art
│   └── unity-build/     # Unity WebGL build output (.loader.js, .data, .framework.js, .wasm)
├── src/
│   ├── app/             # Next.js App Router
│   │   ├── layout.tsx   # Root layout, fonts, metadata
│   │   ├── page.tsx     # Home page (hero + game embed)
│   │   └── globals.css  # Tailwind import + global styles
│   └── components/      # Reusable React components (e.g. UnityPlayer, Hero)
├── next.config.ts
├── package.json
└── tsconfig.json        # `@/*` → `src/*`
```

### Web conventions

- **One page first.** Add new routes under `src/app/<route>/page.tsx` only when one page is no longer enough.
- **Components:** one component per file in `src/components/`, PascalCase file names, imported via `@/components/...`. No subfolders until it gets crowded.
- **Styling:** Tailwind CSS 4 utility classes only. Custom CSS goes in `globals.css`.
- **Unity build:** build WebGL from Unity into `web/public/unity-build/` and load it with React Unity WebGL from a client component.
- **No backend:** no API routes, database or auth. The site is static.
