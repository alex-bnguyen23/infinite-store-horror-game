# AGENTS.md

Guidance for AI coding agents (Codex, Claude Code, others) working in this repo.
Claude Code reads this file through `CLAUDE.md`. Keep shared rules here.

## Project

**Infinite Store**: a single-player, low-poly, first-person horror game set in an endless furniture store full of hostile, faceless employees (inspired by SCP-3008). It has no backend and no database. See [README.md](README.md) for features and MVP goals.

The MVP needs three modular room templates (**living room, bedroom, kitchen**). Rooms have **no walls and no doors** (only short freestanding decorative wall panels): the store is one open floor, and any room type can sit next to any other in an infinite grid. Each room is marked by its floor material, rug, ceiling lights and furniture grouping. Pillars and tall furniture break sightlines. Distance **fog** hides everything beyond a short range. Showrooms are 12 m grid cells: those within 2 cells of the player stay loaded (past the fog and the employees' sight range), and a cell unloads once it is more than 3 cells away. The rooms are filled with randomized low-poly furniture. The store is always closed and dark: there is no exit, and the player's goal is to keep running and survive as long as possible while hostile employees hunt them. There is no day/night cycle. Game rules: [docs/guide/game-rules.md](docs/guide/game-rules.md).

## Layout

```text
asset/2d, asset/3d        Source art and models (.glb). Not imported by Unity automatically.
docs/                     Design notes.
games/ikea-horror-game/   Unity project (the game).
web/                      Next.js website that will embed the Unity WebGL build.
.agents/skills/           Project skills for Codex (managed by `npx skills`).
.claude/skills/           The same skills for Claude Code.
skills-lock.json          Pinned skill versions. Commit it.
```

## Game: `games/ikea-horror-game/`

- **Unity 6000.7.0f1**, URP 17.7, new **Input System** (`Assets/InputSystem_Actions.inputactions`). Do not use the legacy `Input` class.
- Asset folders (under `Assets/`):

  ```text
  Scripts/     Core, Player, Rooms, Generation, Furniture, Enemy, Interaction,
               Lighting, Audio, UI, Data (ScriptableObject types), Utilities, Editor
  Prefabs/     Rooms, Furniture/{LivingRoom,Bedroom,Kitchen,Shared}, Player, Enemy, Lighting, UI
  Models/      Furniture, Characters, Environment   (imported .glb/.fbx)
  Materials/   Environment, Furniture, Characters
  Textures/    Environment, Furniture, Characters
  Animations/  Player, Enemy
  Audio/       Music, SFX, Ambience
  Data/        RoomTemplates, Furniture   (ScriptableObject .asset instances)
  Shaders/  VFX/  UI/{Sprites,Fonts}  Scenes/  Settings/ (URP assets)
  ```

- Put code in `Assets/Scripts/<Feature>/`. Editor-only code goes in `Assets/Scripts/Editor/` or a `<Feature>/Editor/` subfolder.- When you add, move or rename an asset, always commit its `.meta` file too. Never hand-edit GUIDs.
- Prefer building or modifying scenes and prefabs through C# editor scripts or the Unity Editor. Avoid hand-editing `.unity`/`.prefab` YAML unless the change is trivial.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj` and `*.slnx` are generated and ignored. Never edit or commit them.
- The Editor is often open on this project (`Temp/UnityLockfile` exists). Batch-mode runs (`Unity.exe -batchmode -projectPath ...`) fail while it is open, so ask the user before relying on them.
- Unity editor path: `C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe`.
- Style: low-poly, flat-shaded, dim fluorescent lighting, distance fog. Use URP's built-in distance fog with a matching camera far clip, not volumetric fog (too expensive for WebGL). Performance matters because rooms spawn endlessly: pool objects, avoid per-frame allocations, and keep the realtime light count low.

## Website: `web/`

- **Next.js 16** (App Router, Turbopack), React 19, TypeScript, **Tailwind CSS 4**.
- This Next.js version has breaking changes. Read [web/AGENTS.md](web/AGENTS.md) and the docs in `web/node_modules/next/dist/docs/` before writing Next.js code.
- Commands (run in `web/`): `npm run dev`, `npm run build`, `npm run lint`.
- Planned: embed the Unity WebGL build with React Unity WebGL. Build output goes in `web/public/unity-build/`.

## Git

- Single repo at the root, branch `main`. Commit only when asked.
- Large binaries (models, textures, audio, WebGL builds) should go through **Git LFS**, which is planned but not set up yet. Flag it before adding large binary files.
- Never commit `.env*`, `.claude/settings.local.json`, or anything under `node_modules/`.

## Branding

Use the generic "Infinite Store" name and theme in anything shipped. Do not add real IKEA logos, names or trademarks to game or website content. The repo name and some placeholder files predate this rule.

## Skills

Project skills are installed for both Codex and Claude Code. Use the matching skill when a task fits:

| Area | Skills |
| --- | --- |
| Unity tooling | `unity-cli`, `unity-package-management`, `unity-build-pipeline` |
| Unity code | `unity-csharp-scripting`, `unity-input-system`, `unity-scriptableobjects`, `unity-animation` |
| Unity scene | `light-scene`, `urp-postprocessing`, `create-ui`, `fix-3d-physics-collisions`, `initialize-ai-navigation` |
| Game design | `procedural-gen`, `level-design`, `game-ai`, `camera-systems`, `audio-design`, `game-visuals`, `craft-game-floors`, `game-docs` |
| Perf / WebGL | `performance-optimization`, `optimize-web` |
| Website | `vercel-react-best-practices`, `vercel-composition-patterns`, `web-design-guidelines`, `tailwind-4-docs` |
| 3D assets | `blender-modeling`, `blender-export` |

Manage the skills with the `skills` CLI from the repo root:

```bash
npx skills ls                         # list installed skills
npx skills add <owner/repo> -p -a claude-code -a codex --copy -s <skill>
npx skills update -p -y               # update to latest
npx skills install                    # restore from skills-lock.json
```

Skills are third-party instructions that run with full agent permissions, so review a new one before adding it.
