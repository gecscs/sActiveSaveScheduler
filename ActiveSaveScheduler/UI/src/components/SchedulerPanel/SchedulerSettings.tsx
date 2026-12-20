
import React, { useEffect, useRef } from "react";
import { trigger, useValue } from "cs2/api";
import { useLocalization } from "cs2/l10n";
import { Button } from "cs2/ui";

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

    // Keep a local value during a held press so rapid repeats do not depend on
    // how quickly the Cohtml binding publishes the updated value back to React.
    const alertIntervalRef = useRef(alertInterval);
    const snoozeDurationRef = useRef(snoozeDuration);
    const allowedIntervalsRef = useRef(allowedIntervals);
    alertIntervalRef.current = alertInterval;
    snoozeDurationRef.current = snoozeDuration;
    allowedIntervalsRef.current = allowedIntervals;

    const repeatTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);
    const repeatActionRef = useRef<(() => void) | null>(null);
    const repeatStartedAtRef = useRef(0);
    const repeatedDuringPressRef = useRef(false);

    const scheduleRepeat = (delay: number) => {
        if (repeatTimerRef.current !== null) {
            clearTimeout(repeatTimerRef.current);
        }

        repeatTimerRef.current = setTimeout(() => {
            const action = repeatActionRef.current;
            if (!action) return;

            action();
            repeatedDuringPressRef.current = true;

            const heldFor = Date.now() - repeatStartedAtRef.current;
            const nextDelay = heldFor >= 3000 ? 35 : heldFor >= 1500 ? 130 : 200;
            scheduleRepeat(nextDelay);
        }, delay);
    };

    const beginHold = (action: () => void) => {
        if (repeatTimerRef.current !== null) {
            clearTimeout(repeatTimerRef.current);
        }
        repeatedDuringPressRef.current = false;
        repeatActionRef.current = action;
        repeatStartedAtRef.current = Date.now();
        scheduleRepeat(450);
    };

    const endHold = (cancelled = false) => {
        if (repeatTimerRef.current !== null) {
            clearTimeout(repeatTimerRef.current);
            repeatTimerRef.current = null;
        }
        repeatActionRef.current = null;
        if (cancelled) repeatedDuringPressRef.current = false;
    };

    const selectStep = (action: () => void) => {
        if (repeatedDuringPressRef.current) {
            repeatedDuringPressRef.current = false;
            return;
        }
        action();
    };

    useEffect(() => () => {
        if (repeatTimerRef.current !== null) {
            clearTimeout(repeatTimerRef.current);
        }
        repeatActionRef.current = null;
    }, []);

    const translate = (key: string) =>
        localization.translate(key) ?? key;

    const changeAlertInterval = (delta: number) => {
        const nextValue = Math.max(1, Math.min(120, alertIntervalRef.current + delta));
        if (nextValue !== alertIntervalRef.current) {
            alertIntervalRef.current = nextValue;
            trigger(CHANNEL, "SetAlertIntervalMinutes", nextValue);
        }
    };

    const changeSnoozeDuration = (delta: number) => {
        const nextValue = Math.max(1, Math.min(60, snoozeDurationRef.current + delta));
        if (nextValue !== snoozeDurationRef.current) {
            snoozeDurationRef.current = nextValue;
            trigger(CHANNEL, "SetSnoozeDurationMinutes", nextValue);
        }
    };

    const changeAllowedIntervals = (delta: number) => {
        const nextValue = Math.max(3, Math.min(12, allowedIntervalsRef.current + delta));
        if (nextValue !== allowedIntervalsRef.current) {
            allowedIntervalsRef.current = nextValue;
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
            <span className={styles.controlLabel}>
                {`${label} ${unit ? " (" + unit + ")" : ""}`}
            </span>

            <div className={styles.stepper}>
                <Button
                    onSelect={() => selectStep(onDecrease)}
                    onMouseDown={() => beginHold(onDecrease)}
                    onMouseUp={() => endHold()}
                    onMouseLeave={() => endHold(true)}
                >−</Button>

                <span className={styles.controlValue}>{value}</span>

                <Button
                    onSelect={() => selectStep(onIncrease)}
                    onMouseDown={() => beginHold(onIncrease)}
                    onMouseUp={() => endHold()}
                    onMouseLeave={() => endHold(true)}
                >+</Button>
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
                "",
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
