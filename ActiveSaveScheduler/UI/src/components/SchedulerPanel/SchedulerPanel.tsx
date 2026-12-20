
import React from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Portal, Button, Tooltip } from "cs2/ui";
import SchedulerSettings from "./SchedulerSettings";

import {
    CHANNEL,
    panelOpen$,
    alertsActive$,
    elapsedSeconds$,
    timeUntilDeadlineSeconds$,
    timeUntilNextAlertSeconds$,
    warningLevel$,
    canSnooze$,
    autoSaveActive$,
    saveInProgress$,
    autoSaveButtonInProgress$,
    saveButtonInProgress$,
    editorMode$,
    saveAction$
} from "../../bindings";

import { usePanelDrag } from "./usePanelDrag";
import * as styles from "./SchedulerPanel.module.scss";

const TITLE_KEY = "ActiveSaveScheduler.UI.Title";
const ACTIVATE_KEY = "ActiveSaveScheduler.UI.ActivateAlerts";
const DEACTIVATE_KEY = "ActiveSaveScheduler.UI.DeactivateAlerts";
const STATUS_ACTIVE_KEY = "ActiveSaveScheduler.UI.StatusActive";
const STATUS_INACTIVE_KEY = "ActiveSaveScheduler.UI.StatusInactive";
const CURRENT_CYCLE_KEY = "ActiveSaveScheduler.UI.CurrentCycle";
const DEADLINE_KEY = "ActiveSaveScheduler.UI.TimeUntilLimit";
const NEXT_ALERT_KEY = "ActiveSaveScheduler.UI.NextAlert";
const EXPAND_KEY = "ActiveSaveScheduler.UI.ExpandTimers";
const COLLAPSE_KEY = "ActiveSaveScheduler.UI.CollapseTimers";
const SETTINGS_KEY = "ActiveSaveScheduler.UI.Settings";
const CLOSE_SETTINGS_KEY = "ActiveSaveScheduler.UI.CloseSettings";
const SAVE_KEY = "ActiveSaveScheduler.UI.Save";
const AUTOSAVE_KEY = "ActiveSaveScheduler.UI.Autosave";
const SNOOZE_KEY = "ActiveSaveScheduler.UI.Snooze";
const CLOSE_PANEL_KEY = "ActiveSaveScheduler.UI.ClosePanel";
const AUTO_SAVE_ON_KEY = "ActiveSaveScheduler.UI.VanillaAutoSaveOn";
const AUTO_SAVE_OFF_KEY = "ActiveSaveScheduler.UI.VanillaAutoSaveOff";
const SAVING_KEY = "ActiveSaveScheduler.UI.Saving";

const formatDuration = (totalSeconds: number): string => {
    if (totalSeconds < 0) return "—";

    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const seconds = totalSeconds % 60;

    return [hours, minutes, seconds]
        .map(value => value.toString().padStart(2, "0"))
        .join(":");
};

const SchedulerPanel = () => {
    const localization = useLocalization();

    const [detailsExpanded, setDetailsExpanded] = React.useState(false);
    const [settingsExpanded, setSettingsExpanded] = React.useState(false);

    const open = useValue(panelOpen$);
    const alertsActive = useValue(alertsActive$);
    const elapsedSeconds = useValue(elapsedSeconds$);
    const timeUntilDeadlineSeconds = useValue(timeUntilDeadlineSeconds$);
    const timeUntilNextAlertSeconds = useValue(timeUntilNextAlertSeconds$);
    const warningLevel = useValue(warningLevel$);
    const canSnooze = useValue(canSnooze$);
    const autoSaveActive = useValue(autoSaveActive$);
    const saveInProgress = useValue(saveInProgress$);
    const autoSaveButtonInProgress = useValue(autoSaveButtonInProgress$);
    const saveButtonInProgress = useValue(saveButtonInProgress$);
    const editorMode = useValue(editorMode$);
    const saveAction = useValue(saveAction$);

    const {
        panelRef,
        offset,
        dragging,
        handleDragStart
    } = usePanelDrag();

    const translate = (key: string) =>
        localization.translate(key) ?? key;

    // Keep the Portal mounted while a save is running, even if the
    // scheduler panel itself is closed.
    if (!open && (editorMode || !saveInProgress)) return null;

    const warningClass =
        warningLevel === 1 ? styles.warningLevel1 :
            warningLevel === 2 ? styles.warningLevel2 :
                warningLevel >= 3 ? styles.warningLevel3 : "";

    const statusKey = alertsActive
        ? STATUS_ACTIVE_KEY
        : STATUS_INACTIVE_KEY;

    const stopHeaderDrag = (event: React.MouseEvent) => {
        event.stopPropagation();
    };

    return (
        <Portal>
            <>
                {!editorMode && saveInProgress && (
                    <div className={styles.savingOverlay}>
                        <div
                            className={styles.savingBanner}
                            role="status"
                            aria-live="polite"
                        >
                            {translate(SAVING_KEY)}
                        </div>
                    </div>
                )}

                {open && (
                    <div
                        ref={panelRef}
                        className={`${styles.panel} ${warningClass}`}
                        style={{
                            transform: `translate3d(${offset.x}px, ${offset.y}px, 0)`
                        }}
                    >
                        <div
                            className={`${styles.header} ${dragging ? styles.dragging : ""}`}
                            onMouseDown={handleDragStart}
                        >
                            <span className={styles.title}>
                                {translate(TITLE_KEY)}
                            </span>

                            <div
                                className={styles.headerActions}
                                onMouseDown={stopHeaderDrag}
                            >
                                <Tooltip tooltip={translate(SETTINGS_KEY)}>
                                    <button
                                        type="button"
                                        className={`button_bvQ ${styles.iconButton}`}
                                        title={translate(SETTINGS_KEY)}
                                        onClick={() => setSettingsExpanded(value => !value)}
                                    >
                                        <div
                                            className={`tinted-icon_iKo icon_PhD ${styles.iconGlyph}`}
                                            style={{
                                                maskImage: "url(Media/Glyphs/Gear.svg)"
                                            }}
                                        />
                                    </button>
                                </Tooltip>

                                <Tooltip tooltip={translate(CLOSE_PANEL_KEY)}>
                                    <button
                                        type="button"
                                        className={`button_bvQ close-button_wKK ${styles.iconButton}`}
                                        title={translate(CLOSE_PANEL_KEY)}
                                        onClick={() => trigger(CHANNEL, "ClosePanel")}
                                    >
                                        <div
                                            className={`tinted-icon_iKo icon_PhD ${styles.iconGlyph}`}
                                            style={{
                                                maskImage: "url(Media/Glyphs/Close.svg)"
                                            }}
                                        />
                                    </button>
                                </Tooltip>
                            </div>
                        </div>

                        <div className={styles.body}>
                            <div className={styles.mainRow}>
                                <div
                                    className={styles.statusToggle}
                                    onMouseDown={stopHeaderDrag}
                                >
                                    <Tooltip
                                        tooltip={translate(
                                            alertsActive ? DEACTIVATE_KEY : ACTIVATE_KEY
                                        )}
                                    >
                                        <Button
                                            onSelect={() =>
                                                trigger(
                                                    CHANNEL,
                                                    "SetAlertsEnabled",
                                                    !alertsActive
                                                )
                                            }
                                        >
                                            <div className={styles.statusButtonContent}>
                                                <span className={styles.statusButtonLabel}>
                                                    {translate(statusKey)}
                                                </span>

                                                {!editorMode && (
                                                    <span className={styles.autoSaveStatus}>
                                                        {translate(
                                                            autoSaveActive
                                                                ? AUTO_SAVE_ON_KEY
                                                                : AUTO_SAVE_OFF_KEY
                                                        )}
                                                    </span>
                                                )}
                                            </div>
                                        </Button>
                                    </Tooltip>
                                </div>

                                {alertsActive && (
                                    <div className={styles.timerGroup}>
                                        <Tooltip tooltip={translate(CURRENT_CYCLE_KEY)}>
                                            <span className={styles.elapsedValue}>
                                                {formatDuration(elapsedSeconds)}
                                            </span>
                                        </Tooltip>

                                        <Tooltip
                                            tooltip={translate(
                                                detailsExpanded ? COLLAPSE_KEY : EXPAND_KEY
                                            )}
                                        >
                                            <button
                                                className={`button_bvQ ${styles.iconButton}`}
                                                title={translate(
                                                    detailsExpanded ? COLLAPSE_KEY : EXPAND_KEY
                                                )}
                                                onMouseDown={stopHeaderDrag}
                                                onClick={() =>
                                                    setDetailsExpanded(value => !value)
                                                }
                                            >
                                                <div
                                                    className={`tinted-icon_iKo icon_PhD ${styles.arrowGlyph}`}
                                                    style={{
                                                        maskImage: detailsExpanded
                                                            ? "url(Media/Glyphs/StrokeArrowUp.svg)"
                                                            : "url(Media/Glyphs/StrokeArrowDown.svg)"
                                                    }}
                                                />
                                            </button>
                                        </Tooltip>
                                    </div>
                                )}
                            </div>

                            {alertsActive && detailsExpanded && (
                                <div className={styles.details}>
                                    {!editorMode && (
                                        <div className={styles.infoRow}>
                                            <span>{translate(DEADLINE_KEY)}</span>
                                            <span className={styles.value}>
                                                {formatDuration(timeUntilDeadlineSeconds)}
                                            </span>
                                        </div>
                                    )}

                                    <div className={styles.infoRow}>
                                        <span>{translate(NEXT_ALERT_KEY)}</span>
                                        <span className={styles.value}>
                                            {formatDuration(timeUntilNextAlertSeconds)}
                                        </span>
                                    </div>
                                </div>
                            )}

                            {(!editorMode || (alertsActive && canSnooze)) && (
                                <div
                                    className={styles.actions}
                                    onMouseDown={stopHeaderDrag}
                                >
                                    {alertsActive && canSnooze && (
                                        <div className={styles.actionSlot}>
                                            <Button
                                                onSelect={() =>
                                                    trigger(CHANNEL, "SnoozeAlert")
                                                }
                                            >
                                                <span className={styles.actionLabel}>
                                                    {translate(SNOOZE_KEY)}
                                                </span>
                                            </Button>
                                        </div>
                                    )}

                                    {!editorMode && (
                                        <>
                                            <div className={styles.saveButton}>
                                                <Button
                                                    onSelect={() => trigger(CHANNEL, "SaveNow")}
                                                >
                                                    <span className={styles.saveButtonContent}>
                                                        <span className={styles.actionLabel}>
                                                            {translate(AUTOSAVE_KEY)}
                                                        </span>

                                                        {autoSaveButtonInProgress && (
                                                            <span
                                                                className={styles.savingSpinner}
                                                                aria-hidden="true"
                                                            />
                                                        )}
                                                    </span>
                                                </Button>
                                            </div>

                                            <div className={styles.saveButton}>
                                                <Button
                                                    onSelect={() =>
                                                        trigger(
                                                            CHANNEL,
                                                            saveAction === 0
                                                                ? "DirectSave"
                                                                : "OpenSaveGameDialog"
                                                        )
                                                    }
                                                >
                                                    <span className={styles.saveButtonContent}>
                                                        <span className={styles.actionLabel}>
                                                            {translate(SAVE_KEY)}
                                                        </span>

                                                        {saveButtonInProgress && (
                                                            <span
                                                                className={styles.savingSpinner}
                                                                aria-hidden="true"
                                                            />
                                                        )}
                                                    </span>
                                                </Button>
                                            </div>
                                        </>
                                    )}
                                </div>
                            )}

                            {settingsExpanded && (
                                <div className={styles.settings}>
                                    <div className={styles.settingsHeader}>
                                        <span>{translate(SETTINGS_KEY)}</span>

                                        <Tooltip tooltip={translate(CLOSE_SETTINGS_KEY)}>
                                            <button
                                                className={`button_bvQ ${styles.iconButton}`}
                                                onMouseDown={stopHeaderDrag}
                                                onClick={() => setSettingsExpanded(false)}
                                            >
                                                <div
                                                    className={`tinted-icon_iKo icon_PhD ${styles.iconGlyph}`}
                                                    style={{
                                                        maskImage: "url(Media/Glyphs/Close.svg)"
                                                    }}
                                                />
                                            </button>
                                        </Tooltip>
                                    </div>

                                    <div className={styles.settingsContent}>
                                        <SchedulerSettings editorMode={editorMode} />

                                    </div>
                                </div>
                            )}
                        </div>
                    </div>
                )}
            </>
        </Portal>
    );
};

export default SchedulerPanel;
