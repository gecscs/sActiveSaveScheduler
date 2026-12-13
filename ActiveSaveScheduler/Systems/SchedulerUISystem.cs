
using ActiveSaveScheduler.Scheduling;
using Colossal.UI.Binding;
using Game;
using Game.Settings;
using Game.UI;
using System;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    public sealed partial class SchedulerUISystem : UISystemBase
    {
        private ValueBinding<bool> m_PanelOpenBinding;
        private ValueBinding<int> m_PositionXBinding;
        private ValueBinding<int> m_PositionYBinding;
        private ValueBinding<bool> m_PositionSetBinding;
        private ValueBinding<bool> m_AlertsActiveBinding;
        private ValueBinding<bool> m_AutoSaveActiveBinding;

        private ValueBinding<int> m_ElapsedSecondsBinding;
        private ValueBinding<int> m_TimeUntilDeadlineSecondsBinding;
        private ValueBinding<int> m_TimeUntilNextAlertSecondsBinding;
        private ValueBinding<int> m_WarningLevelBinding;
        private ValueBinding<bool> m_AlertVisibleBinding;
        private ValueBinding<bool> m_IsSnoozedBinding;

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

            m_ElapsedSecondsBinding = AddValueBinding("ElapsedSeconds", -1);
            m_TimeUntilDeadlineSecondsBinding = AddValueBinding("TimeUntilDeadlineSeconds", -1);
            m_TimeUntilNextAlertSecondsBinding = AddValueBinding("TimeUntilNextAlertSeconds", -1);
            m_WarningLevelBinding = AddValueBinding("WarningLevel", 0);
            m_AlertVisibleBinding = AddValueBinding("AlertVisible", false);
            m_IsSnoozedBinding = AddValueBinding("IsSnoozed", false);

            AddBinding(new TriggerBinding(Mod.ModId, "TogglePanel", TogglePanel));
            AddBinding(new TriggerBinding<bool>(Mod.ModId, "SetAlertsEnabled", SetAlertsEnabled));
            AddBinding(new TriggerBinding<int, int>(Mod.ModId, "SetPanelPosition", SetPanelPosition));
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            // Always publish the actual vanilla autosave setting,
            // regardless of whether the scheduler is active.
            UpdateBinding(
                m_AutoSaveActiveBinding,
                SharedSettings.instance.general.autoSave);

            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                PublishEmptySnapshot();
                return;
            }

            SchedulerSystem scheduler =
                world.GetExistingSystemManaged<SchedulerSystem>();

            if (scheduler == null || !scheduler.IsActive ||
                scheduler.CurrentSnapshot == null)
            {
                PublishEmptySnapshot();
                return;
            }

            SchedulerSnapshot snapshot = scheduler.CurrentSnapshot;

            UpdateBinding(m_ElapsedSecondsBinding, ToElapsedSeconds(snapshot.Elapsed));
            UpdateBinding(m_TimeUntilDeadlineSecondsBinding,
                ToRemainingSeconds(snapshot.TimeUntilDeadline));
            UpdateBinding(m_TimeUntilNextAlertSecondsBinding,
                ToRemainingSeconds(snapshot.TimeUntilNextAlert));
            UpdateBinding(m_WarningLevelBinding, snapshot.WarningLevel);
            UpdateBinding(m_AlertVisibleBinding, snapshot.AlertVisible);
            UpdateBinding(m_IsSnoozedBinding, snapshot.IsSnoozed);
        }

        private void PublishEmptySnapshot()
        {
            UpdateBinding(m_ElapsedSecondsBinding, -1);
            UpdateBinding(m_TimeUntilDeadlineSecondsBinding, -1);
            UpdateBinding(m_TimeUntilNextAlertSecondsBinding, -1);
            UpdateBinding(m_WarningLevelBinding, 0);
            UpdateBinding(m_AlertVisibleBinding, false);
            UpdateBinding(m_IsSnoozedBinding, false);
        }

        private static int ToElapsedSeconds(TimeSpan value)
        {
            if (value <= TimeSpan.Zero) return 0;
            return (int)Math.Min(int.MaxValue, Math.Floor(value.TotalSeconds));
        }

        private static int ToRemainingSeconds(TimeSpan value)
        {
            if (value <= TimeSpan.Zero) return 0;
            return (int)Math.Min(int.MaxValue, Math.Ceiling(value.TotalSeconds));
        }

        private static void UpdateBinding<T>(ValueBinding<T> binding, T value)
        {
            if (binding != null && !Equals(binding.value, value))
                binding.Update(value);
        }

        private void TogglePanel()
        {
            m_PanelOpenBinding.Update(!m_PanelOpenBinding.value);
        }

        private void SetAlertsEnabled(bool enabled)
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;

            SchedulerSystem scheduler =
                world.GetExistingSystemManaged<SchedulerSystem>();

            if (scheduler == null)
            {
                Mod.log.Error("SchedulerSystem is unavailable; Alerts activation could not be changed.");
                return;
            }

            scheduler.SetAlertsEnabled(enabled);
        }

        public void SetAlertsActive(bool active)
        {
            UpdateBinding(m_AlertsActiveBinding, active);
        }

        public void OpenPanel()
        {
            UpdateBinding(m_PanelOpenBinding, true);
        }

        private void SetPanelPosition(int x, int y)
        {
            Setting setting = Mod.Settings;
            if (setting == null) return;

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
