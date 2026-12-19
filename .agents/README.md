# Agent instructions

`AGENTS.md` at the repository root is the shared entry point for Claude Code, Codex, and OMP.
Shared rules live in `.agents/rules/`, and skills live in `.agents/skills/`.
Claude Code reads skills from `.claude/skills/`, which holds a symlink to each one.
The `gh-pr-review` skill needs a GitHub token; see `.agents/skills/gh-pr-review/references/setup.md`.
This file is for the people who set up the clients. Agents do not need it.

## Client loading

- Codex reads `AGENTS.md` but does not expand its `@` imports. The explicit read at its top is required.
- Claude Code expands the imports through native `AGENTS.md` discovery (v2.1.277 or later).
  Project or ancestor `CLAUDE.md`, `.claude/CLAUDE.md`, and `CLAUDE.local.md` files can suppress that discovery.
  If you keep those files, select `claude-md-and-agents-md` in Claude's user settings.
  When starting in a subdirectory, Claude loads ancestor imports only if external imports are already approved for that project.
  It shows no approval prompt for `AGENTS.md` imports.
  If imports are absent, perform the explicit read; starting at the repository root avoids this boundary.
- OMP loads `AGENTS.md` and expands its imports by default.
  OMP omits `AGENTS.md` from task subagents.
  The always-apply `.agents/rules/rules.repository.md` rule directs them to read it.

Keep project instruction loading enabled in each client.
See the [Codex](https://developers.openai.com/codex/guides/agents-md),
[Claude](https://code.claude.com/docs/en/memory#agents-md), and
[OMP](https://github.com/can1357/oh-my-pi/blob/main/docs/context-files.md) discovery documentation.
