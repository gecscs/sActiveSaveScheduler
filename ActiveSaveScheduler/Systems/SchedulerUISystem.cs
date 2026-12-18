
using ActiveSaveScheduler.Scheduling;
using Colossal.UI.Binding;
using Game;
using Game.Settings;
using Game.SceneFlow;
using Game.UI;
using Game.UI.Editor;
using Game.UI.InGame;
using System;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    public sealed partial class SchedulerUISystem : UISystemBase
    {
        public override GameMode gameMode
        {
            get { return GameMode.GameOrEditor; }
        }
        private ValueBinding<bool> m_PanelOpenBinding;
        private ValueBinding<int> m_PositionXBinding;
        private ValueBinding<int> m_PositionYBinding;
        private ValueBinding<bool> m_PositionSetBinding;
        private ValueBinding<bool> m_AlertsActiveBinding;
        private ValueBinding<bool> m_AutoSaveActiveBinding;
        private ValueBinding<bool> m_SaveInProgressBinding;
        private ValueBinding<bool> m_EditorModeBinding;

        private ValueBinding<int> m_AlertIntervalMinutesBinding;
        private ValueBinding<int> m_SnoozeDurationMinutesBinding;
        private ValueBinding<int> m_AllowedIntervalsBinding;
        private ValueBinding<bool> m_AutoSaveAtLimitBinding;

        private ValueBinding<int> m_ElapsedSecondsBinding;
        private ValueBinding<int> m_TimeUntilDeadlineSecondsBinding;
        private ValueBinding<int> m_TimeUntilNextAlertSecondsBinding;
        private ValueBinding<int> m_WarningLevelBinding;
        private ValueBinding<bool> m_AlertVisibleBinding;
        private ValueBinding<bool> m_IsSnoozedBinding;
        private ValueBinding<bool> m_CanSnoozeBinding;

        protected override void OnCreate()
        {
            base.OnCreate();

            Setting setting = Mod.Settings;

            if (setting == null)
            {
                Mod.log.Error("SchedulerUISystem created before mod settings were initialized.");
                Enabled = false;
                return;
            }

            m_PanelOpenBinding = AddValueBinding("PanelOpen", false);
            m_PositionXBinding = AddValueBinding("PanelPositionX", setting.PanelPositionX);
            m_PositionYBinding = AddValueBinding("PanelPositionY", setting.PanelPositionY);
            m_PositionSetBinding = AddValueBinding("PanelPositionSet", setting.PanelPositionSet);
            m_AlertsActiveBinding = AddValueBinding("AlertsActive", setting.AlertsEnabled);

            m_AutoSaveActiveBinding = AddValueBinding(
                "AutoSaveActive",
                SharedSettings.instance.general.autoSave);

            m_SaveInProgressBinding = AddValueBinding("SaveInProgress", false);
            m_EditorModeBinding = AddValueBinding(
                "EditorMode",
                GameManager.instance.gameMode == GameMode.Editor);

            m_AlertIntervalMinutesBinding = AddValueBinding(
                "AlertIntervalMinutes",
                setting.AlertIntervalMinutes);

            m_SnoozeDurationMinutesBinding = AddValueBinding(
                "SnoozeDurationMinutes",
                setting.SnoozeDurationMinutes);

            m_AllowedIntervalsBinding = AddValueBinding(
                "AllowedIntervals",
                setting.AllowedIntervals);

            m_AutoSaveAtLimitBinding = AddValueBinding(
                "AutoSaveAtLimit",
                setting.AutoSaveAtLimit);

            m_ElapsedSecondsBinding = AddValueBinding("ElapsedSeconds", -1);
            m_TimeUntilDeadlineSecondsBinding = AddValueBinding("TimeUntilDeadlineSeconds", -1);
            m_TimeUntilNextAlertSecondsBinding = AddValueBinding("TimeUntilNextAlertSeconds", -1);
            m_WarningLevelBinding = AddValueBinding("WarningLevel", 0);
            m_AlertVisibleBinding = AddValueBinding("AlertVisible", false);
            m_IsSnoozedBinding = AddValueBinding("IsSnoozed", false);
            m_CanSnoozeBinding = AddValueBinding("CanSnooze", false);

            AddBinding(new TriggerBinding(Mod.ModId, "TogglePanel", TogglePanel));
            AddBinding(new TriggerBinding(Mod.ModId, "ClosePanel", ClosePanel));
            AddBinding(new TriggerBinding<bool>(Mod.ModId, "SetAlertsEnabled", SetAlertsEnabled));
            AddBinding(new TriggerBinding<int, int>(Mod.ModId, "SetPanelPosition", SetPanelPosition));

            AddBinding(new TriggerBinding<int>(
                Mod.ModId, "SetAlertIntervalMinutes", SetAlertIntervalMinutes));

            AddBinding(new TriggerBinding<int>(
                Mod.ModId, "SetSnoozeDurationMinutes", SetSnoozeDurationMinutes));

            AddBinding(new TriggerBinding<int>(
                Mod.ModId, "SetAllowedIntervals", SetAllowedIntervals));

            AddBinding(new TriggerBinding<bool>(
                Mod.ModId, "SetAutoSaveAtLimit", SetAutoSaveAtLimit));

            AddBinding(new TriggerBinding(Mod.ModId, "SaveNow", SaveNow));
            AddBinding(new TriggerBinding(Mod.ModId, "TestOpenSaveGameScreen", TestOpenSaveGameScreen));
            AddBinding(new TriggerBinding(Mod.ModId, "SnoozeAlert", SnoozeAlert));
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            UpdateBinding(
                m_EditorModeBinding,
                GameManager.instance.gameMode == GameMode.Editor);

            Setting setting = Mod.Settings;

            if (setting != null)
            {
                UpdateBinding(
                    m_AutoSaveActiveBinding,
                    SharedSettings.instance.general.autoSave);

                UpdateBinding(m_AlertIntervalMinutesBinding, setting.AlertIntervalMinutes);
                UpdateBinding(m_SnoozeDurationMinutesBinding, setting.SnoozeDurationMinutes);
                UpdateBinding(m_AllowedIntervalsBinding, setting.AllowedIntervals);
                UpdateBinding(m_AutoSaveAtLimitBinding, setting.AutoSaveAtLimit);
            }

            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
            {
                PublishEmptySnapshot();
                UpdateBinding(m_SaveInProgressBinding, false);
                return;
            }

            SchedulerSystem scheduler =
                world.GetExistingSystemManaged<SchedulerSystem>();

            if (scheduler == null)
            {
                PublishEmptySnapshot();
                UpdateBinding(m_SaveInProgressBinding, false);
                return;
            }

            UpdateBinding(m_SaveInProgressBinding, scheduler.SaveInProgress);

            if (!scheduler.IsActive || scheduler.CurrentSnapshot == null)
            {
                PublishEmptySnapshot();
                return;
            }

            SchedulerSnapshot snapshot = scheduler.CurrentSnapshot;

            UpdateBinding(m_ElapsedSecondsBinding, ToElapsedSeconds(snapshot.Elapsed));
            UpdateBinding(
                m_TimeUntilDeadlineSecondsBinding,
                ToRemainingSeconds(snapshot.TimeUntilDeadline));

            UpdateBinding(
                m_TimeUntilNextAlertSecondsBinding,
                ToRemainingSeconds(snapshot.TimeUntilNextAlert));

            UpdateBinding(m_WarningLevelBinding, snapshot.WarningLevel);
            UpdateBinding(m_AlertVisibleBinding, snapshot.AlertVisible);
            UpdateBinding(m_IsSnoozedBinding, snapshot.IsSnoozed);
            UpdateBinding(m_CanSnoozeBinding, snapshot.CanSnooze);
        }

        private void PublishEmptySnapshot()
        {
            UpdateBinding(m_ElapsedSecondsBinding, -1);
            UpdateBinding(m_TimeUntilDeadlineSecondsBinding, -1);
            UpdateBinding(m_TimeUntilNextAlertSecondsBinding, -1);
            UpdateBinding(m_WarningLevelBinding, 0);
            UpdateBinding(m_AlertVisibleBinding, false);
            UpdateBinding(m_IsSnoozedBinding, false);
            UpdateBinding(m_CanSnoozeBinding, false);
        }

        private static int ToElapsedSeconds(TimeSpan value)
        {
            if (value <= TimeSpan.Zero)
                return 0;

            return (int)Math.Min(int.MaxValue, Math.Floor(value.TotalSeconds));
        }

        private static int ToRemainingSeconds(TimeSpan value)
        {
            if (value <= TimeSpan.Zero)
                return 0;

            return (int)Math.Min(int.MaxValue, Math.Ceiling(value.TotalSeconds));
        }

        private static void UpdateBinding<T>(ValueBinding<T> binding, T value)
        {
            if (binding != null && !Equals(binding.value, value))
                binding.Update(value);
        }

        private void TogglePanel()
        {
            if (m_PanelOpenBinding.value)
                ClosePanel();
            else
                OpenPanel();
        }

        public void ClosePanel()
        {
            UpdateBinding(m_PanelOpenBinding, false);

            if (GameManager.instance.gameMode != GameMode.Editor)
                return;

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
                return;

            SchedulerSystem scheduler = world.GetExistingSystemManaged<SchedulerSystem>();
            EditorToolUISystem editorToolUISystem =
                world.GetExistingSystemManaged<EditorToolUISystem>();

            if (scheduler?.EditorTool != null &&
                editorToolUISystem?.activeTool == scheduler.EditorTool)
            {
                editorToolUISystem.activeTool = null;
            }
        }

        public void SetPanelOpenFromEditorTool(bool open)
        {
            UpdateBinding(m_PanelOpenBinding, open);
        }

        private void SaveNow()
        {
            if (GameManager.instance.gameMode != GameMode.Game)
                return;

            SchedulerSystem scheduler = GetSchedulerSystem();
            scheduler?.SaveNow();
        }

        /// <summary>
        /// Diagnostic test for opening the game's native Save Game screen
        /// without transitioning to the Main Menu. This does not initiate a save.
        /// </summary>
        private void TestOpenSaveGameScreen()
        {
            if (GameManager.instance.gameMode != GameMode.Game)
            {
                Mod.log.Info("The native Save Game screen test is only available in Game mode.");
                return;
            }

            GameScreenUISystem gameScreenSystem =
                World.GetExistingSystemManaged<GameScreenUISystem>();

            if (gameScreenSystem == null)
            {
                Mod.log.Error("Cannot test the native Save Game screen: GameScreenUISystem is unavailable.");
                return;
            }

            GameScreenUISystem.GameScreen previousScreen =
                gameScreenSystem.activeScreen;

            Mod.log.Info(
                $"Testing native Save Game screen. Current screen: {previousScreen}; menu active: {gameScreenSystem.isMenuActive}.");

            gameScreenSystem.SetScreen(
                GameScreenUISystem.GameScreen.SaveGame);

            Mod.log.Info(
                $"Native Save Game screen request completed. Active screen is now: {gameScreenSystem.activeScreen}; menu active: {gameScreenSystem.isMenuActive}.");
        }

        private void SnoozeAlert()
        {
            SchedulerSystem scheduler = GetSchedulerSystem();
            scheduler?.SnoozeAlert();
        }

        private SchedulerSystem GetSchedulerSystem()
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return null;

            SchedulerSystem scheduler =
                world.GetExistingSystemManaged<SchedulerSystem>();

            if (scheduler == null)
                Mod.log.Error("SchedulerSystem is unavailable.");

            return scheduler;
        }

        private void SetAlertsEnabled(bool enabled)
        {
            SchedulerSystem scheduler = GetSchedulerSystem();
            scheduler?.SetAlertsEnabled(enabled);
        }

        private void SetAlertIntervalMinutes(int value)
        {
            Setting setting = Mod.Settings;

            if (setting == null)
                return;

            int previousValue = setting.AlertIntervalMinutes;
            setting.AlertIntervalMinutes = value;

            if (setting.AlertIntervalMinutes != previousValue)
                setting.ApplyAndSave();
        }

        private void SetSnoozeDurationMinutes(int value)
        {
            Setting setting = Mod.Settings;

            if (setting == null)
                return;

            int previousValue = setting.SnoozeDurationMinutes;
            setting.SnoozeDurationMinutes = value;

            if (setting.SnoozeDurationMinutes != previousValue)
                setting.ApplyAndSave();
        }

        private void SetAllowedIntervals(int value)
        {
            Setting setting = Mod.Settings;

            if (setting == null)
                return;

            int previousValue = setting.AllowedIntervals;
            int previousWarningLevel2 = setting.WarningLevel2Interval;
            int previousWarningLevel3 = setting.WarningLevel3Interval;

            setting.AllowedIntervals = value;

            if (setting.AllowedIntervals != previousValue ||
                setting.WarningLevel2Interval != previousWarningLevel2 ||
                setting.WarningLevel3Interval != previousWarningLevel3)
            {
                setting.ApplyAndSave();
            }
        }

        private void SetAutoSaveAtLimit(bool value)
        {
            if (GameManager.instance.gameMode != GameMode.Game)
                return;

            Setting setting = Mod.Settings;

            if (setting == null || setting.AutoSaveAtLimit == value)
                return;

            setting.AutoSaveAtLimit = value;
            setting.ApplyAndSave();
        }

        public void SetAlertsActive(bool active)
        {
            UpdateBinding(m_AlertsActiveBinding, active);
        }

        public void OpenPanel()
        {
            UpdateBinding(m_PanelOpenBinding, true);

            if (GameManager.instance.gameMode != GameMode.Editor)
                return;

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
                return;

            SchedulerSystem scheduler = world.GetExistingSystemManaged<SchedulerSystem>();
            EditorToolUISystem editorToolUISystem =
                world.GetExistingSystemManaged<EditorToolUISystem>();

            if (scheduler?.EditorTool != null &&
                editorToolUISystem != null &&
                editorToolUISystem.activeTool != scheduler.EditorTool)
            {
                editorToolUISystem.activeTool = scheduler.EditorTool;
            }
        }

        private void SetPanelPosition(int x, int y)
        {
            Setting setting = Mod.Settings;

            if (setting == null)
                return;

            if (setting.PanelPositionSet &&
                setting.PanelPositionX == x &&
                setting.PanelPositionY == y)
                return;

            setting.PanelPositionX = x;
            setting.PanelPositionY = y;

            UpdateBinding(m_PositionXBinding, x);
            UpdateBinding(m_PositionYBinding, y);
            UpdateBinding(m_PositionSetBinding, true);

            setting.ApplyAndSave();
        }

        private ValueBinding<T> AddValueBinding<T>(string name, T initialValue)
        {
            ValueBinding<T> binding = new(Mod.ModId, name, initialValue);
            AddBinding(binding);
            return binding;
        }
    }
}
