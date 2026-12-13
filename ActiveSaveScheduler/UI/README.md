# ActiveSaveScheduler UI shell

This folder contains the first Cohtml UI shell: a `GameTopRight` toolbar launcher, a panel mounted in the `Game` UI location, and a draggable panel whose position is saved through the mod settings bridge.

## Build the UI bundle

1. Install Node.js 18 or newer.
2. From this directory, run `npm install`.
3. Ensure `CSII_USERDATAPATH` points to the Cities: Skylines II user-data directory.
4. Run `npm run build`.

The bundle is emitted to `Mods/ActiveSaveScheduler`. Build the C# project with the Cities: Skylines II Modding Toolchain as usual. The UI bundle and C# mod must be deployed to the same mod directory.

## Scope of this stage

- Toolbar launcher in `GameTopRight`.
- Panel open/close state.
- Dragging and persisted panel coordinates.
- English UI strings sourced from `Localization/LocaleEN.cs`.

Scheduler controls and live scheduler data are intentionally not wired in this stage.
