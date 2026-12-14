
using System.IO;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Colossal.UI;
using Game;
using Game.Modding;
using Game.SceneFlow;
using ActiveSaveScheduler.Localization;
using ActiveSaveScheduler.Systems;

namespace ActiveSaveScheduler
{
    public class Mod : IMod
    {
        public const string ModId = "ActiveSaveScheduler";
        public const string Version = "1.0.0";

        public static ILog log = LogManager
            .GetLogger($"{nameof(ActiveSaveScheduler)}")
            .SetShowsErrorsInUI(false);

        private Setting m_Setting;

        public static Setting Settings { get; private set; }

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(
                this, out var asset))
            {
                log.Info($"Current mod asset at {asset.path}");

                string modDirectory = Path.GetDirectoryName(asset.path);
                var uiSystem = UIManager.defaultUISystem;

                //if (uiSystem != null && !string.IsNullOrEmpty(modDirectory))
                //{
                //    uiSystem.AddHostLocation(
                //        ModId,
                //        modDirectory,
                //        false);

                //    log.Info($"Registered UI host '{ModId}' at {modDirectory}");
                //}
                //else
                //{
                //    log.Error("Could not register the UI host: UI system or mod directory is unavailable.");
                //}
            }
            else
            {
                log.Error("Could not locate the mod executable asset.");
            }

            m_Setting = new Setting(this);

            GameManager.instance.localizationManager.AddSource(
                "en-US",
                new LocaleEN(m_Setting));

            AssetDatabase.global.LoadSettings(
                nameof(ActiveSaveScheduler),
                m_Setting,
                new Setting(this));

            if (m_Setting.ValidateAndNormalize())
                m_Setting.ApplyAndSave();

            Settings = m_Setting;
            m_Setting.RegisterInOptionsUI();

            updateSystem.UpdateAt<SchedulerSystem>(SystemUpdatePhase.MainLoop);

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            world.GetOrCreateSystemManaged<SchedulerUISystem>();
            updateSystem.UpdateAt<SchedulerUISystem>(SystemUpdatePhase.UIUpdate);

            log.Info("ActiveSaveScheduler loaded.");
        }

        public void OnDispose()
        {
            log.Info(nameof(OnDispose));

            if (m_Setting != null)
            {
                m_Setting.UnregisterInOptionsUI();
                m_Setting = null;
            }

            Settings = null;
        }
    }
}
