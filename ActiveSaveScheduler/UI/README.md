# ActiveSaveScheduler UI

This directory contains the React/TypeScript UI bundle for Active Save Scheduler.

## Build

1. Install Node.js 18 or newer.
2. Run `npm install` from this directory.
3. Ensure the Cities: Skylines II modding toolchain environment is configured.
4. Run `npm run build`.

The bundle is emitted to the mod deployment directory by the project's build configuration. The C# project invokes this UI build before its own build.

## UI structure

- `src/index.tsx` registers the in-game toolbar launcher and mounts the scheduler panel in Game and Editor.
- `src/bindings.ts` contains the UI-to-C# value bindings and trigger channel.
- `src/components/SchedulerPanel/` contains the panel, settings controls, styling, and drag-position hook.
- All user-facing strings are stored together in one JSON file per language under `l10n/` (for example, `l10n/en-US.json`). The C# localization adapter loads these embedded dictionaries for both the React UI and Mod Options.

See the project-level [README](../README.md) for the mod's features and player-facing behaviour.
