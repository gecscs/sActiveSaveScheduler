
import React from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Portal, Button } from "cs2/ui";

import {
    CHANNEL,
    panelOpen$,
    alertsActive$,
    elapsedSeconds$,
    timeUntilDeadlineSeconds$,
    timeUntilNextAlertSeconds$,
    warningLevel$,
    alertVisible$,
    isSnoozed$
} from "../../bindings";

import { usePanelDrag } from "./usePanelDrag";
import * as styles from "./SchedulerPanel.module.scss";

const TITLE_KEY = "ActiveSaveScheduler.UI.Title";
const ACTIVATE_KEY = "ActiveSaveScheduler.UI.ActivateAlerts";
const DEACTIVATE_KEY = "ActiveSaveScheduler.UI.DeactivateAlerts";

const STATUS_ACTIVE_KEY = "ActiveSaveScheduler.UI.StatusActive";
const STATUS_INACTIVE_KEY = "ActiveSaveScheduler.UI.StatusInactive";
const ELAPSED_KEY = "ActiveSaveScheduler.UI.Elapsed";
const DEADLINE_KEY = "ActiveSaveScheduler.UI.TimeUntilLimit";
const NEXT_ALERT_KEY = "ActiveSaveScheduler.UI.NextAlert";
const ALERT_AVAILABLE_KEY = "ActiveSaveScheduler.UI.AlertAvailable";
const SNOOZED_KEY = "ActiveSaveScheduler.UI.Snoozed";
const WARNING_LEVEL_KEYS = [
    "",
    "ActiveSaveScheduler.UI.WarningLevel1",
    "ActiveSaveScheduler.UI.WarningLevel2",
    "ActiveSaveScheduler.UI.WarningLevel3"
];

const formatDuration = (totalSeconds: number): string => {
    if (totalSeconds < 0) {
        return "—";
    }

    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const seconds = totalSeconds % 60;

    return [hours, minutes, seconds]
        .map((value) => value.toString().padStart(2, "0"))
        .join(":");
};

const SchedulerPanel = () => {
    const localization = useLocalization();

    const open = useValue(panelOpen$);
    const alertsActive = useValue(alertsActive$);

    const elapsedSeconds = useValue(elapsedSeconds$);
    const timeUntilDeadlineSeconds = useValue(timeUntilDeadlineSeconds$);
    const timeUntilNextAlertSeconds = useValue(timeUntilNextAlertSeconds$);
    const warningLevel = useValue(warningLevel$);
    const alertVisible = useValue(alertVisible$);
    const isSnoozed = useValue(isSnoozed$);

    const {
        panelRef,
        offset,
        dragging,
        handleDragStart
    } = usePanelDrag();

    if (!open) {
        return null;
    }

    const translate = (key: string) =>
        localization.translate(key) ?? key;

    const activationLabel = alertsActive ? DEACTIVATE_KEY : ACTIVATE_KEY;

    const statusLabel = alertsActive
        ? STATUS_ACTIVE_KEY
        : STATUS_INACTIVE_KEY;

    const warningLabel =
        warningLevel >= 1 && warningLevel <= 3
            ? WARNING_LEVEL_KEYS[warningLevel]
            : null;

    let alertStatusKey: string | null = null;

    if (alertsActive) {
        if (alertVisible) {
            alertStatusKey = ALERT_AVAILABLE_KEY;
        } else if (isSnoozed) {
            alertStatusKey = SNOOZED_KEY;
        }
    }

    return (
        <Portal>
            <div
                ref={panelRef}
                className={styles.panel}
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

                    <div onMouseDown={(event) => event.stopPropagation()}>
                        <Button
                            variant="icon"
                            onSelect={() => trigger(CHANNEL, "TogglePanel")}
                        >
                            <div
                                className="tinted-icon_iKo icon_PhD"
                                style={{
                                    maskImage: "url(Media/Glyphs/Close.svg)"
                                }}
                            />
                        </Button>
                    </div>
                </div>

                <div className={styles.body}>
                    <div className={styles.statusRow}>
                        <span className={styles.statusLabel}>
                            {translate(statusLabel)}
                        </span>

                        {warningLabel && alertsActive && (
                            <span className={styles.warning}>
                                {translate(warningLabel)}
                            </span>
                        )}
                    </div>

                    {alertsActive && (
                        <>
                            <div className={styles.infoRow}>
                                <span>{translate(ELAPSED_KEY)}</span>
                                <span className={styles.value}>
                                    {formatDuration(elapsedSeconds)}
                                </span>
                            </div>

                            <div className={styles.infoRow}>
                                <span>{translate(DEADLINE_KEY)}</span>
                                <span className={styles.value}>
                                    {formatDuration(timeUntilDeadlineSeconds)}
                                </span>
                            </div>

                            {alertStatusKey ? (
                                <div className={styles.alertStatus}>
                                    {translate(alertStatusKey)}
                                </div>
                            ) : (
                                <div className={styles.infoRow}>
                                    <span>{translate(NEXT_ALERT_KEY)}</span>
                                    <span className={styles.value}>
                                        {formatDuration(timeUntilNextAlertSeconds)}
                                    </span>
                                </div>
                            )}
                        </>
                    )}

                    <div className={styles.actions}>
                        <Button
                            onSelect={() =>
                                trigger(CHANNEL, "SetAlertsEnabled", !alertsActive)
                            }
                        >
                            {translate(activationLabel)}
                        </Button>
                    </div>
                </div>
            </div>
        </Portal>
    );
};

export default SchedulerPanel;
