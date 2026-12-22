
using System;
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.Settings;
using Game.SceneFlow;
using Game.Input;
using ActiveSaveScheduler.Systems;

namespace ActiveSaveScheduler
{
    //[FileLocation(nameof(ActiveSaveScheduler))]
    [FileLocation("ModsSettings/ActiveSaveScheduler/ActiveSaveScheduler")]
    [SettingsUITabOrder(kSection, kKeybindingsTab, kSoundsTab, kInfoTab)]
    [SettingsUIGroupOrder(kGeneralGroup, kTimingGroup, kWarningGroup, kAutomationGroup, kSaveGroup, kKeybindingsGroup, kSoundsGroup, kVersionGroup, kInfoGroup)]
    [SettingsUIShowGroupName(kGeneralGroup, kTimingGroup, kWarningGroup, kAutomationGroup, kSaveGroup, kKeybindingsGroup, kSoundsGroup, kVersionGroup, kInfoGroup)]
    public class Setting : ModSetting
    {
        public const string kSection = "Main";
        public const string kInfoTab = "Info";
        public const string kKeybindingsTab = "Keybindings";
        public const string kSoundsTab = "Sounds";
        public const string kInfoGroup = "About Active Save Scheduler";
        public const string kVersionGroup = "About";

        public const string kGeneralGroup = "General";
        public const string kTimingGroup = "Timing";
        public const string kWarningGroup = "Warnings";
        public const string kAutomationGroup = "Scheduler and automation";
        public const string kSaveGroup = "Save button";
        public const string kKeybindingsGroup = "Keybindings";
        public const string kSoundsGroup = "Alarm sounds";

        public const string TogglePanelAction = "TogglePanel";
        public const string SaveKeybindingAction = "Save";
        public const string AutoSaveKeybindingAction = "AutoSave";
        public const string SnoozeKeybindingAction = "Snooze";
        public const string ToggleAlertsAction = "ToggleAlerts";

        public enum AlarmSound
        {
            None = 0,
            DigitalPulse = 1,
            DoubleChime = 2,
            RetroAlarm = 3,
            UrgentBeep = 4
        }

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

        // True when the panel is shown in its minimized (mini) form.
        // Internal state: never shown in the Options UI.
        [SettingsUIHideByCondition(typeof(Setting), nameof(HideInternalState))]
        public bool PanelMinimized { get; set; }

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

        [SettingsUISlider(min = 1, max = 12, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kTimingGroup)]
        public int AllowedIntervals
        {
            get => m_AllowedIntervals;
            set
            {
                int previousValue = m_AllowedIntervals;
                m_AllowedIntervals = Clamp(value, 1, 12);

                if (m_AllowedIntervals < 3)
                {
                    m_WarningLevel2Interval = 1;
                    m_WarningLevel3Interval = 1;
                    return;
                }

                if (m_AllowedIntervals < previousValue)
                {
                    m_WarningLevel3Interval = Math.Min(
                        m_WarningLevel3Interval,
                        m_AllowedIntervals - 1);
                    m_WarningLevel2Interval = Math.Min(
                        m_WarningLevel2Interval,
                        m_WarningLevel3Interval - 1);
                }
                else if (m_AllowedIntervals > previousValue)
                {
                    int increase = m_AllowedIntervals - previousValue;
                    m_WarningLevel3Interval = Math.Min(
                        m_WarningLevel3Interval + increase,
                        m_AllowedIntervals - 1);
                    m_WarningLevel2Interval = Math.Min(
                        m_WarningLevel2Interval + increase,
                        m_WarningLevel3Interval - 1);
                }
            }
        }

        [SettingsUISlider(min = 1, max = 11, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kWarningGroup)]
        public int WarningLevel2Interval
        {
            get => m_WarningLevel2Interval;
            set
            {
                if (m_AllowedIntervals < 3)
                {
                    m_WarningLevel2Interval = 1;
                    return;
                }

                m_WarningLevel2Interval = Clamp(
                    value,
                    1,
                    m_WarningLevel3Interval - 1);
            }
        }

        [SettingsUISlider(min = 1, max = 12, step = 1, scalarMultiplier = 1)]
        [SettingsUISection(kSection, kWarningGroup)]
        public int WarningLevel3Interval
        {
            get => m_WarningLevel3Interval;
            set
            {
                if (m_AllowedIntervals < 3)
                {
                    m_WarningLevel3Interval = 1;
                    return;
                }

                m_WarningLevel3Interval = Clamp(
                    value,
                    m_WarningLevel2Interval + 1,
                    m_AllowedIntervals - 1);
            }
        }

        [SettingsUISection(kSection, kAutomationGroup)]
        public bool AutoSaveAtLimit { get; set; } = true;

        [SettingsUISection(kSection, kAutomationGroup)]
        public bool RestoreAlertsState { get; set; } = true;

        [SettingsUISection(kSection, kSaveGroup)]
        public SaveButtonAction SaveAction { get; set; } =
            SaveButtonAction.OpenSaveGameDialog;

        [SettingsUIKeyboardBinding(BindingKeyboard.Z, TogglePanelAction, ctrl: true, shift: true)]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public ProxyBinding TogglePanelBinding { get; set; }

        [SettingsUIKeyboardBinding(BindingKeyboard.S, SaveKeybindingAction, ctrl: true, shift: true)]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public ProxyBinding SaveBinding { get; set; }

        [SettingsUIKeyboardBinding(BindingKeyboard.S, AutoSaveKeybindingAction, ctrl: true, alt: true)]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public ProxyBinding AutoSaveBinding { get; set; }

        [SettingsUIKeyboardBinding(BindingKeyboard.X, SnoozeKeybindingAction, ctrl: true, shift: true)]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public ProxyBinding SnoozeBinding { get; set; }

        [SettingsUIKeyboardBinding(BindingKeyboard.A, ToggleAlertsAction, ctrl: true, shift: true)]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public ProxyBinding ToggleAlertsBinding { get; set; }

        [SettingsUIButton]
        [SettingsUISection(kSection, kGeneralGroup)]
        public bool ResetMainTab
        {
            set
            {
                if (!value) return;
                AlertsEnabled = true;
                AlertIntervalMinutes = 10;
                SnoozeDurationMinutes = 5;
                AllowedIntervals = 6;
                WarningLevel2Interval = 3;
                WarningLevel3Interval = 5;
                AutoSaveAtLimit = true;
                RestoreAlertsState = true;
                SaveAction = SaveButtonAction.OpenSaveGameDialog;
                ApplyAndSave();
            }
        }

        [SettingsUIButton]
        [SettingsUISection(kKeybindingsTab, kKeybindingsGroup)]
        public bool ResetKeybindingsTab
        {
            set
            {
                if (!value) return;
                ResetKeyBindings();
                ApplyAndSave();
            }
        }

        [SettingsUIButton]
        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public bool ResetSoundsTab
        {
            set
            {
                if (!value) return;
                IntervalAlarmSound = AlarmSound.DigitalPulse;
                SnoozeAlarmSound = AlarmSound.DoubleChime;
                ApplyAndSave();
            }
        }

        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public AlarmSound IntervalAlarmSound { get; set; } = AlarmSound.DigitalPulse;

        [SettingsUIButton]
        [SettingsUIHideByCondition(typeof(Setting), nameof(HideIntervalSoundPreview))]
        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public bool PreviewIntervalAlarm
        {
            set
            {
                if (value)
                    SchedulerUISystem.RequestSoundPreview(IntervalAlarmSound);
            }
        }

        [SettingsUIButton]
        [SettingsUIHideByCondition(typeof(Setting), nameof(HideIntervalSoundStop))]
        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public bool StopIntervalAlarmPreview
        {
            set
            {
                if (value)
                    SchedulerUISystem.StopSoundPreviewRequest(IntervalAlarmSound);
            }
        }

        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public AlarmSound SnoozeAlarmSound { get; set; } = AlarmSound.DoubleChime;

        [SettingsUIButton]
        [SettingsUIHideByCondition(typeof(Setting), nameof(HideSnoozeSoundPreview))]
        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public bool PreviewSnoozeAlarm
        {
            set
            {
                if (value)
                    SchedulerUISystem.RequestSoundPreview(SnoozeAlarmSound);
            }
        }

        [SettingsUIButton]
        [SettingsUIHideByCondition(typeof(Setting), nameof(HideSnoozeSoundStop))]
        [SettingsUISection(kSoundsTab, kSoundsGroup)]
        public bool StopSnoozeAlarmPreview
        {
            set
            {
                if (value)
                    SchedulerUISystem.StopSoundPreviewRequest(SnoozeAlarmSound);
            }
        }

        private bool HideIntervalSoundPreview() =>
            IntervalAlarmSound == AlarmSound.None ||
            SchedulerUISystem.IsAlarmPreviewPlaying(IntervalAlarmSound);

        private bool HideIntervalSoundStop() =>
            !SchedulerUISystem.IsAlarmPreviewPlaying(IntervalAlarmSound);

        private bool HideSnoozeSoundPreview() =>
            SnoozeAlarmSound == AlarmSound.None ||
            SchedulerUISystem.IsAlarmPreviewPlaying(SnoozeAlarmSound);

        private bool HideSnoozeSoundStop() =>
            !SchedulerUISystem.IsAlarmPreviewPlaying(SnoozeAlarmSound);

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
            IntervalAlarmSound = AlarmSound.DigitalPulse;
            SnoozeAlarmSound = AlarmSound.DoubleChime;

            PanelPositionX = UnsetPanelPosition;
            PanelPositionY = UnsetPanelPosition;
            PanelMinimized = false;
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

            m_AllowedIntervals = Clamp(m_AllowedIntervals, 1, 12);

            if (m_AllowedIntervals < 3)
            {
                m_WarningLevel2Interval = 1;
                m_WarningLevel3Interval = 1;
            }
            else
            {
                m_WarningLevel3Interval = Clamp(
                    m_WarningLevel3Interval,
                    2,
                    m_AllowedIntervals - 1);
                m_WarningLevel2Interval = Clamp(
                    m_WarningLevel2Interval,
                    1,
                    m_WarningLevel3Interval - 1);
            }

            bool invalidSound = false;
            if (!Enum.IsDefined(typeof(AlarmSound), IntervalAlarmSound))
            {
                IntervalAlarmSound = AlarmSound.DigitalPulse;
                invalidSound = true;
            }
            if (!Enum.IsDefined(typeof(AlarmSound), SnoozeAlarmSound))
            {
                SnoozeAlarmSound = AlarmSound.DoubleChime;
                invalidSound = true;
            }

            return invalidSound || oldAlert != m_AlertIntervalMinutes ||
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
