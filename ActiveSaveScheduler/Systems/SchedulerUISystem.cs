
using ActiveSaveScheduler.Scheduling;
using Colossal.UI.Binding;
using Colossal.IO.AssetDatabase;
using Game;
using Game.Settings;
using Game.SceneFlow;
using Game.UI;
using Game.UI.Editor;
using Game.UI.InGame;
using Game.UI.Menu;
using Game.Assets;
using Game.Input;
using Game.Effects;
using UnityEngine;
using System.Reflection;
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
        private ValueBinding<bool> m_PanelMinimizedBinding;
        private ValueBinding<bool> m_PanelExpandedForAlertBinding;

        // True when an alarm replaced the visible mini panel with the full
        // panel, so the mini panel is brought back after a snooze or a save.
        private bool m_ReturnToMini;
        private ValueBinding<int> m_PositionXBinding;
        private ValueBinding<int> m_PositionYBinding;
        private ValueBinding<bool> m_PositionSetBinding;
        private ValueBinding<bool> m_AlertsActiveBinding;
        private ValueBinding<bool> m_AutoSaveActiveBinding;
        private ValueBinding<bool> m_SaveInProgressBinding;
        private ValueBinding<bool> m_AutoSaveButtonInProgressBinding;
        private ValueBinding<bool> m_SaveButtonInProgressBinding;
        private ValueBinding<bool> m_EditorModeBinding;

        private ValueBinding<int> m_AlertIntervalMinutesBinding;
        private ValueBinding<int> m_SnoozeDurationMinutesBinding;
        private ValueBinding<int> m_AllowedIntervalsBinding;
        private ValueBinding<bool> m_AutoSaveAtLimitBinding;
        private ValueBinding<int> m_SaveActionBinding;

        private ProxyAction m_TogglePanelAction;
        private ProxyAction m_SaveKeyAction;
        private ProxyAction m_AutoSaveKeyAction;
        private ProxyAction m_SnoozeKeyAction;
        private ProxyAction m_ToggleAlertsKeyAction;
        private bool m_KeybindActionsRegistered;
        private bool m_KeybindWarningLogged;


        private ValueBinding<int> m_ElapsedSecondsBinding;
        private ValueBinding<int> m_TimeUntilDeadlineSecondsBinding;
        private ValueBinding<int> m_TimeUntilNextAlertSecondsBinding;
        private ValueBinding<int> m_WarningLevelBinding;
        private ValueBinding<bool> m_AlertVisibleBinding;
        private ValueBinding<bool> m_IsSnoozedBinding;
        private ValueBinding<bool> m_CanSnoozeBinding;

        private bool m_SaveDialogOpen;
        private bool m_SaveDialogSaveInProgress;
        private bool m_NativeSaveInProgress;
        private bool m_DirectSaveRequested;
        private bool m_SaveButtonInProgress;
        private int m_SaveDialogPauseMenuFrames;
        private GameScreenUISystem.GameScreen m_SaveDialogReturnScreen;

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
            m_PanelMinimizedBinding = AddValueBinding("PanelMinimized", setting.PanelMinimized);
            m_PanelExpandedForAlertBinding = AddValueBinding("PanelExpandedForAlert", false);
            m_PositionXBinding = AddValueBinding("PanelPositionX", setting.PanelPositionX);
            m_PositionYBinding = AddValueBinding("PanelPositionY", setting.PanelPositionY);
            m_PositionSetBinding = AddValueBinding("PanelPositionSet", setting.PanelPositionSet);
            m_AlertsActiveBinding = AddValueBinding("AlertsActive", setting.AlertsEnabled);

            m_AutoSaveActiveBinding = AddValueBinding(
                "AutoSaveActive",
                SharedSettings.instance.general.autoSave);

            m_SaveInProgressBinding = AddValueBinding("SaveInProgress", false);
            m_AutoSaveButtonInProgressBinding = AddValueBinding("AutoSaveButtonInProgress", false);
            m_SaveButtonInProgressBinding = AddValueBinding("SaveButtonInProgress", false);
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

            m_SaveActionBinding = AddValueBinding(
                "SaveAction",
                (int)setting.SaveAction);

            RegisterKeybindActions(setting);

            m_ElapsedSecondsBinding = AddValueBinding("ElapsedSeconds", -1);
            m_TimeUntilDeadlineSecondsBinding = AddValueBinding("TimeUntilDeadlineSeconds", -1);
            m_TimeUntilNextAlertSecondsBinding = AddValueBinding("TimeUntilNextAlertSeconds", -1);
            m_WarningLevelBinding = AddValueBinding("WarningLevel", 0);
            m_AlertVisibleBinding = AddValueBinding("AlertVisible", false);
            m_IsSnoozedBinding = AddValueBinding("IsSnoozed", false);
            m_CanSnoozeBinding = AddValueBinding("CanSnooze", false);

            AddBinding(new TriggerBinding(Mod.ModId, "TogglePanel", TogglePanel));
            AddBinding(new TriggerBinding(Mod.ModId, "ClosePanel", ClosePanel));
            AddBinding(new TriggerBinding(Mod.ModId, "MinimizePanel", () => SetPanelMinimized(true)));
            AddBinding(new TriggerBinding(Mod.ModId, "MaximizePanel", () => SetPanelMinimized(false)));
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
            AddBinding(new TriggerBinding(Mod.ModId, "DirectSave", DirectSave));
            AddBinding(new TriggerBinding(Mod.ModId, "OpenSaveGameDialog", OpenSaveGameDialog));
            AddBinding(new TriggerBinding(Mod.ModId, "SnoozeAlert", SnoozeAlert));

            GameManager.instance.onGameSaveLoad += OnGameSaveLoad;
        }

        protected override void OnDestroy()
        {
            GameManager.instance.onGameSaveLoad -= OnGameSaveLoad;
            StopAlarmSound();
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();
            UpdateSaveDialogNavigation();
            RegisterPendingAlarmClips();
            Mod.RegisterKeybindingsIfReady();

            if (!m_KeybindActionsRegistered && Mod.Settings != null)
                RegisterKeybindActions(Mod.Settings);

            ProcessKeybindActions();

            UpdateBinding(
                m_EditorModeBinding,
                GameManager.instance.gameMode == GameMode.Editor);

            Setting setting = Mod.Settings;

            if (setting != null)
            {
                if (!setting.AlertsEnabled)
                    StopAlarmSound();

                UpdateBinding(
                    m_AutoSaveActiveBinding,
                    SharedSettings.instance.general.autoSave);

                UpdateBinding(m_AlertIntervalMinutesBinding, setting.AlertIntervalMinutes);
                UpdateBinding(m_SnoozeDurationMinutesBinding, setting.SnoozeDurationMinutes);
                UpdateBinding(m_AllowedIntervalsBinding, setting.AllowedIntervals);
                UpdateBinding(m_AutoSaveAtLimitBinding, setting.AutoSaveAtLimit);
                UpdateBinding(m_SaveActionBinding, (int)setting.SaveAction);
            }

            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
            {
                PublishEmptySnapshot();
                UpdateBinding(m_SaveInProgressBinding, false);
                UpdateBinding(m_AutoSaveButtonInProgressBinding, false);
                UpdateBinding(m_SaveButtonInProgressBinding, false);
                return;
            }

            SchedulerSystem scheduler =
                world.GetExistingSystemManaged<SchedulerSystem>();

            if (scheduler == null)
            {
                PublishEmptySnapshot();
                UpdateBinding(m_SaveInProgressBinding, false);
                UpdateBinding(m_AutoSaveButtonInProgressBinding, false);
                UpdateBinding(m_SaveButtonInProgressBinding, false);
                return;
            }

            if (scheduler.SaveInProgress)
                StopAlarmSound();

            UpdateBinding(
                m_SaveInProgressBinding,
                scheduler.SaveInProgress || m_NativeSaveInProgress);
            UpdateBinding(
                m_AutoSaveButtonInProgressBinding,
                scheduler.SaveInProgress);
            UpdateBinding(
                m_SaveButtonInProgressBinding,
                m_SaveButtonInProgress);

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

            ProcessAlarmTransitions(snapshot, setting);
        }

        private void RegisterKeybindActions(Setting setting)
        {
            if (setting == null || InputManager.instance == null)
                return;

            // Match Civil Engineer's native ModSetting pattern: retrieve actions
            // through ModSetting.GetAction(actionName), then explicitly enable them.
            ProxyAction togglePanel = EnsureKeybindAction(
                setting.GetAction(Setting.TogglePanelAction), Setting.TogglePanelAction);
            ProxyAction save = EnsureKeybindAction(
                setting.GetAction(Setting.SaveKeybindingAction), Setting.SaveKeybindingAction);
            ProxyAction autoSave = EnsureKeybindAction(
                setting.GetAction(Setting.AutoSaveKeybindingAction), Setting.AutoSaveKeybindingAction);
            ProxyAction snooze = EnsureKeybindAction(
                setting.GetAction(Setting.SnoozeKeybindingAction), Setting.SnoozeKeybindingAction);
            ProxyAction toggleAlerts = EnsureKeybindAction(
                setting.GetAction(Setting.ToggleAlertsAction), Setting.ToggleAlertsAction);

            if (togglePanel == null || save == null || autoSave == null ||
                snooze == null || toggleAlerts == null)
            {
                if (!m_KeybindWarningLogged)
                {
                    Mod.log.Warn("Active Save Scheduler keybinding actions are not available yet; registration will be retried.");
                    m_KeybindWarningLogged = true;
                }
                return;
            }

            m_TogglePanelAction = togglePanel;
            m_SaveKeyAction = save;
            m_AutoSaveKeyAction = autoSave;
            m_SnoozeKeyAction = snooze;
            m_ToggleAlertsKeyAction = toggleAlerts;
            m_KeybindActionsRegistered = true;
            Mod.log.Info("Active Save Scheduler keybinding actions are enabled.");
        }

        private ProxyAction EnsureKeybindAction(ProxyAction action, string actionName)
        {
            if (action == null)
                return null;

            if (!action.shouldBeEnabled)
                action.shouldBeEnabled = true;

            return action;
        }

        private void ProcessKeybindActions()
        {
            if (!m_KeybindActionsRegistered || GameManager.instance == null ||
                !GameManager.instance.gameMode.IsGameOrEditor() ||
                GameManager.instance.isGameLoading)
            {
                return;
            }

            if (m_TogglePanelAction?.WasReleasedThisFrame() == true)
                TogglePanel();

            // Save and Auto-Save are Game-only: never from the Editor.
            bool isGameMode = GameManager.instance.gameMode == GameMode.Game;

            if (isGameMode && m_SaveKeyAction?.WasReleasedThisFrame() == true)
                InvokeSaveButtonAction();
            if (isGameMode && m_AutoSaveKeyAction?.WasReleasedThisFrame() == true)
                SaveNow();
            if (m_SnoozeKeyAction?.WasReleasedThisFrame() == true)
                SnoozeAlert();
            if (m_ToggleAlertsKeyAction?.WasReleasedThisFrame() == true && Mod.Settings != null)
                SetAlertsEnabled(!Mod.Settings.AlertsEnabled);
        }

        private void InvokeSaveButtonAction()
        {
            if (Mod.Settings == null || GameManager.instance.gameMode != GameMode.Game)
                return;

            if (Mod.Settings.SaveAction == Setting.SaveButtonAction.DirectSave)
                DirectSave();
            else
                OpenSaveGameDialog();
        }

        private void PublishEmptySnapshot()
        {
            m_PreviousSoundSnapshot = null;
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
            m_ReturnToMini = false;
            UpdateBinding(m_PanelExpandedForAlertBinding, false);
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

            if (!open)
            {
                m_ReturnToMini = false;
                UpdateBinding(m_PanelExpandedForAlertBinding, false);
            }
        }

        /// <summary>
        /// Switches between the normal and the minimized panel. This is the
        /// user's choice: it persists and cancels any pending return to mini.
        /// </summary>
        private void SetPanelMinimized(bool minimized)
        {
            m_ReturnToMini = false;
            UpdateBinding(m_PanelExpandedForAlertBinding, false);
            UpdateBinding(m_PanelMinimizedBinding, minimized);

            Setting setting = Mod.Settings;

            if (setting == null || setting.PanelMinimized == minimized)
                return;

            setting.PanelMinimized = minimized;
            setting.ApplyAndSave();
        }

        /// <summary>
        /// An alarm keeps an already-visible mini panel in place. Otherwise,
        /// the full panel is shown as before.
        /// </summary>
        public void OpenPanelForAttention()
        {
            bool panelOpen = m_PanelOpenBinding.value;
            bool miniVisible =
                panelOpen &&
                m_PanelMinimizedBinding.value &&
                !m_PanelExpandedForAlertBinding.value;

            if (miniVisible)
            {
                m_ReturnToMini = true;
                return;
            }

            if (!panelOpen)
                m_ReturnToMini = false;

            if (m_PanelMinimizedBinding.value)
                UpdateBinding(m_PanelExpandedForAlertBinding, true);

            OpenPanelCore();
        }

        /// <summary>
        /// Snooze returns to an existing mini panel; otherwise the panel closes.
        /// </summary>
        public void OnAlertSnoozed()
        {
            bool miniVisible =
                m_PanelOpenBinding.value &&
                m_PanelMinimizedBinding.value &&
                !m_PanelExpandedForAlertBinding.value;

            if (m_ReturnToMini || miniVisible)
                ReturnToMini();
            else
                ClosePanel();
        }

        /// <summary>
        /// A successful save: back to the mini panel if it was open before
        /// the alarm, otherwise the panel stays as it is.
        /// </summary>
        public void OnSaveCompleted()
        {
            if (m_ReturnToMini)
                ReturnToMini();
        }

        private void ReturnToMini()
        {
            m_ReturnToMini = false;
            UpdateBinding(m_PanelExpandedForAlertBinding, false);
        }

        private void SaveNow()
        {
            if (GameManager.instance.gameMode != GameMode.Game)
                return;

            StopAlarmSound();
            SchedulerSystem scheduler = GetSchedulerSystem();
            scheduler?.SaveNow();
        }

        /// <summary>
        /// Saves immediately using the first available city-name iteration,
        /// while delegating the actual operation to the game's native save handler.
        /// </summary>
        private void DirectSave()
        {
            if (GameManager.instance.gameMode != GameMode.Game ||
                m_NativeSaveInProgress ||
                m_SaveDialogOpen)
            {
                return;
            }

            SchedulerSystem scheduler = GetSchedulerSystem();
            if (scheduler != null && scheduler.SaveInProgress)
                return;

            StopAlarmSound();

            try
            {
                MenuUISystem menuSystem =
                    World.GetExistingSystemManaged<MenuUISystem>();

                if (menuSystem == null)
                {
                    Mod.log.Error("Cannot perform Direct Save: MenuUISystem is unavailable.");
                    return;
                }

                SaveInfo saveInfo = menuSystem.GetSaveInfo(autoSave: false);
                string cityName = string.IsNullOrWhiteSpace(saveInfo.cityName)
                    ? "SaveGame"
                    : saveInfo.cityName.Trim();

                var targetDatabase = MenuHelpers.GetSanitizedCloudTarget(
                    SharedSettings.instance.userState.lastCloudTarget).db;

                string saveName = GetNextAvailableSaveName(
                    targetDatabase,
                    cityName);

                // The native Save Game dialog's SafeSaveGame path expects a
                // preview texture supplied by the open dialog. Calling it while
                // the dialog is closed produces a null preview texture inside
                // GameManager.Save. Use the native QuickSave pipeline instead:
                // it creates and captures its own RenderTexture, builds native
                // SaveInfo metadata, handles the destination, and queues the save.
                // We replace its proposed name with the unused city-name iteration
                // selected above, so this does not overwrite the previous save.
                const BindingFlags flags =
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

                FieldInfo lastSaveNameField = typeof(MenuUISystem).GetField(
                    "m_LastSaveNameBinding", flags);
                FieldInfo lastSelectedCloudTargetField = typeof(MenuUISystem).GetField(
                    "m_LastSelectedCloudTarget", flags);
                MethodInfo quickSaveHandler = typeof(MenuUISystem).GetMethod(
                    "SafeQuickSave", flags);

                if (lastSaveNameField == null ||
                    lastSelectedCloudTargetField == null ||
                    quickSaveHandler == null)
                {
                    Mod.log.Error(
                        "Cannot perform Direct Save: one or more native QuickSave members were not found.");
                    return;
                }

                ValueBinding<string> lastSaveNameBinding =
                    lastSaveNameField.GetValue(menuSystem) as ValueBinding<string>;
                if (lastSaveNameBinding == null)
                {
                    Mod.log.Error(
                        "Cannot perform Direct Save: native last-save-name binding is unavailable.");
                    return;
                }

                string selectedCloudTarget = SharedSettings.instance.userState.lastCloudTarget;
                lastSaveNameBinding.Update(saveName);
                lastSelectedCloudTargetField.SetValue(menuSystem, selectedCloudTarget);

                // SafeQuickSave queues QuickSave(), which creates/captures the
                // preview render target itself. This avoids the null preview
                // texture from MenuUISystem.SaveGame when no dialog is open.
                m_DirectSaveRequested = true;
                quickSaveHandler.Invoke(menuSystem, null);
                Mod.log.Info($"Direct Save requested with filename '{saveName}'.");
            }
            catch (Exception exception)
            {
                m_DirectSaveRequested = false;
                Mod.log.Error(
                    $"Direct Save failed before the native save could start: {exception}");
            }
        }

        private static string GetNextAvailableSaveName(
            ILocalAssetDatabase database,
            string cityName)
        {
            if (!SaveNameExists(database, cityName))
                return cityName;

            for (int iteration = 2; iteration < int.MaxValue; iteration++)
            {
                string candidate = $"{cityName} {iteration}";
                if (!SaveNameExists(database, candidate))
                    return candidate;
            }

            throw new InvalidOperationException(
                "No available save-name iteration could be found.");
        }

        private static bool SaveNameExists(
            ILocalAssetDatabase database,
            string saveName)
        {
            return database.Exists<PackageAsset>(
                SaveHelpers.GetAssetDataPath<SaveGameMetadata>(database, saveName),
                out PackageAsset existingAsset);
        }

        /// <summary>
        /// Opens the native in-game Save Game screen and remembers the screen
        /// to return to when the dialog is dismissed or its save operation ends.
        /// </summary>
        private void OpenSaveGameDialog()
        {
            if (GameManager.instance.gameMode != GameMode.Game)
                return;

            StopAlarmSound();
            GameScreenUISystem gameScreenSystem =
                World.GetExistingSystemManaged<GameScreenUISystem>();

            if (gameScreenSystem == null)
            {
                Mod.log.Error("Cannot open the native Save Game screen: GameScreenUISystem is unavailable.");
                return;
            }

            GameScreenUISystem.GameScreen currentScreen =
                gameScreenSystem.activeScreen;

            if (currentScreen == GameScreenUISystem.GameScreen.SaveGame)
                return;

            m_SaveDialogReturnScreen = currentScreen;
            m_SaveDialogOpen = true;
            m_SaveDialogSaveInProgress = false;
            m_SaveDialogPauseMenuFrames = 0;

            Mod.log.Info(
                $"Opening native Save Game screen. Return screen: {m_SaveDialogReturnScreen}.");

            gameScreenSystem.SetScreen(
                GameScreenUISystem.GameScreen.SaveGame);
        }

        private void UpdateSaveDialogNavigation()
        {
            if (!m_SaveDialogOpen)
                return;

            if (GameManager.instance.gameMode != GameMode.Game)
            {
                ClearSaveDialogNavigation();
                return;
            }

            GameScreenUISystem gameScreenSystem =
                World.GetExistingSystemManaged<GameScreenUISystem>();

            if (gameScreenSystem == null)
            {
                ClearSaveDialogNavigation();
                return;
            }

            GameScreenUISystem.GameScreen activeScreen =
                gameScreenSystem.activeScreen;

            if (activeScreen == GameScreenUISystem.GameScreen.SaveGame)
            {
                m_SaveDialogPauseMenuFrames = 0;
                return;
            }

            if (activeScreen == GameScreenUISystem.GameScreen.PauseMenu)
            {
                if (m_SaveDialogSaveInProgress)
                    return;

                // Allow the native save callback to signal the start of a save
                // before interpreting PauseMenu as a Back-button dismissal.
                m_SaveDialogPauseMenuFrames++;
                if (m_SaveDialogPauseMenuFrames < 2)
                    return;

                RestoreSaveDialogReturnScreen(gameScreenSystem);
                return;
            }

            if (activeScreen == m_SaveDialogReturnScreen)
            {
                ClearSaveDialogNavigation();
                return;
            }

            // Do not override a different screen if the player navigates
            // elsewhere while the native Save Game screen is open.
            ClearSaveDialogNavigation();
        }

        private void OnGameSaveLoad(
            string name,
            string previewUri,
            bool start,
            bool success)
        {
            m_NativeSaveInProgress = start;

            if (start)
                StopAlarmSound();

            if (start)
            {
                if (m_DirectSaveRequested || m_SaveDialogOpen)
                {
                    m_SaveButtonInProgress = true;
                    m_DirectSaveRequested = false;
                }
            }
            else
            {
                m_SaveButtonInProgress = false;
            }

            if (!m_SaveDialogOpen)
                return;

            GameScreenUISystem gameScreenSystem =
                World.GetExistingSystemManaged<GameScreenUISystem>();

            if (start)
            {
                if (gameScreenSystem != null &&
                    gameScreenSystem.activeScreen == GameScreenUISystem.GameScreen.PauseMenu)
                {
                    m_SaveDialogSaveInProgress = true;
                }

                return;
            }

            if (!m_SaveDialogSaveInProgress)
                return;

            m_SaveDialogSaveInProgress = false;

            if (gameScreenSystem != null &&
                gameScreenSystem.activeScreen == GameScreenUISystem.GameScreen.PauseMenu)
            {
                RestoreSaveDialogReturnScreen(gameScreenSystem);
            }
        }

        private void RestoreSaveDialogReturnScreen(
            GameScreenUISystem gameScreenSystem)
        {
            GameScreenUISystem.GameScreen returnScreen =
                m_SaveDialogReturnScreen;

            ClearSaveDialogNavigation();

            if (gameScreenSystem.activeScreen ==
                GameScreenUISystem.GameScreen.PauseMenu &&
                returnScreen != GameScreenUISystem.GameScreen.SaveGame)
            {
                Mod.log.Info(
                    $"Returning from native Save Game screen to {returnScreen}.");
                gameScreenSystem.SetScreen(returnScreen);
            }
        }

        private void ClearSaveDialogNavigation()
        {
            m_SaveDialogOpen = false;
            m_SaveDialogSaveInProgress = false;
            m_SaveDialogPauseMenuFrames = 0;
        }

        private void SnoozeAlert()
        {
            StopAlarmSound();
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
            if (!enabled)
                StopAlarmSound();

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
            // Opened by the user: use the chosen mode (normal or mini).
            m_ReturnToMini = false;
            UpdateBinding(m_PanelExpandedForAlertBinding, false);

            OpenPanelCore();
        }

        private void OpenPanelCore()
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
