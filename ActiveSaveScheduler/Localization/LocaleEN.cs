
using Colossal;
using System.Collections.Generic;
using ActiveSaveScheduler.Systems;

namespace ActiveSaveScheduler.Localization
{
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
                { m_Setting.GetSettingsLocaleID(), "Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.Title", "Active Save Scheduler" },
                { $"Editor.TOOL[{SchedulerEditorTool.ToolId}]", "Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.OpenPanel", "Open Active Save Scheduler" },
                { "ActiveSaveScheduler.UI.ClosePanel", "Close" },
                { m_Setting.GetOptionTabLocaleID(Setting.kSection), "General" },

                { m_Setting.GetOptionGroupLocaleID(Setting.kGeneralGroup), "General" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kTimingGroup), "Timing" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kWarningGroup), "Warning escalation" },
                { m_Setting.GetOptionGroupLocaleID(Setting.kAutomationGroup), "Scheduler and automation" },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlertsEnabled)), "Enable Alerts" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlertsEnabled)),
                    "Enable or disable the mod's reminder alerts. In regular game mode, activating alerts also temporarily disables vanilla autosave and restores its previous state when alerts are deactivated." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AlertIntervalMinutes)), "Alert interval (minutes)" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AlertIntervalMinutes)),
                    "Time between reminder intervals, measured from activation or the last successful game save." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.SnoozeDurationMinutes)), "Snooze duration (minutes)" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.SnoozeDurationMinutes)),
                    "How long the current reminder is dismissed. Snoozing does not reset or extend the alert cycle." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AllowedIntervals)), "Allowed intervals" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AllowedIntervals)),
                    "Number of alert intervals before the highest warning level is reached." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.WarningLevel2Interval)), "Warning level 2 starts at interval" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.WarningLevel2Interval)),
                    "The interval at which the warning changes to level 2." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.WarningLevel3Interval)), "Warning level 3 starts at interval" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.WarningLevel3Interval)),
                    "The interval at which the warning changes to level 3." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.AutoSaveAtLimit)), "Save automatically at the limit" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.AutoSaveAtLimit)),
                    "Automatically start a save when the allowed number of intervals has elapsed." },

                { m_Setting.GetOptionLabelLocaleID(nameof(Setting.RestoreAlertsState)), "Restore Alerts state on game load" },
                { m_Setting.GetOptionDescLocaleID(nameof(Setting.RestoreAlertsState)),
                    "When enabled, Alerts resume in the state they were in during the previous session. When disabled, Alerts start deactivated whenever a game is loaded." },

                { "ActiveSaveScheduler.UI.ActivateAlerts", "Activate Alerts" },
                { "ActiveSaveScheduler.UI.DeactivateAlerts", "Deactivate Alerts" },
                { "ActiveSaveScheduler.UI.StatusActive", "Alerts active" },
                { "ActiveSaveScheduler.UI.StatusInactive", "Alerts inactive" },
                { "ActiveSaveScheduler.UI.Elapsed", "Time since last save" },
                { "ActiveSaveScheduler.UI.TimeUntilLimit", "Time until limit" },
                { "ActiveSaveScheduler.UI.NextAlert", "Next alert" },
                { "ActiveSaveScheduler.UI.AlertAvailable", "An alert is ready" },
                { "ActiveSaveScheduler.UI.Snoozed", "Alerts snoozed" },

                { "ActiveSaveScheduler.UI.CurrentCycle", "Current cycle elapsed time" },
                { "ActiveSaveScheduler.UI.ExpandTimers", "Show time until limit and next alert" },
                { "ActiveSaveScheduler.UI.CollapseTimers", "Hide additional timers" },
                { "ActiveSaveScheduler.UI.Settings", "Settings" },
                { "ActiveSaveScheduler.UI.CloseSettings", "Close settings" },
                { "ActiveSaveScheduler.UI.Save", "Save" },
                { "ActiveSaveScheduler.UI.Snooze", "Snooze" },
                { "ActiveSaveScheduler.UI.Saving", "Saving" },
                { "ActiveSaveScheduler.UI.VanillaAutoSaveOn", "autosave: On" },
                { "ActiveSaveScheduler.UI.VanillaAutoSaveOff", "autosave: Off" },

                { "ActiveSaveScheduler.UI.SettingsAlertInterval", "Alert interval" },
                { "ActiveSaveScheduler.UI.SettingsSnoozeDuration", "Snooze duration" },
                { "ActiveSaveScheduler.UI.SettingsAllowedIntervals", "Allowed intervals" },
                { "ActiveSaveScheduler.UI.SettingsAutoSaveAtLimit", "Automatic save at limit" },
                { "ActiveSaveScheduler.UI.SettingsMinutes", "min" },
                { "ActiveSaveScheduler.UI.SettingsIntervalsUnit", "intervals" },
                { "ActiveSaveScheduler.UI.SettingsDecrease", "Decrease value" },
                { "ActiveSaveScheduler.UI.SettingsIncrease", "Increase value" },
                { "ActiveSaveScheduler.UI.SettingsOn", "On" },
                { "ActiveSaveScheduler.UI.SettingsOff", "Off" },
            };
        }

        public void Unload()
        {
        }
    }
}
