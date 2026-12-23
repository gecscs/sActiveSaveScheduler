# Active Save Scheduler

**A configurable save-reminder system for Cities: Skylines II.**

Active Save Scheduler helps you keep your city safe by tracking your save cycle and reminding you when it is time to save. It provides a compact, draggable in-game panel, escalating reminders, snoozing, and optional automatic saving at a configured limit.

The mod also supports the game's **Editor** with a reminder-only mode.

---

## Contents

- [Features](#features)
- [How it works](#how-it-works)
- [Game and Editor modes](#game-and-editor-modes)
- [Configuration](#configuration)
- [Default settings](#default-settings)
- [Credits](#credits)

## Features

- **Configurable reminders** — choose the time between alerts.
- **Escalating warnings** — reminders progress through three warning levels as the save cycle advances.
- **Snooze** — temporarily dismiss a reminder without resetting or extending the save cycle.
- **Optional automatic save** — start a save when the configured interval limit is reached.
- **Manual save control** — use the panel to create a new save immediately or open the native Save Game screen.
- **Mini-Panel** — switch to a compact panel that keeps the alert timer and On/Off toggle visible. Hover over On/Off to reveal Save and AutoSave buttons.
- **Mini-Panel alerts** — when a reminder is due, the panel stays mini with its save buttons available; click the timer to snooze. The alert actions remain until you save successfully or snooze.
- **Non-overwriting Direct Save** — create a new save using the first available city-name iteration (for example, `My City`, `My City 2`, `My City 3`).
- **Live timers** — view the elapsed cycle, time until the configured limit, and time until the next reminder.
- **Draggable panel** — position the panel where it suits your interface; its position is remembered between sessions.
- **Configurable alarm sounds** — choose independently from Digital Pulse, Double Chime, Retro Alarm, or Urgent Beep for interval alerts and snooze expiry, preview and stop them from Mod Options, or disable either sound. Playback is limited to 20 seconds; a new alarm interrupts the previous one.
- **Keyboard shortcuts** — configure shortcuts for opening/closing the panel, saving, immediate auto-saving, snoozing, and toggling alerts.
- **Per-tab defaults** — restore the defaults for the Main, Keybindings, or Sounds tab without resetting the other tabs.
- **Editor support** — keep receiving reminders while working in the map or asset editor.

## How it works

When alerts are active, the scheduler starts a new timing cycle. The first reminder appears after the configured alert interval. Later intervals raise the warning level and issue further reminders.

Snoozing only suppresses the current reminder for the configured snooze duration. **It does not pause, reset, or extend the timing cycle**, and it does not postpone an automatic save that is due.

A successful save starts a fresh cycle. A failed or cancelled save does not reset the schedule.

### Automatic save and vanilla autosave

In regular Game mode, enabling Active Save Scheduler alerts temporarily disables vanilla autosave so the two systems do not run concurrently. When alerts are deactivated, the mod restores the vanilla autosave state it recorded when it took control.

If you independently change the vanilla autosave setting while Active Save Scheduler is active, the mod relinquishes control and leaves vanilla autosave enabled.

Automatic saving at the interval limit can be turned off in the mod's panel settings.

## Game and Editor modes

| Capability | Game | Editor |
|---|:---:|:---:|
| Reminder alerts | Yes | Yes |
| Three warning levels | Yes | Yes |
| Snooze reminders | Yes | Yes |
| Live cycle and reminder timers | Yes | Yes |
| Manual save button | Yes | — |
| Automatic save at the interval limit | Optional | — |
| Vanilla autosave coordination | Yes | — |
| Reminders continue beyond the configured interval limit | No | Yes |

**Editor mode is reminder-only.** The mod does not attempt to save maps or assets from the Editor. Reminders continue beyond the configured interval limit, while save controls and automatic-save behaviour remain unavailable.

## Configuration

The in-game panel provides quick access to the main controls:

- **Alerts Active** — activate or deactivate the reminder scheduler.
- **Alert interval** — set the number of minutes between reminder intervals.
- **Snooze duration** — set how long a reminder is dismissed.
- **Allowed intervals** — set the interval limit used by the scheduler.
- **Mini-Panel** — minimize the panel for a compact timer and alert toggle. Hover over On/Off to reveal Save and AutoSave; when an alert is due, click the timer to snooze.
- **Press-and-hold steppers** — hold the plus or minus control to repeat changes; the repeat rate increases after three seconds and increases again after six seconds.
- **Automatic save at limit** — choose whether the mod starts a save when the limit is reached (Game mode only).
- **Save button action** — choose between **Save immediately**, which creates a new save using the next available city-name iteration without overwriting an existing save, and **Open Save Game dialog**, which opens the game's native save screen.

The game's Mod Options page also exposes the warning escalation thresholds and other mod settings. The **Keybindings** tab lets you reassign all five actions. The **Sounds** tab contains separate interval and snooze sound selectors, preview/stop controls, and a None option for each sound. Use **Reset to default** on the Main, Keybindings, or Sounds tab to restore only that tab; the Info tab has no reset action.

Changing a scheduling parameter starts a fresh timing cycle so the new configuration is applied consistently.

## Default settings

| Setting | Default |
|---|---:|
| Alerts | Active |
| Alert interval | 10 minutes |
| Snooze duration | 5 minutes |
| Allowed intervals | 6 |
| Warning level 2 | Interval 3 |
| Warning level 3 | Interval 5 |
| Automatic save at limit | Enabled |
| Save button action | Open Save Game dialog |
| Interval alarm sound | Digital Pulse |
| Snooze alarm sound | Double Chime |
| Included alarm sounds | Digital Pulse, Double Chime, Retro Alarm, Urgent Beep |
| Open / close panel | Ctrl + Shift + Z |
| Save | Ctrl + Shift + S |
| Auto-Save | Ctrl + Alt + S |
| Snooze | Ctrl + Shift + X |
| Activate / deactivate alerts | Ctrl + Shift + A |

With the defaults, the first reminder is issued after 10 minutes, warning level 2 begins at 30 minutes, warning level 3 begins at 50 minutes, and the automatic-save limit is reached at 60 minutes if automatic saving is enabled.

## Credits

Thanks to the people and projects whose work, tools, feedback, and contributions help make this mod possible.

- **Mod author:** 0belix
- **Code, research, and testing:** 0belix
- **Special thanks:** 
	- Honu (River-mochi) for supporting the idea, expanding it by sugesting the Editor implementation, and for using some of the Civil Engineer mod's code to help understand some of the underlying systems, testing and feedback. 
	- Nullpinter for pointing me in the right direction to begin with and providing some initial snippets showing how to explore the game's autosaving system.
	- ElGendo87 for testing and feedback.
	- MayorCheeks for testing and feedback. 
---

## AI Disclaimer

ChatGPT was used to help create this mod exploring the game's modding API and generating some of the code and UI. The author has directed, edited, composed, reviewed and tested all code and content to ensure it works as intended. Extensive testing has been performed to ensure that the mod does not introduce any issues with the game and the saves that result from its usage. The saving system used by the mod is the same as the game's own saving system, and the mod does not modify or interfere with previous saved files in any way, nor on the ones created by the mod. The mod has been tested to ensure that it does not cause any crashes or issues with the game. As always, this is a mod in a universe of mods, and the author cannot guarantee that it will not conflict with other mods, even though it has been thoroughly tested within large playsets. Please report any issues to the mod's support channels.

*Active Save Scheduler for Cities: Skylines II.*
