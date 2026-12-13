using Colossal;
using System.Collections.Generic;

namespace ActiveSaveScheduler.Localization
{
    /// <summary>
    /// English localization source.
    /// Keep translated, user-facing text in localization sources rather than
    /// in settings, scheduler, or UI implementation code.
    /// </summary>
    public sealed class LocaleEN : IDictionarySource
    {
        private readonly Setting m_Setting;

        public LocaleEN(Setting setting)
        {
            m_Setting = setting;
        }

        public IEnumerable<KeyValuePair<string, string>> ReadEntries(
            IList<IDictionaryEntryError> errors,
            Dictionary<string, int> indexCounts)
        {
            return new Dictionary<string, string>
            {
                // Mod and section

                { m_Setting.GetSettingsLocaleID(), "Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.Title", "Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.OpenPanel", "Open Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.ClosePanel", "Close" },
                { m_Setting.GetOptionTabLocaleID(Setting.kSection), "General" },

                // Groups

                { m_Setting.GetOptionGroupLocaleID(Setting.kTimingGroup), "Timing" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kWarningGroup), "Warning escalation" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kAutomationGroup), "Automatic saving" },

                // Timing settings

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlertIntervalMinutes)), "Alert interval (minutes)" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlertIntervalMinutes)),
                    "Time between alert escalation intervals, measured from the last successful save." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.SnoozeDurationMinutes)), "Snooze duration (minutes)" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.SnoozeDurationMinutes)),
                    "How long an alert is dismissed. Snoozing does not delay the automatic-save deadline." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowedIntervals)), "Allowed intervals" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowedIntervals)),
                    "Number of alert intervals allowed before the automatic-save deadline." },

                // Warning thresholds

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.WarningLevel2Interval)), "Warning level 2 starts at interval" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.WarningLevel2Interval)),
                    "The interval at which the warning changes to level 2." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.WarningLevel3Interval)), "Warning level 3 starts at interval" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.WarningLevel3Interval)),
                    "The interval at which the warning changes to level 3." },

                // Automatic saving

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AutoSaveAtLimit)), "Save automatically at the limit" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AutoSaveAtLimit)),
                    "Automatically start a save when the allowed number of intervals has elapsed." },
            };
        }

        public void Unload()
        {
        }
    }
}
