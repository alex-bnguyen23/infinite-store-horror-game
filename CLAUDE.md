# CLAUDE.md

@AGENTS.md

## Claude Code notes

- Shared project rules live in `AGENTS.md` (imported above). Put new shared rules there, not here.
- Project skills are in `.claude/skills/`. Codex has its own copies in `.agents/skills/`. Change them with `npx skills` only, never by hand, so the two copies and `skills-lock.json` stay in sync.
- Unity work: check for `games/ikea-horror-game/Temp/UnityLockfile` before trying batch mode. If the Editor is open, write the scripts and let the user run them from the Editor menu.
- Website work: `web/AGENTS.md` (and `web/CLAUDE.md` if present) has Next.js 16-specific rules. Follow them.
