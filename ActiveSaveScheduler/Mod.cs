
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Colossal.UI;
using Game;
using Game.Modding;
using Game.SceneFlow;
using Game.Input;
using ActiveSaveScheduler.Localization;
using ActiveSaveScheduler.Systems;

namespace ActiveSaveScheduler
{
    public class Mod : IMod
    {
        public const string ModId = "ActiveSaveScheduler";
        public const string Version = "0.9.2";

        public static ILog log = LogManager
            .GetLogger($"{nameof(ActiveSaveScheduler)}")
            .SetShowsErrorsInUI(false);

        private Setting m_Setting;
        private string m_ModDirectory;

        public static Setting Settings { get; private set; }
        private static bool s_KeybindingsRegistered;

        public static void RegisterKeybindingsIfReady()
        {
            if (s_KeybindingsRegistered || Settings == null || InputManager.instance == null)
                return;

            try
            {
                Settings.RegisterKeyBindings();
                s_KeybindingsRegistered = true;
                log.Info("Active Save Scheduler keybindings registered.");
            }
            catch (System.Exception exception)
            {
                log.Error($"Failed to register Active Save Scheduler keybindings: {exception}");
            }
        }

        public void OnLoad(UpdateSystem updateSystem)
        {
            log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(
                this, out var asset))
            {
                log.Info($"Current mod asset at {asset.path}");

                m_ModDirectory = Path.GetDirectoryName(asset.path);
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

            LocaleJsonLoader.RegisterAll(m_Setting);


            AssetDatabase.global.LoadSettings(
                nameof(ActiveSaveScheduler),
                m_Setting,
                new Setting(this));

            if (m_Setting.ValidateAndNormalize())
                m_Setting.ApplyAndSave();

            Settings = m_Setting;
            m_Setting.RegisterInOptionsUI();
            RegisterKeybindingsIfReady();

            updateSystem.UpdateAt<SchedulerSystem>(SystemUpdatePhase.MainLoop);

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            world.GetOrCreateSystemManaged<SchedulerUISystem>();
            updateSystem.UpdateAt<SchedulerUISystem>(SystemUpdatePhase.UIUpdate);

            if (!string.IsNullOrEmpty(m_ModDirectory))
                GameManager.instance.StartCoroutine(LoadAlarmSounds());
            else
                log.Error("Cannot load alarm sounds because the mod directory is unavailable.");

            log.Info("ActiveSaveScheduler loaded.");
        }

        private IEnumerator LoadAlarmSounds()
        {
            string audioDirectory = Path.Combine(m_ModDirectory, "UI", "src", "Audio");
            yield return LoadAlarmSound(
                audioDirectory,
                "digital-pulse.ogg",
                Setting.AlarmSound.DigitalPulse);
            yield return LoadAlarmSound(
                audioDirectory,
                "double-chime.ogg",
                Setting.AlarmSound.DoubleChime);
            yield return LoadAlarmSound(
                audioDirectory,
                "retro-alarm.ogg",
                Setting.AlarmSound.RetroAlarm);
            yield return LoadAlarmSound(
                audioDirectory,
                "urgent-beep.ogg",
                Setting.AlarmSound.UrgentBeep);
        }

        private IEnumerator LoadAlarmSound(
            string audioDirectory,
            string fileName,
            Setting.AlarmSound sound)
        {
            string fullPath = Path.Combine(audioDirectory, fileName);
            if (!File.Exists(fullPath))
            {
                log.Error($"Alarm sound file not found: {fullPath}");
                yield break;
            }

            string url = "file:///" + fullPath.Replace("\\", "/");

            using (UnityWebRequest request = UnityWebRequestMultimedia.GetAudioClip(
                url,
                AudioType.OGGVORBIS))
            {
                DownloadHandlerAudioClip handler =
                    request.downloadHandler as DownloadHandlerAudioClip;

                if (handler != null)
                    handler.streamAudio = false;

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    log.Error($"Failed to load alarm sound '{fileName}': {request.error}");
                    yield break;
                }

                AudioClip clip = DownloadHandlerAudioClip.GetContent(request);
                if (clip == null)
                {
                    log.Error($"Alarm sound '{fileName}' loaded without an AudioClip.");
                    yield break;
                }

                SchedulerUISystem.RegisterAlarmClip(sound, clip);
                log.Info($"Loaded alarm sound '{fileName}' ({clip.length:F2}s).");
            }
        }

        public void OnDispose()
        {
            log.Info(nameof(OnDispose));
            SchedulerUISystem.StopAlarmPlayback();
            s_KeybindingsRegistered = false;

            if (m_Setting != null)
            {
                m_Setting.UnregisterInOptionsUI();
                m_Setting = null;
            }

            Settings = null;
        }
    }
}
