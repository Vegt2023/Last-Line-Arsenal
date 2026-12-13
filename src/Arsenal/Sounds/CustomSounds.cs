using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Arsenal.Items;
using Audio;
using BepInEx;
using BepInEx.Configuration;
using Controllers.Time;
using Data.Resorces;
using FMOD;
using FMODUnity;
using Gameplay.GameResources;
using Gameplay.Units.Equipment;
using UnityEngine;

namespace Arsenal.Sounds
{
    /// <summary>
    /// Custom firing sounds from files under BepInEx/plugins/Arsenal/sounds/, played through the game's own
    /// FMOD system, scaled by the game's Master and SFX volume, faded by camera distance and panned by
    /// screen position. Leading silence in a file is skipped so shots aren't late.
    ///
    /// One-shot weapons play a random file per shot. Sustained weapons (minigun, suppressed SMG) play one sound
    /// per squad: the spin-up (if any), then the firing section looped while the squad keeps firing; the moment
    /// they stop, it is cut with a short fade. If the gun ran out of ammo, its spin-down tail plays instead.
    /// </summary>
    internal static class CustomSounds
    {
        internal sealed class Clip
        {
            public Sound Sound;
            public uint StartMs; // first audible moment
        }

        internal sealed class Profile
        {
            public List<Clip> Clips;
            public WeaponDef Def;              // null for vanilla weapons
            public ConfigEntry<float> Volume;
            public float Pitch = 1f;
            public float HoldGameSeconds = -1f; // sustained: how long after a shot the loop keeps going
        }

        private sealed class Burst
        {
            public Channel Channel;
            public Profile Profile;
            public Transform Source;
            public float LastShot;
            public bool Released;
        }

        private static readonly string[] Extensions = { ".wav", ".ogg", ".mp3", ".flac" };

        /// <summary>Vanilla weapons whose firing sound can be replaced from the config.</summary>
        private static readonly ResourceID[] VanillaWeapons =
        {
            ResourceID.eq_pistol, ResourceID.eq_shotgun, ResourceID.eq_assault_rifle, ResourceID.eq_sniper_rifle, ResourceID.eq_hcal,
        };

        private static readonly Dictionary<ResourceID, Profile> Profiles = new Dictionary<ResourceID, Profile>();
        private static readonly Dictionary<ResourceID, Profile> SpinOuts = new Dictionary<ResourceID, Profile>(); // run-dry tails
        private static readonly Dictionary<string, Clip> ClipsByPath = new Dictionary<string, Clip>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<GroupAudioChatter, Burst> Bursts = new Dictionary<GroupAudioChatter, Burst>();
        private static readonly List<GroupAudioChatter> Finished = new List<GroupAudioChatter>();
        private static readonly Dictionary<ResourceID, ConfigEntry<string>> VanillaFiles = new Dictionary<ResourceID, ConfigEntry<string>>();
        private static readonly System.Random Rng = new System.Random();
        private static readonly Dictionary<string, FMOD.Studio.VCA> Vcas = new Dictionary<string, FMOD.Studio.VCA>();
        private static bool _loaded;

        private static ConfigEntry<float> _near, _far, _pitchVariation, _vanillaVolume, _cutFade, _blastVolume;
        private static ConfigEntry<string> _blastFiles;
        private static Profile _blast;

        public static string SoundsRoot => Path.Combine(Paths.PluginPath, "Arsenal", "sounds");

        public static void Bind(ConfigFile config)
        {
            _near = config.Bind("Sound", "FullVolumeDistance", 150f,
                "Custom sounds play at full volume when the camera is closer than this.");
            _far = config.Bind("Sound", "SilentDistance", 1200f,
                "Custom sounds fade out completely at this camera distance.");
            _pitchVariation = config.Bind("Sound", "PitchVariation", 0.06f,
                new ConfigDescription("Random pitch change per shot (0.06 = ±6%), so repeated shots don't sound identical.",
                    new AcceptableValueRange<float>(0f, 0.3f)));

            _cutFade = config.Bind("Sound", "ContinuousFireCutFade", 0.06f,
                new ConfigDescription("Seconds over which a continuous-fire sound (minigun, suppressed SMG) fades out when the squad stops firing.",
                    new AcceptableValueRange<float>(0.01f, 1f)));

            _blastFiles = config.Bind("Sound", "LauncherExplosionFiles", "Shared/explosion.mp3",
                "Explosion sound for Arsenal's rocket and grenade launchers (files under BepInEx/plugins/Arsenal/sounds/, " +
                "comma-separated, * wildcards allowed). Empty = the game's explosion. Applies after a restart.");
            _blastVolume = config.Bind("Sound", "LauncherExplosionVolume", 1f,
                new ConfigDescription("Volume of the launcher explosion sound.", new AcceptableValueRange<float>(0f, 2f)));

            _vanillaVolume = config.Bind("Sound.Vanilla", "CustomSoundVolume", 1f,
                new ConfigDescription("Volume of the custom sounds set below.", new AcceptableValueRange<float>(0f, 2f)));
            foreach (ResourceID id in VanillaWeapons)
            {
                VanillaFiles[id] = config.Bind("Sound.Vanilla", id.ToString(), "",
                    $"Custom firing sound for the vanilla {id}: files under BepInEx/plugins/Arsenal/sounds/, comma-separated, " +
                    "* wildcards allowed (e.g. 'Shared/50cal_shot.mp3'). Empty = the game's own sound. Also used by Arsenal " +
                    "weapons that borrow this weapon's sound. Applies after a restart.");
            }
        }

        /// <summary>Plays a custom sound for this weapon if it has any. Returns false to fall back to the game's sound.</summary>
        public static bool TryPlay(ResourceID weapon, GroupAudioChatter source)
        {
            if (!RuntimeManager.IsInitialized || source == null)
            {
                return false;
            }
            EnsureLoaded();
            if (!Profiles.TryGetValue(weapon, out Profile profile))
            {
                return false;
            }
            try
            {
                if (profile.Def != null && profile.Def.IsSustainedSound)
                {
                    OnSustainedShot(source, weapon, profile);
                    return true;
                }
                return PlayOneShot(profile, source.transform.position);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Custom sound failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Plays the launcher explosion sound at a point. False = none set: let the game play its own.</summary>
        public static bool PlayExplosion(Vector3 position)
        {
            if (!RuntimeManager.IsInitialized)
            {
                return false;
            }
            EnsureLoaded();
            if (_blast == null)
            {
                return false;
            }
            try
            {
                return PlayOneShot(_blast, position);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Explosion sound failed: " + e.Message);
                return false;
            }
        }

        /// <summary>A sustained weapon starts spinning up: play from the start (or join the squad's running sound).</summary>
        public static void StartSpinUp(GroupAudioChatter source, ResourceID weapon, float spinUpGameSeconds)
        {
            if (!RuntimeManager.IsInitialized || source == null)
            {
                return;
            }
            EnsureLoaded();
            if (!Profiles.TryGetValue(weapon, out Profile profile) || profile.Def == null || !profile.Def.IsSustainedSound)
            {
                return;
            }
            try
            {
                if (Bursts.TryGetValue(source, out Burst running) && IsPlaying(running) && !running.Released)
                {
                    running.LastShot = TimeController.GameplayTime;
                    return;
                }
                // At higher game speeds the spin-up is shorter in real time: skip into the recording to match.
                float speed = Mathf.Max(1f, TimeController.SpeedMultiplier);
                float skip = Mathf.Max(0f, spinUpGameSeconds - spinUpGameSeconds / speed);
                StartBurst(source, weapon, profile, skip, fromStart: true);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Custom sound failed: " + e.Message);
            }
        }

        /// <summary>A sustained gun fired its last round: end the squad's firing sound with the barrels whirring down.</summary>
        public static void RanDry(GroupAudioChatter source, ResourceID weapon)
        {
            if (!RuntimeManager.IsInitialized || source == null)
            {
                return;
            }
            EnsureLoaded();
            if (!SpinOuts.TryGetValue(weapon, out Profile tail) || !Bursts.TryGetValue(source, out Burst burst)
                || !IsPlaying(burst) || burst.Released)
            {
                return;
            }
            try
            {
                Cut(burst);
                PlayOneShot(tail, source.transform.position);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Custom sound failed: " + e.Message);
            }
        }

        /// <summary>Per frame: keeps sustained sounds following their squad and ends their loop when firing stops.</summary>
        public static void Tick()
        {
            if (Bursts.Count == 0)
            {
                return;
            }
            float now = TimeController.GameplayTime;
            bool paused = TimeController.SpeedMultiplier <= 0f;
            foreach (KeyValuePair<GroupAudioChatter, Burst> pair in Bursts)
            {
                Burst burst = pair.Value;
                if (pair.Key == null || burst.Source == null)
                {
                    burst.Channel.stop();
                    Finished.Add(pair.Key);
                    continue;
                }
                if (!IsPlaying(burst))
                {
                    Finished.Add(pair.Key);
                    continue;
                }

                float volume = Volume(burst.Profile, burst.Source.position, out float pan);
                burst.Channel.setVolume(volume);
                burst.Channel.setPan(pan);

                if (!burst.Released && (paused || now - burst.LastShot > Hold(burst.Profile)))
                {
                    Cut(burst);
                }
            }
            foreach (GroupAudioChatter key in Finished)
            {
                Bursts.Remove(key);
            }
            Finished.Clear();
        }

        // ------------------------------------------------------------------ sounds by file (sentries)

        /// <summary>A looping sound started with <see cref="StartLoop"/>.</summary>
        internal sealed class SoundLoop
        {
            internal Channel Channel;
            internal Profile Profile;
        }

        private static readonly Dictionary<string, Profile> ByFiles = new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase);

        private static Profile Files(string patterns, ConfigEntry<float> volume)
        {
            if (string.IsNullOrWhiteSpace(patterns) || !RuntimeManager.IsInitialized)
            {
                return null;
            }
            if (!ByFiles.TryGetValue(patterns, out Profile profile))
            {
                profile = BuildProfile(patterns, volume, 1f, null);
                ByFiles[patterns] = profile;
            }
            return profile;
        }

        /// <summary>
        /// One of these files (at random) at a point, like a shot. False = none could be played. priority: FMOD's, 0-256
        /// (higher = dropped first when too many sounds play at once); -1 = the default.
        /// </summary>
        public static bool PlayAt(string patterns, Vector3 position, ConfigEntry<float> volume, int priority = -1,
            float pitchVariation = -1f, float volumeVariation = 0f)
        {
            try
            {
                Profile profile = Files(patterns, volume);
                return profile != null && PlayOneShot(profile, position, priority, pitchVariation, volumeVariation);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Custom sound failed: " + e.Message);
                return false;
            }
        }

        /// <summary>Loops one of these files at a point until <see cref="StopLoop"/>. Null = none could be played.</summary>
        public static SoundLoop StartLoop(string patterns, Vector3 position, ConfigEntry<float> volume, float pitch)
        {
            try
            {
                Profile profile = Files(patterns, volume);
                if (profile == null)
                {
                    return null;
                }
                Clip clip = profile.Clips[Rng.Next(profile.Clips.Count)];
                if (!Play(clip, out Channel channel))
                {
                    return null;
                }
                channel.setMode(MODE.LOOP_NORMAL);
                if (clip.Sound.getLength(out uint length, TIMEUNIT.MS) == RESULT.OK && length > clip.StartMs + 50)
                {
                    channel.setLoopPoints(clip.StartMs, TIMEUNIT.MS, length - 1, TIMEUNIT.MS);
                }
                channel.setLoopCount(-1);
                channel.setPosition(clip.StartMs, TIMEUNIT.MS);
                channel.setPitch(pitch);
                channel.setVolume(Volume(profile, position, out float pan));
                channel.setPan(pan);
                channel.setPaused(false);
                return new SoundLoop { Channel = channel, Profile = profile };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Custom sound failed: " + e.Message);
                return null;
            }
        }

        /// <summary>Keeps a loop's volume and pan right for where it is and where the camera is.</summary>
        public static void FollowLoop(SoundLoop loop, Vector3 position)
        {
            if (loop == null)
            {
                return;
            }
            loop.Channel.setVolume(Volume(loop.Profile, position, out float pan));
            loop.Channel.setPan(pan);
        }

        /// <summary>Fades a loop out over this many seconds and stops it.</summary>
        public static void StopLoop(SoundLoop loop, float fadeSeconds = 0.25f)
        {
            if (loop != null)
            {
                FadeOut(loop.Channel, fadeSeconds);
            }
        }

        // ------------------------------------------------------------------ playback

        /// <param name="pitchVariation">Pitch off by up to this share either way; -1 = the [Sound] PitchVariation setting.</param>
        /// <param name="volumeVariation">Volume down by up to this share, at random.</param>
        private static bool PlayOneShot(Profile profile, Vector3 position, int priority = -1, float pitchVariation = -1f, float volumeVariation = 0f)
        {
            float volume = Volume(profile, position, out float pan);
            if (volume <= 0.001f)
            {
                return true; // too far to hear, but still replaces the game's sound
            }
            Clip clip = profile.Clips[Rng.Next(profile.Clips.Count)];
            if (!Play(clip, out Channel channel))
            {
                return false;
            }
            float variation = pitchVariation >= 0f ? pitchVariation : _pitchVariation.Value;
            if (volumeVariation > 0f)
            {
                volume *= 1f - (float)Rng.NextDouble() * Mathf.Clamp01(volumeVariation);
            }
            channel.setVolume(volume);
            channel.setPitch(profile.Pitch * (1f + ((float)Rng.NextDouble() * 2f - 1f) * variation));
            channel.setPan(pan);
            if (priority >= 0)
            {
                channel.setPriority(priority); // 0 = most important, 256 = first to go when voices run out
            }
            WeaponDef def = profile.Def;
            if (def != null && def.SliceLength > 0f && def.SliceStarts.Length > 0)
            {
                // One burst-length slice of a long recording, cut off with a short fade.
                float start = def.SliceStarts[Rng.Next(def.SliceStarts.Length)];
                channel.setPosition(Ms(start), TIMEUNIT.MS);
                ScheduleCut(channel, def.SliceLength / Mathf.Max(0.1f, profile.Pitch));
            }
            else if (clip.StartMs > 0)
            {
                channel.setPosition(clip.StartMs, TIMEUNIT.MS);
            }
            channel.setPaused(false);
            return true;
        }

        private static void OnSustainedShot(GroupAudioChatter source, ResourceID weapon, Profile profile)
        {
            float now = TimeController.GameplayTime;
            if (Bursts.TryGetValue(source, out Burst burst) && IsPlaying(burst))
            {
                if (!burst.Released)
                {
                    burst.LastShot = now;
                    return;
                }
            }
            // Barrels already turning (no spin-up): straight into the firing section.
            StartBurst(source, weapon, profile, profile.Def.SoundLoopStart, fromStart: false);
        }

        private static void StartBurst(GroupAudioChatter source, ResourceID weapon, Profile profile, float startSeconds, bool fromStart)
        {
            Clip clip = profile.Clips[Rng.Next(profile.Clips.Count)];
            if (!Play(clip, out Channel channel))
            {
                return;
            }
            WeaponDef def = profile.Def;
            uint start = fromStart ? Math.Max(clip.StartMs, Ms(startSeconds)) : Ms(startSeconds);
            channel.setMode(MODE.LOOP_NORMAL);
            channel.setLoopPoints(Ms(def.SoundLoopStart), TIMEUNIT.MS, Ms(def.SoundLoopEnd), TIMEUNIT.MS);
            channel.setLoopCount(-1);
            channel.setPosition(start, TIMEUNIT.MS);
            channel.setPitch(profile.Pitch);
            channel.setVolume(Volume(profile, source.transform.position, out float pan));
            channel.setPan(pan);
            channel.setPaused(false);

            if (profile.HoldGameSeconds < 0f)
            {
                profile.HoldGameSeconds = WeaponCooldown(weapon) * 1.3f;
            }
            Bursts[source] = new Burst
            {
                Channel = channel,
                Profile = profile,
                Source = source.transform,
                LastShot = TimeController.GameplayTime,
            };
        }

        /// <summary>Fades the sound out over a few milliseconds and stops it (a hard stop would click).</summary>
        private static void Cut(Burst burst)
        {
            burst.Released = true;
            FadeOut(burst.Channel);
        }

        private static void FadeOut(Channel channel, float seconds = -1f)
        {
            if (RuntimeManager.CoreSystem.getSoftwareFormat(out int rate, out _, out _) != RESULT.OK
                || channel.getDSPClock(out _, out ulong clock) != RESULT.OK)
            {
                channel.stop();
                return;
            }
            ulong end = clock + (ulong)(rate * (seconds > 0f ? seconds : _cutFade.Value));
            channel.addFadePoint(clock, 1f);
            channel.addFadePoint(end, 0f);
            channel.setDelay(0, end, true);
        }

        /// <summary>Fades a channel out and stops it this many real seconds from now.</summary>
        private static void ScheduleCut(Channel channel, float seconds)
        {
            if (RuntimeManager.CoreSystem.getSoftwareFormat(out int rate, out _, out _) != RESULT.OK
                || channel.getDSPClock(out _, out ulong clock) != RESULT.OK)
            {
                return;
            }
            float fade = Mathf.Min(_cutFade.Value, seconds * 0.5f);
            ulong end = clock + (ulong)(rate * seconds);
            ulong fadeStart = end - (ulong)(rate * fade);
            channel.addFadePoint(fadeStart, 1f);
            channel.addFadePoint(end, 0f);
            channel.setDelay(0, end, true);
        }

        private static bool Play(Clip clip, out Channel channel)
        {
            FMOD.System core = RuntimeManager.CoreSystem;
            core.getMasterChannelGroup(out ChannelGroup master);
            return core.playSound(clip.Sound, master, true, out channel) == RESULT.OK;
        }

        private static bool IsPlaying(Burst burst) =>
            burst.Channel.isPlaying(out bool playing) == RESULT.OK && playing;

        /// <summary>
        /// Game seconds without a shot before the sound is cut: a little over one attack cooldown (shots never come
        /// faster than that), and never past the spin-down time.
        /// </summary>
        private static float Hold(Profile profile)
        {
            float hold = profile.HoldGameSeconds > 0f ? profile.HoldGameSeconds : 1f;
            ConfigEntry<float> spinDown = profile.Def?.CfgSpinDown;
            return spinDown != null ? Mathf.Min(hold, Mathf.Max(0.1f, spinDown.Value)) : hold;
        }

        private static float WeaponCooldown(ResourceID id)
        {
            try
            {
                Weapon weapon = ResourcesDataContainer.Instance?.GetWeaponById(id);
                return weapon != null ? Mathf.Max(0.1f, Reflect.Get<float>(weapon.Stats, "attackCooldownGTS")) : 1f;
            }
            catch
            {
                return 1f;
            }
        }

        private static uint Ms(float seconds) => (uint)Mathf.Max(0f, seconds * 1000f);

        private static float Volume(Profile profile, Vector3 position, out float pan)
        {
            float configured = profile.Volume?.Value ?? 1f;
            return configured * VcaVolume("vca:/Master") * VcaVolume("vca:/SFX") * DistanceFactor(position, out pan);
        }

        // ------------------------------------------------------------------ loading

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }
            _loaded = true;
            foreach (WeaponDef def in ItemRegistry.ActiveWeapons)
            {
                AddProfile(def.Id, def.CfgSoundFiles?.Value, def.CfgSoundVolume, def.CfgSoundPitch?.Value ?? def.SoundPitch, def);
                Profile tail = BuildProfile(def.CfgSpinOutFiles?.Value, def.CfgSoundVolume, def.CfgSoundPitch?.Value ?? def.SoundPitch, null);
                if (tail != null)
                {
                    SpinOuts[def.Id] = tail;
                }
            }
            foreach (KeyValuePair<ResourceID, ConfigEntry<string>> pair in VanillaFiles)
            {
                AddProfile(pair.Key, pair.Value.Value, _vanillaVolume, 1f, null);
            }
            _blast = BuildProfile(_blastFiles?.Value, _blastVolume, 1f, null);
        }

        private static void AddProfile(ResourceID id, string patterns, ConfigEntry<float> volume, float pitch, WeaponDef def)
        {
            Profile profile = BuildProfile(patterns, volume, pitch, def);
            if (profile == null)
            {
                return;
            }
            Profiles[id] = profile;
            Plugin.Log.LogInfo($"{(def != null ? def.Name : id.ToString())}: {profile.Clips.Count} custom sound(s) ({patterns}).");
        }

        private static Profile BuildProfile(string patterns, ConfigEntry<float> volume, float pitch, WeaponDef def)
        {
            if (string.IsNullOrWhiteSpace(patterns))
            {
                return null;
            }
            var clips = new List<Clip>();
            foreach (string file in Resolve(patterns))
            {
                Clip clip = LoadClip(file);
                if (clip != null && !clips.Contains(clip))
                {
                    clips.Add(clip);
                }
            }
            if (clips.Count == 0)
            {
                return null;
            }
            return new Profile { Clips = clips, Def = def, Volume = volume, Pitch = pitch };
        }

        private static IEnumerable<string> Resolve(string patterns)
        {
            foreach (string raw in patterns.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string pattern = raw.Trim().Replace('\\', '/');
                if (pattern.Length == 0)
                {
                    continue;
                }
                int slash = pattern.LastIndexOf('/');
                string folder = Path.Combine(SoundsRoot, slash >= 0 ? pattern.Substring(0, slash) : "");
                string name = slash >= 0 ? pattern.Substring(slash + 1) : pattern;
                if (!Directory.Exists(folder))
                {
                    continue;
                }
                foreach (string file in Directory.GetFiles(folder, name.Length > 0 ? name : "*")
                             .Where(f => Extensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                             .OrderBy(f => f))
                {
                    yield return file;
                }
            }
        }

        private static Clip LoadClip(string file)
        {
            if (ClipsByPath.TryGetValue(file, out Clip cached))
            {
                return cached;
            }
            RESULT result = RuntimeManager.CoreSystem.createSound(file, MODE.DEFAULT | MODE.CREATESAMPLE | MODE.LOOP_OFF, out Sound sound);
            if (result != RESULT.OK)
            {
                Plugin.Log.LogWarning($"Could not load sound {file}: {result}");
                ClipsByPath[file] = null;
                return null;
            }
            var clip = new Clip { Sound = sound, StartMs = LeadingSilenceMs(sound) };
            ClipsByPath[file] = clip;
            if (clip.StartMs > 0)
            {
                Plugin.Log.LogInfo($"{Path.GetFileName(file)}: skipping {clip.StartMs} ms of leading silence.");
            }
            return clip;
        }

        /// <summary>Milliseconds before the sound first gets louder than -40 dB (minus a few ms of lead-in).</summary>
        private static uint LeadingSilenceMs(Sound sound)
        {
            try
            {
                if (sound.getFormat(out _, out SOUND_FORMAT format, out int channels, out _) != RESULT.OK ||
                    sound.getDefaults(out float frequency, out _) != RESULT.OK ||
                    sound.getLength(out uint bytes, TIMEUNIT.PCMBYTES) != RESULT.OK ||
                    channels <= 0 || frequency <= 0f)
                {
                    return 0;
                }
                bool pcm16 = format == SOUND_FORMAT.PCM16;
                bool pcmFloat = format == SOUND_FORMAT.PCMFLOAT;
                if (!pcm16 && !pcmFloat)
                {
                    return 0;
                }
                int sampleBytes = pcm16 ? 2 : 4;
                uint scan = Math.Min(bytes, (uint)(frequency * channels * sampleBytes)); // the first second at most
                if (sound.@lock(0, scan, out IntPtr ptr1, out IntPtr ptr2, out uint len1, out uint len2) != RESULT.OK)
                {
                    return 0;
                }
                try
                {
                    int samples = (int)len1 / sampleBytes;
                    for (int i = 0; i < samples; i++)
                    {
                        float value = pcm16
                            ? Math.Abs(Marshal.ReadInt16(ptr1, i * 2)) / 32768f
                            : Math.Abs(BitConverter.Int32BitsToSingle(Marshal.ReadInt32(ptr1, i * 4)));
                        if (value > 0.01f)
                        {
                            float ms = i / (float)channels / frequency * 1000f - 5f;
                            return ms > 10f ? (uint)ms : 0;
                        }
                    }
                    return 0;
                }
                finally
                {
                    sound.unlock(ptr1, ptr2, len1, len2);
                }
            }
            catch
            {
                return 0;
            }
        }

        private static float VcaVolume(string path)
        {
            if (!Vcas.TryGetValue(path, out FMOD.Studio.VCA vca))
            {
                if (RuntimeManager.StudioSystem.getVCA(path, out vca) != RESULT.OK)
                {
                    return 1f;
                }
                Vcas[path] = vca;
            }
            return vca.getVolume(out float volume) == RESULT.OK ? Mathf.Clamp01(volume) : 1f;
        }

        private static float DistanceFactor(Vector3 position, out float pan)
        {
            pan = 0f;
            Camera camera = Camera.main;
            if (camera == null)
            {
                return 1f;
            }
            Vector3 viewport = camera.WorldToViewportPoint(position);
            pan = Mathf.Clamp((viewport.x * 2f - 1f) * 0.7f, -0.7f, 0.7f);
            float distance = Vector3.Distance(camera.transform.position, position);
            float near = Mathf.Max(0f, _near.Value);
            float far = Mathf.Max(near + 1f, _far.Value);
            return 1f - Mathf.InverseLerp(near, far, distance);
        }
    }
}
