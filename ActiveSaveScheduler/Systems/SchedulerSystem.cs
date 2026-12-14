
using System;
using System.Threading.Tasks;
using ActiveSaveScheduler.Scheduling;
using Colossal.Serialization.Entities;
using Game;
using Game.SceneFlow;
using Game.Settings;
using Game.UI.Editor;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    /// <summary>
    /// Owns the lifecycle and game integration of the save scheduler.
    /// </summary>
    public sealed partial class SchedulerSystem : GameSystemBase
    {
        private static readonly TimeSpan AutoSaveRetryDelay =
            TimeSpan.FromSeconds(60);

        private SaveScheduler m_Scheduler;
        private SchedulerSnapshot m_CurrentSnapshot;
        private Setting m_Setting;
        private bool m_IsActive;
        private bool m_IsEditorMode;
        private SchedulerEditorTool m_EditorTool;

        private bool m_IsChangingVanillaAutoSave;
        private bool m_IsHandlingSettingsApplied;
        private bool m_SaveInProgress;
        private TimeSpan m_NextAutoSaveAttemptAt;

        private int m_ConfiguredAlertInterval;
        private int m_ConfiguredSnoozeDuration;
        private int m_ConfiguredAllowedIntervals;
        private int m_ConfiguredWarningLevel2;
        private int m_ConfiguredWarningLevel3;
        private bool m_ConfiguredAutoSaveAtLimit;

        public SchedulerSnapshot CurrentSnapshot => m_CurrentSnapshot;
        public bool IsActive => m_IsActive;
        public bool IsEditorMode => m_IsEditorMode;
        public bool SaveInProgress => m_SaveInProgress;
        public SchedulerEditorTool EditorTool => m_EditorTool;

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
            UnregisterEditorTool();

            m_IsEditorMode = mode == GameMode.Editor;
            StopScheduler();

            if (m_IsEditorMode)
                RegisterEditorTool();
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            m_IsEditorMode = mode == GameMode.Editor;

            if (!mode.IsGameOrEditor())
            {
                StopScheduler();
                return;
            }

            // In Editor, ActiveSaveScheduler is reminder-only. Do not change
            // vanilla autosave settings or enter the game's save pipeline.
            if (m_IsEditorMode)
            {
                if (m_Setting.RestoreAlertsState && m_Setting.AlertsEnabled)
                    ActivateAlerts(false);
                else
                    StopScheduler();

                return;
            }

            GeneralSettings general = SharedSettings.instance.general;

            // Vanilla autosave takes precedence whenever both systems
            // are configured as active when the game finishes loading.
            // This check must not depend on RestoreAlertsState.
            if (general.autoSave && m_Setting.AlertsEnabled)
            {
                m_Setting.AlertsEnabled = false;
                m_Setting.VanillaAutoSaveWasEnabled = false;

                ApplySettingsWithoutHandlingCallback();
                StopScheduler();
                return;
            }

            if (m_Setting.RestoreAlertsState && m_Setting.AlertsEnabled)
            {
                // Vanilla autosave is already known to be disabled here.
                // Keep the saved vanilla preference from the previous session.
                ActivateAlerts(false);
                return;
            }

            RestoreVanillaAutoSave();
            StopScheduler();
        }

        private void RegisterEditorTool()
        {
            if (m_EditorTool != null)
                return;

            EditorToolUISystem editorToolUISystem =
                World.GetOrCreateSystemManaged<EditorToolUISystem>();

            IEditorTool[] tools = editorToolUISystem.tools;
            if (tools == null)
                tools = Array.Empty<IEditorTool>();

            for (int i = 0; i < tools.Length; i++)
            {
                if (tools[i].id == SchedulerEditorTool.ToolId)
                {
                    Mod.log.Info("An Editor tool with the Active Save Scheduler ID is already registered; skipping duplicate registration.");
                    return;
                }
            }

            m_EditorTool = new SchedulerEditorTool(World);
            Array.Resize(ref tools, tools.Length + 1);
            tools[tools.Length - 1] = m_EditorTool;
            editorToolUISystem.tools = tools;

            Mod.log.Info("Registered the Active Save Scheduler Editor toolbar tool.");
        }

        private void UnregisterEditorTool()
        {
            if (m_EditorTool == null)
                return;

            EditorToolUISystem editorToolUISystem =
                World.GetExistingSystemManaged<EditorToolUISystem>();

            if (editorToolUISystem != null)
            {
                if (editorToolUISystem.activeTool == m_EditorTool)
                    editorToolUISystem.activeTool = null;

                IEditorTool[] tools = editorToolUISystem.tools;
                if (tools != null)
                {
                    int index = Array.IndexOf(tools, m_EditorTool);
                    if (index >= 0)
                    {
                        IEditorTool[] updatedTools = new IEditorTool[tools.Length - 1];
                        if (index > 0)
                            Array.Copy(tools, 0, updatedTools, 0, index);
                        if (index < tools.Length - 1)
                        {
                            Array.Copy(
                                tools,
                                index + 1,
                                updatedTools,
                                index,
                                tools.Length - index - 1);
                        }

                        editorToolUISystem.tools = updatedTools;
                    }
                }
            }
            else
            {
                m_EditorTool.active = false;
            }

            m_EditorTool = null;
        }

        protected override void OnUpdate()
        {
            if (!m_IsActive ||
                m_Scheduler == null ||
                !GameManager.instance.gameMode.IsGameOrEditor())
                return;

            TimeSpan now = GetNow();
            SchedulerSnapshot previousSnapshot = m_CurrentSnapshot;
            SchedulerSnapshot nextSnapshot = m_Scheduler.Update(now);

            m_CurrentSnapshot = nextSnapshot;

            bool alertBecameVisible =
                nextSnapshot.AlertVisible &&
                (previousSnapshot == null || !previousSnapshot.AlertVisible);

            bool newAlertInterval =
                previousSnapshot != null &&
                nextSnapshot.ElapsedIntervals > previousSnapshot.ElapsedIntervals;

            bool snoozeExpired =
                previousSnapshot != null &&
                previousSnapshot.IsSnoozed &&
                !nextSnapshot.IsSnoozed;

            bool warningEscalated =
                previousSnapshot != null &&
                nextSnapshot.WarningLevel > previousSnapshot.WarningLevel;

            if (alertBecameVisible ||
                newAlertInterval ||
                snoozeExpired ||
                warningEscalated)
            {
                OpenPanelForAttention();
            }

            if (!m_IsEditorMode &&
                nextSnapshot.AutoSaveDue &&
                !m_SaveInProgress &&
                now >= m_NextAutoSaveAttemptAt)
            {
                StartSave(automatic: true);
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

            UnregisterEditorTool();
            StopScheduler();
            base.OnDestroy();
        }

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

        /// <summary>
        /// Starts a manual save using the game's native autosave pipeline.
        /// Manual saves remain available when alerts are inactive.
        /// </summary>
        public void SaveNow()
        {
            if (m_IsEditorMode ||
                GameManager.instance.gameMode != GameMode.Game)
                return;

            StartSave(automatic: false);
        }

        /// <summary>
        /// Snoozes the currently available reminder and closes the panel.
        /// The scheduler's elapsed time and deadline are not changed.
        /// </summary>
        public void SnoozeAlert()
        {
            if (!m_IsActive || m_Scheduler == null)
                return;

            TimeSpan now = GetNow();

            if (!m_Scheduler.Snooze(now))
                return;

            m_CurrentSnapshot = m_Scheduler.Update(now);

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.ClosePanel();
        }

        private void StartSave(bool automatic)
        {
            if (m_IsEditorMode ||
                GameManager.instance.gameMode != GameMode.Game ||
                m_SaveInProgress)
                return;

            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
            {
                Mod.log.Error("Cannot start save because the game world is unavailable.");
                ScheduleAutoSaveRetry(automatic);
                return;
            }

            AutoSaveSystem autoSaveSystem =
                world.GetExistingSystemManaged<AutoSaveSystem>();

            if (autoSaveSystem == null)
            {
                Mod.log.Error("Cannot start save because AutoSaveSystem is unavailable.");
                ScheduleAutoSaveRetry(automatic);
                return;
            }

            m_SaveInProgress = true;
            PerformSaveAsync(autoSaveSystem, automatic);
        }

        private async void PerformSaveAsync(
            AutoSaveSystem autoSaveSystem,
            bool automatic)
        {
            try
            {
                await autoSaveSystem.PerformAutoSave(
                    SharedSettings.instance.general);
            }
            catch (Exception exception)
            {
                Mod.log.Error($"Save operation failed: {exception}");
            }
            finally
            {
                m_SaveInProgress = false;

                // A successful save resets the scheduler in OnGameSaveLoad.
                // If the deadline is still due here, the operation did not
                // complete successfully and must be retried later.
                if (automatic &&
                    m_IsActive &&
                    m_CurrentSnapshot != null &&
                    m_CurrentSnapshot.AutoSaveDue)
                {
                    ScheduleAutoSaveRetry(true);
                }
            }
        }

        private void ScheduleAutoSaveRetry(bool automatic)
        {
            if (automatic)
                m_NextAutoSaveAttemptAt = GetNow() + AutoSaveRetryDelay;
        }

        private void SynchronizeAlertsState()
        {
            if (m_Setting == null)
                return;

            if (m_Setting.AlertsEnabled && !m_IsActive)
            {
                ActivateAlerts(!m_IsEditorMode);
            }
            else if (!m_Setting.AlertsEnabled && m_IsActive)
            {
                DeactivateAlerts(!m_IsEditorMode);
            }
        }

        private void ActivateAlerts(bool captureVanillaState)
        {
            if (m_IsActive || m_Setting == null)
                return;

            GeneralSettings general = SharedSettings.instance.general;

            if (captureVanillaState && !m_IsEditorMode)
            {
                m_Setting.VanillaAutoSaveWasEnabled = general.autoSave;
                ApplySettingsWithoutHandlingCallback();
            }

            if (!m_IsEditorMode && general.autoSave)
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
            m_NextAutoSaveAttemptAt = TimeSpan.Zero;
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
            if (m_IsEditorMode || m_IsChangingVanillaAutoSave || !m_IsActive)
                return;

            GeneralSettings general = SharedSettings.instance.general;

            if (setting != general || !general.autoSave)
                return;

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
            if (m_IsEditorMode || start || !success || !m_IsActive || m_Scheduler == null)
                return;

            TimeSpan now = GetNow();
            m_Scheduler.OnSuccessfulSave(now);
            m_CurrentSnapshot = m_Scheduler.Update(now);
            m_NextAutoSaveAttemptAt = TimeSpan.Zero;
        }

        private void OnSettingsApplied(Game.Settings.Setting setting)
        {
            if (setting != m_Setting || m_IsHandlingSettingsApplied)
                return;

            m_IsHandlingSettingsApplied = true;

            try
            {
                SynchronizeAlertsState();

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

            m_Scheduler.Configure(m_Setting, now, m_IsEditorMode);
            m_CurrentSnapshot = m_Scheduler.Update(now);
            m_IsActive = true;
            m_NextAutoSaveAttemptAt = TimeSpan.Zero;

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
