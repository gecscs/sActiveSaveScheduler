import { bindValue } from "cs2/api";

export const CHANNEL = "ActiveSaveScheduler";

export const panelOpen$ = bindValue<boolean>(CHANNEL, "PanelOpen", false);
export const panelPositionX$ = bindValue<number>(CHANNEL, "PanelPositionX", 0);
export const panelPositionY$ = bindValue<number>(CHANNEL, "PanelPositionY", 0);
export const panelPositionSet$ = bindValue<boolean>(CHANNEL, "PanelPositionSet", false);
export const alertsActive$ = bindValue<boolean>(CHANNEL, "AlertsActive", false);
