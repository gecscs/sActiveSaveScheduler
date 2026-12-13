
using Colossal.UI.Binding;
using Game;
using Game.UI;
using Unity.Entities;

namespace ActiveSaveScheduler.Systems
{
    /// <summary>
    /// Exposes panel state and scheduler activation to the Cohtml UI.
    /// </summary>
    public sealed partial class SchedulerUISystem : UISystemBase
    {
        private ValueBinding<bool> m_PanelOpenBinding;
        private ValueBinding<int> m_PositionXBinding;
        private ValueBinding<int> m_PositionYBinding;
        private ValueBinding<bool> m_PositionSetBinding;
        private ValueBinding<bool> m_AlertsActiveBinding;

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

            AddBinding(new TriggerBinding(Mod.ModId, "TogglePanel", TogglePanel));
            AddBinding(new TriggerBinding<bool>(Mod.ModId, "SetAlertsEnabled", SetAlertsEnabled));
            AddBinding(new TriggerBinding<int, int>(Mod.ModId, "SetPanelPosition", SetPanelPosition));
        }

        private void TogglePanel()
        {
            m_PanelOpenBinding.Update(!m_PanelOpenBinding.value);
        }

        private void SetAlertsEnabled(bool enabled)
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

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
            m_AlertsActiveBinding?.Update(active);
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

            m_PositionXBinding.Update(x);
            m_PositionYBinding.Update(y);
            m_PositionSetBinding.Update(true);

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
