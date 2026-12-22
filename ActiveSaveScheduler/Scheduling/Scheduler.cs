
using System;

namespace ActiveSaveScheduler.Scheduling
{
    /// <summary>
    /// Holds the elapsed-time schedule for ActiveSaveScheduler.
    /// This class does not access Unity or game systems. The caller supplies
    /// a monotonic timestamp, such as Time.realtimeSinceStartup.
    /// </summary>
    public sealed class SaveScheduler
    {
        private TimeSpan m_ScheduleStartedAt;
        private TimeSpan m_SnoozedUntil;
        private TimeSpan m_AlertInterval;
        private TimeSpan m_SnoozeDuration;

        private int m_AllowedIntervals;
        private int m_WarningLevel2Interval;
        private int m_WarningLevel3Interval;
        private int m_SnoozedAtInterval;

        private bool m_AutoSaveAtLimit;
        private bool m_ContinueRemindersPastLimit;
        private bool m_IsConfigured;
        private bool m_AlertVisible;

        /// <summary>
        /// Applies the current settings and starts a fresh timing cycle.
        /// Call this at startup and whenever a scheduling setting changes.
        /// </summary>
        public void Configure(Setting setting, TimeSpan now, bool editorMode = false)
        {
            if (setting == null)
                throw new ArgumentNullException(nameof(setting));

            setting.ValidateAndNormalize();

            m_AlertInterval = TimeSpan.FromMinutes(setting.AlertIntervalMinutes);
            m_SnoozeDuration = TimeSpan.FromMinutes(setting.SnoozeDurationMinutes);
            m_AllowedIntervals = setting.AllowedIntervals;
            m_WarningLevel2Interval = setting.WarningLevel2Interval;
            m_WarningLevel3Interval = setting.WarningLevel3Interval;
            // The Editor has no mod-driven save pipeline. It remains a reminder-only mode.
            m_AutoSaveAtLimit = !editorMode && setting.AutoSaveAtLimit;
            m_ContinueRemindersPastLimit = editorMode;

            Reset(now);
            m_IsConfigured = true;
        }

        /// <summary>
        /// Updates the schedule and returns its current state.
        /// Call regularly from the owning game system's update loop.
        /// </summary>
        public SchedulerSnapshot Update(TimeSpan now)
        {
            EnsureConfigured();

            TimeSpan elapsed = GetElapsed(now);
            int elapsedIntervals = GetElapsedIntervals(elapsed);

            // The first interval creates the outstanding alert.
            // Subsequent interval milestones issue independent reminders.
            if (elapsedIntervals >= 1)
                m_AlertVisible = true;

            bool snoozed = now < m_SnoozedUntil;

            int warningLevel = GetWarningLevel(elapsedIntervals);

            TimeSpan deadline = TimeSpan.FromTicks(
                m_AlertInterval.Ticks * (long)m_AllowedIntervals);

            TimeSpan timeUntilNextAlert = GetTimeUntilNextReminder(
                now,
                elapsed,
                elapsedIntervals,
                snoozed);

            bool canSnooze =
                m_AlertVisible &&
                (!snoozed || elapsedIntervals > m_SnoozedAtInterval);

            return new SchedulerSnapshot(
                elapsed,
                deadline > elapsed ? deadline - elapsed : TimeSpan.Zero,
                timeUntilNextAlert,
                elapsedIntervals,
                warningLevel,
                m_AlertVisible,
                snoozed,
                canSnooze,
                m_AutoSaveAtLimit && elapsed >= deadline);
        }

        /// <summary>
        /// Snoozes the current reminder.
        /// Snoozing does not clear the outstanding alert or change the
        /// schedule start time or automatic-save deadline.
        /// Returns false if no new reminder is available to snooze.
        /// </summary>
        public bool Snooze(TimeSpan now)
        {
            EnsureConfigured();

            SchedulerSnapshot snapshot = Update(now);

            if (!snapshot.CanSnooze)
                return false;

            m_SnoozedUntil = now + m_SnoozeDuration;
            m_SnoozedAtInterval = snapshot.ElapsedIntervals;

            return true;
        }

        /// <summary>
        /// Starts a fresh timing cycle after a confirmed successful save.
        /// Do not call this for failed or cancelled saves.
        /// </summary>
        public void OnSuccessfulSave(TimeSpan now)
        {
            EnsureConfigured();
            Reset(now);
        }

        /// <summary>
        /// Starts a fresh timing cycle without implying that a save occurred.
        /// Intended for explicit scheduler activation or reactivation.
        /// </summary>
        public void Restart(TimeSpan now)
        {
            EnsureConfigured();
            Reset(now);
        }

        private void Reset(TimeSpan now)
        {
            m_ScheduleStartedAt = now;
            m_SnoozedUntil = now;
            m_SnoozedAtInterval = 0;
            m_AlertVisible = false;
        }

        private TimeSpan GetTimeUntilNextReminder(
            TimeSpan now,
            TimeSpan elapsed,
            int elapsedIntervals,
            bool snoozed)
        {
            TimeSpan timeUntilNextInterval = TimeSpan.MaxValue;

            if (m_ContinueRemindersPastLimit || elapsedIntervals < m_AllowedIntervals)
            {
                int nextInterval = elapsedIntervals + 1;

                TimeSpan nextIntervalTime = TimeSpan.FromTicks(
                    m_AlertInterval.Ticks * nextInterval);

                timeUntilNextInterval = nextIntervalTime - elapsed;

                if (timeUntilNextInterval < TimeSpan.Zero)
                    timeUntilNextInterval = TimeSpan.Zero;
            }

            TimeSpan timeUntilSnoozeExpiry = TimeSpan.MaxValue;

            if (snoozed)
                timeUntilSnoozeExpiry = m_SnoozedUntil - now;

            TimeSpan result = timeUntilNextInterval < timeUntilSnoozeExpiry
                ? timeUntilNextInterval
                : timeUntilSnoozeExpiry;

            return result == TimeSpan.MaxValue
                ? TimeSpan.Zero
                : result;
        }

        private TimeSpan GetElapsed(TimeSpan now)
        {
            TimeSpan elapsed = now - m_ScheduleStartedAt;

            // Protect against a timestamp supplied from an earlier clock origin.
            return elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
        }

        private int GetElapsedIntervals(TimeSpan elapsed)
        {
            if (elapsed < m_AlertInterval)
                return 0;

            long intervals = elapsed.Ticks / m_AlertInterval.Ticks;

            if (!m_ContinueRemindersPastLimit && intervals > m_AllowedIntervals)
                intervals = m_AllowedIntervals;

            return intervals > int.MaxValue ? int.MaxValue : (int)intervals;
        }

        private int GetWarningLevel(int elapsedIntervals)
        {
            if (elapsedIntervals < 1)
                return 0;

            if (m_AllowedIntervals == 1)
                return 3;

            if (m_AllowedIntervals == 2)
                return elapsedIntervals >= 2 ? 3 : 2;

            int warningLevel2Interval = Math.Min(
                m_WarningLevel2Interval,
                m_AllowedIntervals - 1);
            int warningLevel3Interval = Math.Min(
                m_WarningLevel3Interval,
                m_AllowedIntervals);

            if (elapsedIntervals >= warningLevel3Interval)
                return 3;

            if (elapsedIntervals >= warningLevel2Interval)
                return 2;

            return 1;
        }

        private void EnsureConfigured()
        {
            if (!m_IsConfigured)
            {
                throw new InvalidOperationException(
                    "SaveScheduler must be configured before it is used.");
            }
        }
    }

    /// <summary>
    /// Immutable snapshot of the scheduler's state at a supplied timestamp.
    /// Contains data only; user-facing text belongs in the localization/UI layer.
    /// </summary>
    public sealed class SchedulerSnapshot
    {
        public TimeSpan Elapsed { get; private set; }
        public TimeSpan TimeUntilDeadline { get; private set; }
        public TimeSpan TimeUntilNextAlert { get; private set; }

        public int ElapsedIntervals { get; private set; }
        public int WarningLevel { get; private set; }

        public bool AlertVisible { get; private set; }
        public bool IsSnoozed { get; private set; }
        public bool CanSnooze { get; private set; }
        public bool AutoSaveDue { get; private set; }

        public SchedulerSnapshot(
            TimeSpan elapsed,
            TimeSpan timeUntilDeadline,
            TimeSpan timeUntilNextAlert,
            int elapsedIntervals,
            int warningLevel,
            bool alertVisible,
            bool isSnoozed,
            bool canSnooze,
            bool autoSaveDue)
        {
            Elapsed = elapsed;
            TimeUntilDeadline = timeUntilDeadline;
            TimeUntilNextAlert = timeUntilNextAlert;
            ElapsedIntervals = elapsedIntervals;
            WarningLevel = warningLevel;
            AlertVisible = alertVisible;
            IsSnoozed = isSnoozed;
            CanSnooze = canSnooze;
            AutoSaveDue = autoSaveDue;
        }
    }
}
