
import React from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Button, Tooltip } from "cs2/ui";

import {
    CHANNEL,
    alertIntervalMinutes$,
    snoozeDurationMinutes$,
    allowedIntervals$,
    autoSaveAtLimit$
} from "../../bindings";

import * as styles from "./SchedulerSettings.module.scss";

const ALERT_INTERVAL_KEY = "ActiveSaveScheduler.UI.SettingsAlertInterval";
const SNOOZE_DURATION_KEY = "ActiveSaveScheduler.UI.SettingsSnoozeDuration";
const ALLOWED_INTERVALS_KEY = "ActiveSaveScheduler.UI.SettingsAllowedIntervals";
const AUTO_SAVE_AT_LIMIT_KEY = "ActiveSaveScheduler.UI.SettingsAutoSaveAtLimit";
const MINUTES_KEY = "ActiveSaveScheduler.UI.SettingsMinutes";
const INTERVALS_UNIT_KEY = "ActiveSaveScheduler.UI.SettingsIntervalsUnit";
const DECREASE_KEY = "ActiveSaveScheduler.UI.SettingsDecrease";
const INCREASE_KEY = "ActiveSaveScheduler.UI.SettingsIncrease";
const ON_KEY = "ActiveSaveScheduler.UI.SettingsOn";
const OFF_KEY = "ActiveSaveScheduler.UI.SettingsOff";

const SchedulerSettings = ({ editorMode }: { editorMode: boolean }) => {
    const localization = useLocalization();

    const alertInterval = useValue(alertIntervalMinutes$);
    const snoozeDuration = useValue(snoozeDurationMinutes$);
    const allowedIntervals = useValue(allowedIntervals$);
    const autoSaveAtLimit = useValue(autoSaveAtLimit$);

    const translate = (key: string) =>
        localization.translate(key) ?? key;

    const changeAlertInterval = (delta: number) => {
        const nextValue = Math.max(1, Math.min(120, alertInterval + delta));

        if (nextValue !== alertInterval) {
            trigger(CHANNEL, "SetAlertIntervalMinutes", nextValue);
        }
    };

    const changeSnoozeDuration = (delta: number) => {
        const nextValue = Math.max(1, Math.min(60, snoozeDuration + delta));

        if (nextValue !== snoozeDuration) {
            trigger(CHANNEL, "SetSnoozeDurationMinutes", nextValue);
        }
    };

    const changeAllowedIntervals = (delta: number) => {
        const nextValue = Math.max(3, Math.min(12, allowedIntervals + delta));

        if (nextValue !== allowedIntervals) {
            trigger(CHANNEL, "SetAllowedIntervals", nextValue);
        }
    };

    const renderNumberControl = (
        label: string,
        value: number,
        unit: string,
        onDecrease: () => void,
        onIncrease: () => void
    ) => (
        <div className={styles.controlRow}>
            <span className={styles.controlLabel}>{label}</span>

            <div className={styles.stepper}>
                <Tooltip tooltip={translate(DECREASE_KEY)}>
                    <Button onSelect={onDecrease}>−</Button>
                </Tooltip>

                <span className={styles.controlValue}>
                    {value} {unit}
                </span>

                <Tooltip tooltip={translate(INCREASE_KEY)}>
                    <Button onSelect={onIncrease}>+</Button>
                </Tooltip>
            </div>
        </div>
    );

    return (
        <div className={styles.settingsControls}>
            {renderNumberControl(
                translate(ALERT_INTERVAL_KEY),
                alertInterval,
                translate(MINUTES_KEY),
                () => changeAlertInterval(-1),
                () => changeAlertInterval(1)
            )}

            {renderNumberControl(
                translate(SNOOZE_DURATION_KEY),
                snoozeDuration,
                translate(MINUTES_KEY),
                () => changeSnoozeDuration(-1),
                () => changeSnoozeDuration(1)
            )}

            {renderNumberControl(
                translate(ALLOWED_INTERVALS_KEY),
                allowedIntervals,
                translate(INTERVALS_UNIT_KEY),
                () => changeAllowedIntervals(-1),
                () => changeAllowedIntervals(1)
            )}

            {!editorMode && (
                <div className={styles.controlRow}>
                    <span className={styles.controlLabel}>
                        {translate(AUTO_SAVE_AT_LIMIT_KEY)}
                    </span>

                    <Button
                        onSelect={() =>
                            trigger(CHANNEL, "SetAutoSaveAtLimit", !autoSaveAtLimit)
                        }
                    >
                        {translate(autoSaveAtLimit ? ON_KEY : OFF_KEY)}
                    </Button>
                </div>
            )}
        </div>
    );
};

export default SchedulerSettings;
