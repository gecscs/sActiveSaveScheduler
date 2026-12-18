
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;
using Game.SceneFlow;

namespace ActiveSaveScheduler
{
    //[FileLocation(nameof(ActiveSaveScheduler))]
    [FileLocation("ModsSettings/ActiveSaveScheduler/ActiveSaveScheduler")]
    [SettingsUITabOrder(kSection, kInfoTab)]
    [SettingsUIGroupOrder(kGeneralGroup, kTimingGroup, kWarningGroup, kAutomationGroup, kSaveGroup, kVersionGroup, kInfoGroup)]
    [SettingsUIShowGroupName(kGeneralGroup, kTimingGroup, kWarningGroup, kAutomationGroup, kSaveGroup, kVersionGroup, kInfoGroup)]
    public class Setting : ModSetting
    {
        public const string kSection = "Main";
        public const string kInfoTab = "Info";
        public const string kInfoGroup = "About Active Save Scheduler";
        public const string kVersionGroup = "About";

        public const string kGeneralGroup = "General";
        public const string kTimingGroup = "Timing";
        public const string kWarningGroup = "Warnings";
        public const string kAutomationGroup = "Scheduler and automation";
        public const string kSaveGroup = "Save button";

        public enum SaveButtonAction
        {
            DirectSave = 0,
            OpenSaveGameDialog = 1
        }

        public const int UnsetPanelPosition = int.MinValue;

        private int m_AlertIntervalMinutes = 10;
        private int m_SnoozeDurationMinutes = 5;
        private int m_AllowedIntervals = 6;
        private int m_WarningLevel2Interval = 3;
        private int m_WarningLevel3Interval = 5;

        private bool HideInternalState() => true;

        [SettingsUISection(kSection, kGeneralGroup)]
        public bool AlertsEnabled { get; set; } = true;

        [SettingsUIHideByCondition(typeof(Setting), nameof(HideInternalState))]
        public bool VanillaAutoSaveWasEnabled { get; set; }

        public int PanelPositionX { get; set; } = UnsetPanelPosition;
        public int PanelPositionY { get; set; } = UnsetPanelPosition;

        public bool PanelPositionSet =>
            PanelPositionX != UnsetPanelPosition &&
            PanelPositionY != UnsetPanelPosition;

        [SettingsUISection(kSection, kVersionGroup)]
        public string ModVersion => Mod.Version;

        [SettingsUISection(kInfoTab, kInfoGroup)]
        public string Overview => GetLocalizedInfo(
            "ActiveSaveScheduler.Options.Info.Overview");

        [SettingsUISection(kInfoTab, kInfoGroup)]
        public string Features => GetLocalizedInfo(
            "ActiveSaveScheduler.Options.Info.Features");

        [SettingsUISection(kInfoTab, kInfoGroup)]
        public string GameAndEditor => GetLocalizedInfo(
            "ActiveSaveScheduler.Options.Info.GameAndEditor");

        private static string GetLocalizedInfo(string key)
        {
            if (GameManager.instance != null &&
                GameManager.instance.localizationManager != null)
            {
                string localizedValue;
                if (GameManager.instance.localizationManager.activeDictionary
                        .TryGetValue(key, out localizedValue) &&
                    !string.IsNullOrEmpty(localizedValue))
                {
                    return localizedValue;
                }
            }

            // Keep the localization key visible as a fallback if no translation exists.
            return key;
        }

        public Setting(IMod mod) : base(mod)
        {
        }

        [SettingsUISlider(min = 1, max = 120, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kTimingGroup)]
        public int AlertIntervalMinutes
        {
            get => m_AlertIntervalMinutes;
            set
            {
                m_AlertIntervalMinutes = Clamp(value, 1, 120);

                if (m_SnoozeDurationMinutes > m_AlertIntervalMinutes)
                    m_SnoozeDurationMinutes = m_AlertIntervalMinutes;
            }
        }

        [SettingsUISlider(min = 1, max = 60, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kTimingGroup)]
        public int SnoozeDurationMinutes
        {
            get => m_SnoozeDurationMinutes;
            set
            {
                m_SnoozeDurationMinutes = Clamp(
                    value,
                    1,
                    m_AlertIntervalMinutes);
            }
        }

        [SettingsUISlider(min = 3, max = 12, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kTimingGroup)]
        public int AllowedIntervals
        {
            get => m_AllowedIntervals;
            set
            {
                m_AllowedIntervals = Clamp(value, 3, 12);

                if (m_WarningLevel2Interval >= m_AllowedIntervals)
                    m_WarningLevel2Interval = m_AllowedIntervals - 1;

                if (m_WarningLevel3Interval > m_AllowedIntervals)
                    m_WarningLevel3Interval = m_AllowedIntervals;

                if (m_WarningLevel3Interval <= m_WarningLevel2Interval)
                    m_WarningLevel2Interval = m_WarningLevel3Interval - 1;
            }
        }

        [SettingsUISlider(min = 2, max = 11, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kWarningGroup)]
        public int WarningLevel2Interval
        {
            get => m_WarningLevel2Interval;
            set
            {
                m_WarningLevel2Interval = Clamp(value, 2, m_AllowedIntervals - 1);

                if (m_WarningLevel3Interval <= m_WarningLevel2Interval)
                    m_WarningLevel3Interval = m_WarningLevel2Interval + 1;
            }
        }

        [SettingsUISlider(min = 3, max = 12, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kWarningGroup)]
        public int WarningLevel3Interval
        {
            get => m_WarningLevel3Interval;
            set
            {
                m_WarningLevel3Interval = Clamp(
                    value,
                    m_WarningLevel2Interval + 1,
                    m_AllowedIntervals);

                if (m_WarningLevel2Interval >= m_WarningLevel3Interval)
                    m_WarningLevel2Interval = m_WarningLevel3Interval - 1;
            }
        }

        [SettingsUISection(kSection, kAutomationGroup)]
        public bool AutoSaveAtLimit { get; set; } = true;

        [SettingsUISection(kSection, kAutomationGroup)]
        public bool RestoreAlertsState { get; set; } = true;

        [SettingsUISection(kSection, kSaveGroup)]
        public SaveButtonAction SaveAction { get; set; } =
            SaveButtonAction.OpenSaveGameDialog;

        public override void SetDefaults()
        {
            m_AlertIntervalMinutes = 10;
            m_SnoozeDurationMinutes = 5;
            m_AllowedIntervals = 6;
            m_WarningLevel2Interval = 3;
            m_WarningLevel3Interval = 5;

            AutoSaveAtLimit = true;
            AlertsEnabled = true;
            VanillaAutoSaveWasEnabled = false;
            RestoreAlertsState = true;
            SaveAction = SaveButtonAction.OpenSaveGameDialog;

            PanelPositionX = UnsetPanelPosition;
            PanelPositionY = UnsetPanelPosition;
        }

        public bool ValidateAndNormalize()
        {
            if (m_AlertIntervalMinutes == 0 &&
                m_SnoozeDurationMinutes == 0 &&
                m_AllowedIntervals == 0 &&
                m_WarningLevel2Interval == 0 &&
                m_WarningLevel3Interval == 0)
            {
                SetDefaults();
                return true;
            }

            int oldAlert = m_AlertIntervalMinutes;
            int oldSnooze = m_SnoozeDurationMinutes;
            int oldAllowed = m_AllowedIntervals;
            int oldWarning2 = m_WarningLevel2Interval;
            int oldWarning3 = m_WarningLevel3Interval;

            m_AlertIntervalMinutes = Clamp(m_AlertIntervalMinutes, 1, 120);
            m_SnoozeDurationMinutes = Clamp(
                m_SnoozeDurationMinutes,
                1,
                m_AlertIntervalMinutes);

            m_AllowedIntervals = Clamp(m_AllowedIntervals, 3, 12);
            m_WarningLevel2Interval = Clamp(
                m_WarningLevel2Interval,
                2,
                m_AllowedIntervals - 1);
            m_WarningLevel3Interval = Clamp(
                m_WarningLevel3Interval,
                m_WarningLevel2Interval + 1,
                m_AllowedIntervals);

            return oldAlert != m_AlertIntervalMinutes ||
                   oldSnooze != m_SnoozeDurationMinutes ||
                   oldAllowed != m_AllowedIntervals ||
                   oldWarning2 != m_WarningLevel2Interval ||
                   oldWarning3 != m_WarningLevel3Interval;
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            if (value < minimum)
                return minimum;

            if (value > maximum)
                return maximum;

            return value;
        }
    }
}
