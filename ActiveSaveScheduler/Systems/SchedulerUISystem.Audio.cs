
using System;
using System.Collections;
using System.Collections.Generic;
using ActiveSaveScheduler.Scheduling;
using Game.Audio;
using Game.Effects;
using Game.Prefabs;
using Game.Prefabs.Effects;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Game;
using Game.SceneFlow;

namespace ActiveSaveScheduler.Systems
{
    public sealed partial class SchedulerUISystem
    {
        private readonly Dictionary<Setting.AlarmSound, Entity> m_AlarmSoundEntities =
            new Dictionary<Setting.AlarmSound, Entity>();

        private readonly Dictionary<Setting.AlarmSound, SFX> m_AlarmSoundAssets =
            new Dictionary<Setting.AlarmSound, SFX>();

        private readonly Dictionary<Setting.AlarmSound, AudioClip> m_PendingAlarmClips =
            new Dictionary<Setting.AlarmSound, AudioClip>();

        private AudioSource m_CurrentAlarmAudioSource;
        private Setting.AlarmSound? m_PendingAlarmPlayback;
        private Setting.AlarmSound? m_CurrentAlarmSound;
        private bool m_PendingAlarmIsPreview;
        private bool m_IsPreviewPlayback;
        private int m_AlarmPlaybackVersion;
        private SchedulerSnapshot m_PreviousSoundSnapshot;

        public static void RegisterAlarmClip(Setting.AlarmSound sound, AudioClip clip)
        {
            World world = World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || clip == null ||
                sound == Setting.AlarmSound.None)
            {
                return;
            }

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.RegisterAlarmClipInternal(sound, clip);
        }

        private void RegisterPendingAlarmClips()
        {
            if (m_PendingAlarmClips.Count == 0 || AudioManager.instance == null)
                return;

            var pending = new List<KeyValuePair<Setting.AlarmSound, AudioClip>>(
                m_PendingAlarmClips);

            m_PendingAlarmClips.Clear();

            foreach (KeyValuePair<Setting.AlarmSound, AudioClip> entry in pending)
            {
                RegisterAlarmClipInternal(entry.Key, entry.Value);
            }
        }

        private void RegisterAlarmClipInternal(
            Setting.AlarmSound sound,
            AudioClip clip)
        {
            if (clip == null ||
                sound == Setting.AlarmSound.None ||
                m_AlarmSoundEntities.ContainsKey(sound))
            {
                return;
            }

            AudioManager audioManager = AudioManager.instance;

            if (audioManager == null)
            {
                m_PendingAlarmClips[sound] = clip;
                return;
            }

            SFX sfx = ScriptableObject.CreateInstance<SFX>();
            sfx.name = "ActiveSaveScheduler_" + sound;
            sfx.m_AudioClip = clip;
            sfx.m_Volume = 0.8f;
            sfx.m_Pitch = 1f;
            sfx.m_SpatialBlend = 0f;
            sfx.m_Doppler = 0f;
            sfx.m_Loop = true;
            sfx.m_MinMaxDistance = float2.zero;
            sfx.m_MixerGroup = MixerGroup.UI;
            sfx.m_Priority = 128;
            sfx.m_FadeTimes = float2.zero;

            int clipId = audioManager.RegisterSFX(sfx);

            Entity clipEntity = EntityManager.CreateEntity();

            EntityManager.AddComponentData(
                clipEntity,
                new AudioEffectData
                {
                    m_AudioClipId = clipId,
                    m_MaxDistance = 0f,
                    m_SourceSize = sfx.m_SourceSize,
                    m_FadeTimes = float2.zero
                });

            m_AlarmSoundAssets.Add(sound, sfx);
            m_AlarmSoundEntities.Add(sound, clipEntity);

            Mod.log.Info($"Registered alarm sound '{sound}'.");

            if (m_PendingAlarmPlayback == sound)
            {
                StartAlarmSound(sound, m_PendingAlarmIsPreview);
            }
        }

        private void ProcessAlarmTransitions(
            SchedulerSnapshot snapshot,
            Setting setting)
        {
            SchedulerSnapshot previous = m_PreviousSoundSnapshot;

            if (previous == null)
            {
                if (snapshot.AlertVisible && !snapshot.IsSnoozed)
                {
                    StartAlarmSound(setting.IntervalAlarmSound);
                }
            }
            else if (snapshot.ElapsedIntervals > previous.ElapsedIntervals)
            {
                StartAlarmSound(setting.IntervalAlarmSound);
            }
            else if (previous.IsSnoozed && !snapshot.IsSnoozed)
            {
                StartAlarmSound(setting.SnoozeAlarmSound);
            }

            m_PreviousSoundSnapshot = snapshot;
        }

        private void StartAlarmSound(
            Setting.AlarmSound sound,
            bool isPreview = false)
        {
            StopAlarmSound();

            if (sound == Setting.AlarmSound.None)
                return;

            Entity clipEntity;

            if (!m_AlarmSoundEntities.TryGetValue(sound, out clipEntity) ||
                AudioManager.instance == null)
            {
                m_PendingAlarmPlayback = sound;
                m_PendingAlarmIsPreview = isPreview;
                return;
            }

            AudioManager audioManager = AudioManager.instance;

            m_CurrentAlarmAudioSource =
                audioManager.PlayExclusiveUISound(clipEntity);

            if (m_CurrentAlarmAudioSource == null)
                return;

            m_CurrentAlarmSound = sound;
            m_IsPreviewPlayback = isPreview;

            // GameManager's coroutine also runs in the main menu, unlike this
            // UISystemBase update loop, so previews stop after ten seconds.
            int playbackVersion = ++m_AlarmPlaybackVersion;

            if (GameManager.instance != null)
            {
                GameManager.instance.StartCoroutine(
                    StopAlarmSoundAfterDelay(
                        m_CurrentAlarmAudioSource,
                        playbackVersion));
            }
        }

        private IEnumerator StopAlarmSoundAfterDelay(
            AudioSource audioSource,
            int playbackVersion)
        {
            yield return new WaitForSecondsRealtime(20f);

            if (playbackVersion == m_AlarmPlaybackVersion &&
                ReferenceEquals(m_CurrentAlarmAudioSource, audioSource))
            {
                StopAlarmSound();
            }
        }

        private void StopAlarmSound()
        {
            ++m_AlarmPlaybackVersion;

            m_PendingAlarmPlayback = null;
            m_PendingAlarmIsPreview = false;
            m_CurrentAlarmSound = null;
            m_IsPreviewPlayback = false;

            if (m_CurrentAlarmAudioSource == null)
                return;

            AudioManager audioManager = AudioManager.instance;

            if (audioManager != null)
            {
                audioManager.StopExclusiveUISound(
                    m_CurrentAlarmAudioSource);
            }

            m_CurrentAlarmAudioSource = null;
        }

        private void StartSoundPreview(Setting.AlarmSound sound)
        {
            RegisterPendingAlarmClips();
            StartAlarmSound(sound, true);

            if (m_PendingAlarmPlayback == sound &&
                GameManager.instance != null)
            {
                GameManager.instance.StartCoroutine(
                    WaitForPendingAlarmRegistration(sound));
            }
        }

        private IEnumerator WaitForPendingAlarmRegistration(
            Setting.AlarmSound sound)
        {
            // Explicitly qualify UnityEngine.Time. Inside a ComponentSystemBase,
            // unqualified Time resolves to the deprecated ECS Time property.
            float deadline = UnityEngine.Time.realtimeSinceStartup + 15f;

            while (m_PendingAlarmPlayback == sound &&
                   UnityEngine.Time.realtimeSinceStartup < deadline)
            {
                // The menu does not run SchedulerUISystem.OnUpdate. Poll here
                // so deferred clip registration can complete before a city loads.
                RegisterPendingAlarmClips();

                yield return null;
            }
        }

        private void StopSoundPreview(Setting.AlarmSound sound)
        {
            if ((m_IsPreviewPlayback && m_CurrentAlarmSound == sound) ||
                (m_PendingAlarmIsPreview &&
                 m_PendingAlarmPlayback == sound))
            {
                StopAlarmSound();
            }
        }

        private bool IsSoundPreviewPlaying(Setting.AlarmSound sound)
        {
            return (m_IsPreviewPlayback && m_CurrentAlarmSound == sound) ||
                   (m_PendingAlarmIsPreview && m_PendingAlarmPlayback == sound);
        }

        public static bool IsAlarmPreviewPlaying(Setting.AlarmSound sound)
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return false;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            return uiSystem != null &&
                   uiSystem.IsSoundPreviewPlaying(sound);
        }

        public static void RequestSoundPreview(Setting.AlarmSound sound)
        {
            if (sound == Setting.AlarmSound.None)
                return;

            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.StartSoundPreview(sound);
        }

        public static void StopSoundPreviewRequest(Setting.AlarmSound sound)
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.StopSoundPreview(sound);
        }

        public static void StopAlarmPlayback()
        {
            World world = World.DefaultGameObjectInjectionWorld;

            if (world == null || !world.IsCreated)
                return;

            SchedulerUISystem uiSystem =
                world.GetExistingSystemManaged<SchedulerUISystem>();

            uiSystem?.StopAlarmSound();
        }
    }
}
