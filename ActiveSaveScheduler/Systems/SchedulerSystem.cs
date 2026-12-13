
using System;
using ActiveSaveScheduler.Scheduling;
using Colossal.Serialization.Entities;
using Game;
using Game.SceneFlow;
using Game.Settings;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    /// <summary>
    /// Owns the lifecycle and game integration of the save scheduler.
    /// </summary>
    public sealed partial class SchedulerSystem : GameSystemBase
    {
        private SaveScheduler m_Scheduler;
        private SchedulerSnapshot m_CurrentSnapshot;
        private Setting m_Setting;
        private bool m_IsActive;

        private bool m_IsChangingVanillaAutoSave;
        private bool m_IsHandlingSettingsApplied;

        private int m_ConfiguredAlertInterval;
        private int m_ConfiguredSnoozeDuration;
        private int m_ConfiguredAllowedIntervals;
        private int m_ConfiguredWarningLevel2;
        private int m_ConfiguredWarningLevel3;
        private bool m_ConfiguredAutoSaveAtLimit;

        public SchedulerSnapshot CurrentSnapshot => m_CurrentSnapshot;
        public bool IsActive => m_IsActive;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_Setting = Mod.Settings;

            if (m_Setting == null)
            {
                Mod.log.Error("SchedulerSystem created before mod settings were initialized.");
                Enabled = false;
                return;
            }

            m_Scheduler = new SaveScheduler();

            GameManager.instance.onGameSaveLoad += OnGameSaveLoad;
            m_Setting.onSettingsApplied += OnSettingsApplied;
            SharedSettings.instance.general.onSettingsApplied += OnVanillaSettingsApplied;
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            StopScheduler();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            if (!mode.IsGameOrEditor())
            {
                StopScheduler();
                return;
            }

            GeneralSettings general = SharedSettings.instance.general;

            if (m_Setting.RestoreAlertsState && m_Setting.AlertsEnabled)
            {
                // Vanilla autosave takes precedence if it is already enabled.
                if (general.autoSave)
                {
                    m_Setting.AlertsEnabled = false;
                    m_Setting.VanillaAutoSaveWasEnabled = false;
                    ApplySettingsWithoutHandlingCallback();
                    StopScheduler();
                    return;
                }

                // Keep the saved vanilla preference from the previous session.
                ActivateAlerts(false);
                return;
            }

            RestoreVanillaAutoSave();
            StopScheduler();
        }

        protected override void OnUpdate()
        {
            if (!m_IsActive ||
                m_Scheduler == null ||
                !GameManager.instance.gameMode.IsGameOrEditor())
                return;

            SchedulerSnapshot previousSnapshot = m_CurrentSnapshot;

            SchedulerSnapshot nextSnapshot = m_Scheduler.Update(GetNow());

            m_CurrentSnapshot = nextSnapshot;

            bool alertBecameVisible =
                nextSnapshot.AlertVisible &&
                (previousSnapshot == null || !previousSnapshot.AlertVisible);

            bool warningEscalated =
                previousSnapshot != null &&
                nextSnapshot.WarningLevel > previousSnapshot.WarningLevel;

            if (alertBecameVisible || warningEscalated)
            {
                OpenPanelForAttention();
            }

            if (m_CurrentSnapshot.AutoSaveDue)
            {
                // Automatic-save execution is handled separately.
            }
        }

        protected override void OnDestroy()
        {
            if (GameManager.instance != null)
                GameManager.instance.onGameSaveLoad -= OnGameSaveLoad;

            if (m_Setting != null)
                m_Setting.onSettingsApplied -= OnSettingsApplied;

            if (SharedSettings.instance != null)
                SharedSettings.instance.general.onSettingsApplied -= OnVanillaSettingsApplied;

            StopScheduler();
            base.OnDestroy();
        }

        /// <summary>
        /// Changes the persisted activation preference.
        /// The settings callback and this method both reconcile runtime state.
        /// </summary>
        public void SetAlertsEnabled(bool enabled)
        {
            if (m_Setting == null ||
                !GameManager.instance.gameMode.IsGameOrEditor())
                return;

            if (m_Setting.AlertsEnabled != enabled)
            {
                m_Setting.AlertsEnabled = enabled;
                m_Setting.ApplyAndSave();
            }

            SynchronizeAlertsState();
        }

        private void SynchronizeAlertsState()
        {
            if (m_Setting == null)
                return;

            if (m_Setting.AlertsEnabled && !m_IsActive)
            {
                ActivateAlerts(true);
            }
            else if (!m_Setting.AlertsEnabled && m_IsActive)
            {
                DeactivateAlerts(true);
            }
        }

        private void ActivateAlerts(bool captureVanillaState)
        {
            if (m_IsActive || m_Setting == null)
                return;

            GeneralSettings general = SharedSettings.instance.general;

            if (captureVanillaState)
            {
                m_Setting.VanillaAutoSaveWasEnabled = general.autoSave;
                ApplySettingsWithoutHandlingCallback();
            }

            if (general.autoSave)
                SetVanillaAutoSave(false);

            ConfigureAndRestart();
        }

        private void DeactivateAlerts(bool restoreVanillaAutoSave)
        {
            StopScheduler();

            if (restoreVanillaAutoSave)
                RestoreVanillaAutoSave();
        }

        private void StopScheduler()
        {
            m_IsActive = false;
            m_CurrentSnapshot = null;
            PublishActiveState(false);
        }

        private void RestoreVanillaAutoSave()
        {
            if (m_Setting == null)
                return;

            GeneralSettings general = SharedSettings.instance.general;
            bool previousState = m_Setting.VanillaAutoSaveWasEnabled;

            m_Setting.VanillaAutoSaveWasEnabled = false;
            ApplySettingsWithoutHandlingCallback();

            if (general.autoSave != previousState)
                SetVanillaAutoSave(previousState);
        }

        private void SetVanillaAutoSave(bool enabled)
        {
            GeneralSettings general = SharedSettings.instance.general;

            if (general.autoSave == enabled)
                return;

            m_IsChangingVanillaAutoSave = true;

            try
            {
                general.autoSave = enabled;
                general.ApplyAndSave();
            }
            finally
            {
                m_IsChangingVanillaAutoSave = false;
            }
        }

        private void OnVanillaSettingsApplied(Game.Settings.Setting setting)
        {
            if (m_IsChangingVanillaAutoSave || !m_IsActive)
                return;

            GeneralSettings general = SharedSettings.instance.general;

            if (setting != general || !general.autoSave)
                return;

            // The player independently enabled vanilla autosave.
            // Vanilla takes ownership; do not restore an older preference.
            m_Setting.AlertsEnabled = false;
            m_Setting.VanillaAutoSaveWasEnabled = false;

            ApplySettingsWithoutHandlingCallback();
            DeactivateAlerts(false);
        }

        private void OnGameSaveLoad(
            string saveName,
            string previewUri,
            bool start,
            bool success)
        {
            if (start || !success || !m_IsActive || m_Scheduler == null)
                return;

            TimeSpan now = GetNow();
            m_Scheduler.OnSuccessfulSave(now);
            m_CurrentSnapshot = m_Scheduler.Update(now);
        }

        private void OnSettingsApplied(Game.Settings.Setting setting)
        {
            if (setting != m_Setting || m_IsHandlingSettingsApplied)
                return;

            m_IsHandlingSettingsApplied = true;

            try
            {
                // Activation changes from Mod Options are handled here.
                SynchronizeAlertsState();

                // Timing changes restart the schedule only when it is active.
                if (m_IsActive &&
                    m_Scheduler != null &&
                    SchedulingSettingsChanged())
                {
                    ConfigureAndRestart();
                }
            }
            finally
            {
                m_IsHandlingSettingsApplied = false;
            }
        }

        private void ApplySettingsWithoutHandlingCallback()
        {
            bool previousHandlingState = m_IsHandlingSettingsApplied;
            m_IsHandlingSettingsApplied = true;

            try
            {
                m_Setting.ApplyAndSave();
            }
            finally
            {
                m_IsHandlingSettingsApplied = previousHandlingState;
            }
        }

        private bool SchedulingSettingsChanged()
        {
            return m_ConfiguredAlertInterval != m_Setting.AlertIntervalMinutes ||
                   m_ConfiguredSnoozeDuration != m_Setting.SnoozeDurationMinutes ||
                   m_ConfiguredAllowedIntervals != m_Setting.AllowedIntervals ||
                   m_ConfiguredWarningLevel2 != m_Setting.WarningLevel2Interval ||
                   m_ConfiguredWarningLevel3 != m_Setting.WarningLevel3Interval ||
                   m_ConfiguredAutoSaveAtLimit != m_Setting.AutoSaveAtLimit;
        }

        private void ConfigureAndRestart()
        {
            TimeSpan now = GetNow();

            m_Scheduler.Configure(m_Setting, now);
            m_CurrentSnapshot = m_Scheduler.Update(now);
            m_IsActive = true;

            m_ConfiguredAlertInterval = m_Setting.AlertIntervalMinutes;
            m_ConfiguredSnoozeDuration = m_Setting.SnoozeDurationMinutes;
            m_ConfiguredAllowedIntervals = m_Setting.AllowedIntervals;
            m_ConfiguredWarningLevel2 = m_Setting.WarningLevel2Interval;
            m_ConfiguredWarningLevel3 = m_Setting.WarningLevel3Interval;
            m_ConfiguredAutoSaveAtLimit = m_Setting.AutoSaveAtLimit;

            PublishActiveState(true);
        }

        private void PublishActiveState(bool active)
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.SetAlertsActive(active);
        }

        private static TimeSpan GetNow() =>
            TimeSpan.FromSeconds(UnityEngine.Time.realtimeSinceStartup);

        private void OpenPanelForAttention()
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.OpenPanel();
        }
    }
}
