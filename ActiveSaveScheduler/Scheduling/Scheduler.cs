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

        private bool m_AutoSaveAtLimit;
        private bool m_IsConfigured;
        private bool m_AlertVisible;

        /// <summary>
        /// Applies the current settings and starts a fresh timing cycle.
        /// Call this at startup and whenever any scheduling setting changes.
        /// </summary>
        public void Configure(Setting setting, TimeSpan now)
        {
            if (setting == null)
                throw new ArgumentNullException(nameof(setting));

            setting.ValidateAndNormalize();

            m_AlertInterval = TimeSpan.FromMinutes(setting.AlertIntervalMinutes);
            m_SnoozeDuration = TimeSpan.FromMinutes(setting.SnoozeDurationMinutes);
            m_AllowedIntervals = setting.AllowedIntervals;
            m_WarningLevel2Interval = setting.WarningLevel2Interval;
            m_WarningLevel3Interval = setting.WarningLevel3Interval;
            m_AutoSaveAtLimit = setting.AutoSaveAtLimit;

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
            bool snoozed = now < m_SnoozedUntil;

            if (!m_AlertVisible &&
                elapsed >= m_AlertInterval &&
                !snoozed)
            {
                m_AlertVisible = true;
            }

            int elapsedIntervals = GetElapsedIntervals(elapsed);
            int warningLevel = GetWarningLevel(elapsedIntervals);

            TimeSpan deadline = TimeSpan.FromTicks(
                m_AlertInterval.Ticks * (long)m_AllowedIntervals);

            TimeSpan timeUntilNextAlert;

            if (snoozed)
            {
                timeUntilNextAlert = m_SnoozedUntil - now;
            }
            else
            {
                int nextAlertInterval = 0;

                if (elapsedIntervals < 1)
                {
                    nextAlertInterval = 1;
                }
                else if (warningLevel < 2)
                {
                    nextAlertInterval = m_WarningLevel2Interval;
                }
                else if (warningLevel < 3)
                {
                    nextAlertInterval = m_WarningLevel3Interval;
                }

                if (nextAlertInterval > 0)
                {
                    TimeSpan nextAlertTime = TimeSpan.FromTicks(
                        m_AlertInterval.Ticks * nextAlertInterval);

                    timeUntilNextAlert = nextAlertTime > elapsed
                        ? nextAlertTime - elapsed
                        : TimeSpan.Zero;
                }
                else
                {
                    timeUntilNextAlert = TimeSpan.Zero;
                }
            }

            return new SchedulerSnapshot(
                elapsed,
                deadline > elapsed ? deadline - elapsed : TimeSpan.Zero,
                timeUntilNextAlert,
                elapsedIntervals,
                warningLevel,
                m_AlertVisible,
                snoozed,
                m_AutoSaveAtLimit && elapsed >= deadline);
        }

        /// <summary>
        /// Snoozes the currently visible alert. Snoozing never changes the
        /// schedule start time or the automatic-save deadline.
        /// Returns false if there is no visible alert to snooze.
        /// </summary>
        public bool Snooze(TimeSpan now)
        {
            EnsureConfigured();

            if (!m_AlertVisible)
                return false;

            m_AlertVisible = false;
            m_SnoozedUntil = now + m_SnoozeDuration;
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
            m_AlertVisible = false;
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

            if (intervals > m_AllowedIntervals)
                intervals = m_AllowedIntervals;

            return (int)intervals;
        }

        private int GetWarningLevel(int elapsedIntervals)
        {
            if (elapsedIntervals < 1)
                return 0;

            if (elapsedIntervals >= m_WarningLevel3Interval)
                return 3;

            if (elapsedIntervals >= m_WarningLevel2Interval)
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
        public bool AutoSaveDue { get; private set; }

        public SchedulerSnapshot(
            TimeSpan elapsed,
            TimeSpan timeUntilDeadline,
            TimeSpan timeUntilNextAlert,
            int elapsedIntervals,
            int warningLevel,
            bool alertVisible,
            bool isSnoozed,
            bool autoSaveDue)
        {
            Elapsed = elapsed;
            TimeUntilDeadline = timeUntilDeadline;
            TimeUntilNextAlert = timeUntilNextAlert;
            ElapsedIntervals = elapsedIntervals;
            WarningLevel = warningLevel;
            AlertVisible = alertVisible;
            IsSnoozed = isSnoozed;
            AutoSaveDue = autoSaveDue;
        }
    }
}
