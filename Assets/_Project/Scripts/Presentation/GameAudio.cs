using UnityEngine;

namespace RobotSurvivor.Prototype
{
    public enum SoundCue { Shot, Impact, Pickup, Level, Damage, Computer, Objective, Portal, Overload, Defeat, Victory, Dodge }
    internal enum MusicCue { Hangar, Combat, Overload }

    public sealed class GameAudio : MonoBehaviour
    {
        private const float CrossfadeSeconds = 1.2f;
        private AudioSource music, outgoingMusic, rewardMusic;
        private readonly AudioSource[] voices = new AudioSource[8];
        private readonly AudioSource[] weaponVoices = new AudioSource[6];
        private readonly float[] weaponGains = new float[6];
        private readonly AudioClip[] attacks = new AudioClip[GameCatalog.WeaponTypeCount];
        private readonly AudioClip[] impacts = new AudioClip[(int)WeaponImpact.Plasma + 1];
        private readonly float[] attackTimes = new float[GameCatalog.WeaponTypeCount];
        private readonly float[] impactTimes = new float[(int)WeaponImpact.Plasma + 1];
        private AudioClip droneBolt;
        private float nextDroneBolt;
        private int weaponVariants;
        private readonly AudioClip[] clips = new AudioClip[12];
        private readonly float[] nextAllowed = new float[12];
        private AudioClip hangarMusic, combatMusic, overloadMusic;
        private UserPreferences preferences;
        private float musicGain = 1;
        private float outgoingGain;
        private bool musicPaused;

        public void Initialize(UserPreferences options)
        {
            preferences = options;
            music = CreateMusicSource();
            outgoingMusic = CreateMusicSource();
            rewardMusic = CreateMusicSource();
            rewardMusic.clip = Resources.Load<AudioClip>("Audio/RewardLoop");
            for (int i = 0; i < voices.Length; i++) { voices[i] = gameObject.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            for (int i = 0; i < clips.Length; i++) clips[i] = Resources.Load<AudioClip>("Audio/" + (SoundCue)i);
            for (int i = 0; i < weaponVoices.Length; i++)
            {
                weaponVoices[i] = gameObject.AddComponent<AudioSource>();
                weaponVoices[i].playOnAwake = false;
            }
            for (int i = 0; i < attacks.Length; i++) attacks[i] = WeaponSounds.CreateLaunch((WeaponId)i);
            for (int i = 0; i < impacts.Length; i++) impacts[i] = WeaponSounds.CreateImpact((WeaponImpact)i);
            droneBolt = WeaponSounds.CreateDroneBolt();
            combatMusic = Resources.Load<AudioClip>("Audio/NormalLoop");
            hangarMusic = Resources.Load<AudioClip>("Audio/HangarLoop");
            overloadMusic = Resources.Load<AudioClip>("Audio/OverloadLoop");
            music.clip = hangarMusic != null ? hangarMusic : combatMusic;
            RefreshVolumes();
            if (music.clip != null) music.Play();
        }

        private AudioSource CreateMusicSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = true;
            source.playOnAwake = false;
            return source;
        }

        public void RefreshVolumes()
        {
            UpdateMusicVolumes();
            for (int i = 0; i < voices.Length; i++) voices[i].volume = preferences.Master * preferences.Effects;
            for (int i = 0; i < weaponVoices.Length; i++)
                weaponVoices[i].volume = preferences.Master * preferences.Effects * weaponGains[i];
        }

        internal void SetMusic(MusicCue cue, bool paused, bool choosingReward)
        {
            AudioClip clip = cue switch
            {
                MusicCue.Hangar => hangarMusic,
                MusicCue.Overload => overloadMusic,
                _ => combatMusic
            };
            if (clip == null) clip = combatMusic;
            if (clip != null && music.clip != clip)
            {
                if (outgoingMusic.clip == clip && outgoingGain > 0)
                {
                    SwapMusicSources();
                }
                else
                {
                    if (musicGain >= outgoingGain) SwapMusicSources();
                    music.Stop();
                    musicGain = 0;
                    music.clip = clip;
                    music.volume = 0;
                    music.Play();
                    if (musicPaused) music.Pause();
                }
                UpdateMusicVolumes();
            }

            if (choosingReward && rewardMusic.clip != null)
            {
                if (!rewardMusic.isPlaying) rewardMusic.Play();
            }
            else if (rewardMusic.isPlaying) rewardMusic.Stop();

            if (musicPaused == paused) return;
            musicPaused = paused;
            if (paused)
            {
                music.Pause();
                outgoingMusic.Pause();
                StopEffects();
            }
            else
            {
                music.UnPause();
                outgoingMusic.UnPause();
            }
        }

        private void SwapMusicSources()
        {
            (music, outgoingMusic) = (outgoingMusic, music);
            (musicGain, outgoingGain) = (outgoingGain, musicGain);
        }

        private void Update()
        {
            if (musicPaused || (musicGain >= 1 && outgoingGain <= 0)) return;
            float step = Time.unscaledDeltaTime / CrossfadeSeconds;
            musicGain = Mathf.MoveTowards(musicGain, 1, step);
            outgoingGain = Mathf.MoveTowards(outgoingGain, 0, step);
            UpdateMusicVolumes();
            if (outgoingGain <= 0) outgoingMusic.Stop();
        }

        private void UpdateMusicVolumes()
        {
            float volume = preferences.Master * preferences.Music;
            music.volume = volume * musicGain;
            outgoingMusic.volume = volume * outgoingGain;
            rewardMusic.volume = volume;
        }

        internal void PlayWeapon(WeaponId id)
        {
            int index = (int)id;
            if (Time.unscaledTime < attackTimes[index]) return;
            attackTimes[index] = Time.unscaledTime + .075f;
            PlayWeaponClip(attacks[index], .74f, 0, 0);
        }

        internal void PlayDroneBolt(float pan, float gain)
        {
            if (Time.unscaledTime < nextDroneBolt) return;
            nextDroneBolt = Time.unscaledTime + .10f;
            PlayWeaponClip(droneBolt, gain * .49f, pan, 2);
        }

        internal void PlayWeaponImpact(WeaponImpact kind, float pan, float gain)
        {
            int index = (int)kind;
            if (Time.unscaledTime < impactTimes[index]) return;
            impactTimes[index] = Time.unscaledTime + (kind == WeaponImpact.Blast ? .13f : .09f);
            PlayWeaponClip(impacts[index], gain * (kind == WeaponImpact.Blast ? .74f : .5f), pan, 2);
        }

        private void PlayWeaponClip(AudioClip clip, float gain, float pan, int firstVoice)
        {
            if (clip == null || musicPaused || gain <= 0 || preferences.Master * preferences.Effects <= 0) return;
            for (int i = firstVoice; i < weaponVoices.Length; i++)
            {
                var voice = weaponVoices[i];
                if (voice.isPlaying) continue;
                weaponGains[i] = gain;
                voice.volume = gain * preferences.Master * preferences.Effects;
                voice.panStereo = pan;
                voice.pitch = .96f + .027f * (weaponVariants++ & 3);
                voice.clip = clip;
                voice.Play();
                return;
            }
        }

        public void Play(SoundCue cue)
        {
            int index = (int)cue; if (clips[index] == null || Time.unscaledTime < nextAllowed[index]) return;
            nextAllowed[index] = Time.unscaledTime + (cue == SoundCue.Shot || cue == SoundCue.Impact || cue == SoundCue.Pickup ? .10f : .15f);
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i].isPlaying) continue;
                voices[i].clip = clips[index]; voices[i].pitch = 1; voices[i].Play(); return;
            }
            // A saturated mix drops decorative sounds; significant alerts replace one voice.
            if ((int)cue < (int)SoundCue.Level) return;
            voices[0].Stop(); voices[0].clip = clips[index]; voices[0].Play();
        }
        public void StopEffects()
        {
            foreach (var voice in voices) voice.Stop();
            foreach (var voice in weaponVoices) voice.Stop();
            System.Array.Clear(attackTimes, 0, attackTimes.Length);
            System.Array.Clear(impactTimes, 0, impactTimes.Length);
            nextDroneBolt = 0;
        }

        private void OnDestroy()
        {
            foreach (var clip in attacks) if (clip != null) Destroy(clip);
            foreach (var clip in impacts) if (clip != null) Destroy(clip);
            if (droneBolt != null) Destroy(droneBolt);
        }
    }
}
