# Codex project context

This directory mirrors the project knowledge kept for Claude Code under `.claude/`, adapted to Codex conventions.

- `AGENTS.md` is the Codex entry point.
- `rules/`, `pitfalls/`, `docs/`, and `decisions.md` are semantic mirrors of their `.claude/` counterparts. Shared project changes must update both sides.
- `hooks.json` and `hooks/` are Codex-native lifecycle hooks; they are not copied back to Claude literally.
- `config.toml` raises the project-instruction byte limit so the full root `AGENTS.md` fits in Codex context.
- `environments/` is managed by the Codex app and is not part of the Claude mirror.
