using System;
using ActiveSaveScheduler.Scheduling;
using Colossal.Serialization.Entities;
using Game;
using Game.SceneFlow;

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

        private int m_ConfiguredAlertInterval;
        private int m_ConfiguredSnoozeDuration;
        private int m_ConfiguredAllowedIntervals;
        private int m_ConfiguredWarningLevel2;
        private int m_ConfiguredWarningLevel3;
        private bool m_ConfiguredAutoSaveAtLimit;

        public SchedulerSnapshot CurrentSnapshot => m_CurrentSnapshot;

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
        }

        protected override void OnGamePreload(Purpose purpose, GameMode mode)
        {
            m_IsActive = false;
            m_CurrentSnapshot = null;
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            if (!mode.IsGameOrEditor())
            {
                m_IsActive = false;
                m_CurrentSnapshot = null;
                return;
            }

            ConfigureAndRestart();
        }

        protected override void OnUpdate()
        {
            if (!m_IsActive || m_Scheduler == null ||
                !GameManager.instance.gameMode.IsGameOrEditor())
                return;

            m_CurrentSnapshot = m_Scheduler.Update(GetNow());
        }

        protected override void OnDestroy()
        {
            if (GameManager.instance != null)
                GameManager.instance.onGameSaveLoad -= OnGameSaveLoad;
            if (m_Setting != null)
                m_Setting.onSettingsApplied -= OnSettingsApplied;

            m_IsActive = false;
            m_CurrentSnapshot = null;
            base.OnDestroy();
        }

        private void OnGameSaveLoad(string saveName, string previewUri, bool start, bool success)
        {
            if (start || !success || !m_IsActive || m_Scheduler == null)
                return;

            TimeSpan now = GetNow();
            m_Scheduler.OnSuccessfulSave(now);
            m_CurrentSnapshot = m_Scheduler.Update(now);
        }

        private void OnSettingsApplied(Game.Settings.Setting setting)
        {
            if (!m_IsActive || m_Scheduler == null || setting != m_Setting ||
                !SchedulingSettingsChanged())
                return;

            ConfigureAndRestart();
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
        }

        private static TimeSpan GetNow() =>
            TimeSpan.FromSeconds(UnityEngine.Time.realtimeSinceStartup);
    }
}
