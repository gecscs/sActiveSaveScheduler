
import { bindValue } from "cs2/api";

export const CHANNEL = "ActiveSaveScheduler";

export const panelOpen$ = bindValue<boolean>(CHANNEL, "PanelOpen", false);
export const panelPositionX$ = bindValue<number>(CHANNEL, "PanelPositionX", 0);
export const panelPositionY$ = bindValue<number>(CHANNEL, "PanelPositionY", 0);
export const panelPositionSet$ = bindValue<boolean>(CHANNEL, "PanelPositionSet", false);

// Minimized (mini) panel: the preferred mode, and a temporary override that
// shows the full panel while an alarm needs attention.
export const panelMinimized$ = bindValue<boolean>(CHANNEL, "PanelMinimized", false);
export const panelExpandedForAlert$ =
    bindValue<boolean>(CHANNEL, "PanelExpandedForAlert", false);

export const alertsActive$ = bindValue<boolean>(CHANNEL, "AlertsActive", false);
export const autoSaveActive$ = bindValue<boolean>(CHANNEL, "AutoSaveActive", false);
export const saveInProgress$ = bindValue<boolean>(CHANNEL, "SaveInProgress", false);
export const autoSaveButtonInProgress$ = bindValue<boolean>(CHANNEL, "AutoSaveButtonInProgress", false);
export const saveButtonInProgress$ = bindValue<boolean>(CHANNEL, "SaveButtonInProgress", false);
export const editorMode$ = bindValue<boolean>(CHANNEL, "EditorMode", false);

export const alertIntervalMinutes$ =
    bindValue<number>(CHANNEL, "AlertIntervalMinutes", 10);

export const snoozeDurationMinutes$ =
    bindValue<number>(CHANNEL, "SnoozeDurationMinutes", 5);

export const allowedIntervals$ =
    bindValue<number>(CHANNEL, "AllowedIntervals", 6);

export const autoSaveAtLimit$ =
    bindValue<boolean>(CHANNEL, "AutoSaveAtLimit", true);

export const elapsedSeconds$ = bindValue<number>(CHANNEL, "ElapsedSeconds", -1);

export const timeUntilDeadlineSeconds$ =
    bindValue<number>(CHANNEL, "TimeUntilDeadlineSeconds", -1);

export const timeUntilNextAlertSeconds$ =
    bindValue<number>(CHANNEL, "TimeUntilNextAlertSeconds", -1);

export const warningLevel$ = bindValue<number>(CHANNEL, "WarningLevel", 0);
export const alertVisible$ = bindValue<boolean>(CHANNEL, "AlertVisible", false);
export const isSnoozed$ = bindValue<boolean>(CHANNEL, "IsSnoozed", false);
export const canSnooze$ = bindValue<boolean>(CHANNEL, "CanSnooze", false);

export const saveAction$ = bindValue<number>(CHANNEL, "SaveAction", 1);
