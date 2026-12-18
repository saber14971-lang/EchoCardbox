using System;
using UnityEngine;

namespace EchoCardbox.Presentation
{
    public sealed class EchoAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private AudioSource _source;
        private AudioSource _musicSource;
        private AudioClip _click;
        private AudioClip _card;
        private AudioClip _hit;
        private AudioClip _hurt;
        private AudioClip _block;
        private AudioClip _bell;
        private AudioClip _reward;
        private AudioClip _fail;
        private AudioClip _upgrade;
        private AudioClip _musicTitle;
        private AudioClip _musicBattle;
        private AudioClip _musicEvent;
        private AudioClip _currentMusic;
        private float _masterVolume = 1f;

        public enum MusicKind
        {
            None,
            Title,
            Battle,
            Event
        }

        public void Initialize()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.72f * _masterVolume;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.42f * _masterVolume;

            _click = MakeClip("echo_click", 0.08f, delegate(float t)
            {
                return Tone(t, 760f, 520f, 18f) * 0.22f + Noise(t, 0.04f) * 0.05f;
            });

            _card = MakeClip("echo_card", 0.24f, delegate(float t)
            {
                float noise = Noise(t, 0.08f) * 0.22f;
                float bell = Tone(t, 510f, 430f, 11f) * 0.28f + Tone(t, 1020f, 860f, 17f) * 0.1f;
                return noise + bell;
            });

            _hit = MakeClip("echo_hit", 0.2f, delegate(float t)
            {
                float thump = Mathf.Sin(2f * Mathf.PI * (150f * t + 45f * t * t)) * Mathf.Exp(-t * 22f);
                return thump * 0.55f + Noise(t, 0.11f) * 0.28f;
            });

            _hurt = MakeClip("echo_hurt", 0.34f, delegate(float t)
            {
                float fall = Mathf.Sin(2f * Mathf.PI * (260f * t - 190f * t * t)) * Mathf.Exp(-t * 8f);
                return fall * 0.42f + Noise(t, 0.18f) * 0.18f;
            });

            _block = MakeClip("echo_block", 0.28f, delegate(float t)
            {
                return Tone(t, 890f, 790f, 13f) * 0.3f + Tone(t, 1335f, 1180f, 17f) * 0.17f;
            });

            _bell = MakeClip("echo_bell", 1.25f, delegate(float t)
            {
                float partials = 0f;
                partials += Mathf.Sin(2f * Mathf.PI * 392f * t) * Mathf.Exp(-t * 2.8f) * 0.36f;
                partials += Mathf.Sin(2f * Mathf.PI * 587.33f * t) * Mathf.Exp(-t * 3.3f) * 0.22f;
                partials += Mathf.Sin(2f * Mathf.PI * 784f * t) * Mathf.Exp(-t * 4.5f) * 0.16f;
                partials += Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * Mathf.Exp(-t * 6.2f) * 0.09f;
                return partials;
            });

            _reward = MakeClip("echo_reward", 0.82f, delegate(float t)
            {
                float sum = 0f;
                sum += Tone(t, 440f, 440f, 4.8f) * 0.24f;
                if (t > 0.11f) sum += Tone(t - 0.11f, 554.37f, 554.37f, 5.2f) * 0.23f;
                if (t > 0.22f) sum += Tone(t - 0.22f, 659.25f, 659.25f, 5.8f) * 0.22f;
                if (t > 0.34f) sum += Tone(t - 0.34f, 880f, 880f, 7f) * 0.18f;
                return sum;
            });

            _fail = MakeClip("echo_fail", 1.05f, delegate(float t)
            {
                float low = Mathf.Sin(2f * Mathf.PI * (196f * t - 65f * t * t)) * Mathf.Exp(-t * 2.1f);
                return low * 0.42f + Noise(t, 0.55f) * 0.08f;
            });

            _upgrade = MakeClip("echo_upgrade", 0.95f, delegate(float t)
            {
                float sum = 0f;
                sum += Tone(t, 659.25f, 659.25f, 5f) * 0.22f;
                if (t > 0.09f) sum += Tone(t - 0.09f, 880f, 880f, 5.4f) * 0.2f;
                if (t > 0.18f) sum += Tone(t - 0.18f, 1318.5f, 1318.5f, 6f) * 0.16f;
                if (t > 0.18f)
                {
                    float u = t - 0.18f;
                    sum += Mathf.Sin(2f * Mathf.PI * 1568f * u) * Mathf.Exp(-u * 4.2f) * 0.14f;
                    sum += Mathf.Sin(2f * Mathf.PI * 2349f * u) * Mathf.Exp(-u * 5.5f) * 0.08f;
                }
                sum += Noise(t, 0.1f) * 0.06f;
                return sum;
            });

            _musicTitle = MakeLoop("music_title", 12f, delegate(float t)
            {
                float sum = Pad(t, 220f, 0.10f, 0.25f) + Pad(t, 264f, 0.07f, 0.25f) + Pad(t, 330f, 0.06f, 0.25f);
                sum += Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.05f;
                sum += Note(t, 0f, 2.6f, 440f, 2.2f, 0.20f);
                sum += Note(t, 2f, 2.6f, 528f, 2.2f, 0.18f);
                sum += Note(t, 4.5f, 2.6f, 588f, 2.2f, 0.18f);
                sum += Note(t, 7f, 2.6f, 660f, 2.2f, 0.16f);
                sum += Note(t, 9.5f, 2.4f, 528f, 2.4f, 0.16f);
                return sum;
            });

            _musicBattle = MakeLoop("music_battle", 8f, delegate(float t)
            {
                float sum = 0f;
                float[] bass = { 110f, 110f, 132f, 96f, 110f, 110f, 132f, 144f };
                for (int i = 0; i < 8; i++)
                {
                    sum += Note(t, i * 1f, 0.9f, bass[i], 3f, 0.16f);
                    sum += Note(t, i * 1f + 0.5f, 0.4f, bass[i] * 2f, 6f, 0.07f);
                }
                float[] arp = { 220f, 264f, 330f, 392f, 330f, 264f, 392f, 440f };
                for (int i = 0; i < 8; i++)
                {
                    sum += Note(t, i * 1f + 0.25f, 0.6f, arp[i], 5f, 0.09f);
                }
                for (int i = 0; i < 8; i++)
                {
                    float u = t - (i * 1f + 0.5f);
                    if (u >= 0f && u < 0.06f)
                    {
                        sum += Noise(u, 0.06f) * 0.05f;
                    }
                    float k = t - i * 1f;
                    if (k >= 0f && k < 0.12f)
                    {
                        sum += Mathf.Sin(2f * Mathf.PI * (120f * k - 300f * k * k)) * Mathf.Exp(-k * 30f) * 0.2f;
                    }
                }
                return sum;
            });

            _musicEvent = MakeLoop("music_event", 10f, delegate(float t)
            {
                float sum = Pad(t, 260f, 0.07f, 0.2f) + Pad(t, 330f, 0.05f, 0.2f) + Pad(t, 390f, 0.04f, 0.2f);
                float[] melody = { 520f, 580f, 660f, 780f, 660f, 580f, 880f, 780f };
                float[] starts = { 0f, 1.2f, 2.4f, 4f, 5.2f, 6.4f, 7.6f, 8.8f };
                for (int i = 0; i < melody.Length; i++)
                {
                    sum += Note(t, starts[i], 1.1f, melody[i], 3.2f, 0.14f);
                    sum += Note(t, starts[i], 0.8f, melody[i] * 2f, 4.5f, 0.05f);
                }
                return sum;
            });
        }

        public void SetMusic(MusicKind kind)
        {
            AudioClip clip = null;
            switch (kind)
            {
                case MusicKind.Title: clip = _musicTitle; break;
                case MusicKind.Battle: clip = _musicBattle; break;
                case MusicKind.Event: clip = _musicEvent; break;
            }
            if (_musicSource == null || clip == _currentMusic)
            {
                return;
            }
            _currentMusic = clip;
            if (clip == null)
            {
                _musicSource.Stop();
                return;
            }
            _musicSource.clip = clip;
            _musicSource.Play();
        }

        public void PlayUpgrade()
        {
            OneShot(_upgrade, 0.85f, 1f);
        }

        public void SetVolume(float normalized)
        {
            _masterVolume = Mathf.Clamp01(normalized);
            if (_source != null)
            {
                _source.volume = 0.72f * _masterVolume;
            }
            if (_musicSource != null)
            {
                _musicSource.volume = 0.42f * _masterVolume;
            }
        }

        public void PlayClick()
        {
            OneShot(_click, 0.62f, 1f);
        }

        public void PlayCard()
        {
            OneShot(_card, 0.82f, UnityEngine.Random.Range(0.96f, 1.05f));
        }

        public void PlayHit()
        {
            OneShot(_hit, 0.86f, UnityEngine.Random.Range(0.93f, 1.08f));
        }

        public void PlayHurt()
        {
            OneShot(_hurt, 0.88f, 1f);
        }

        public void PlayBlock()
        {
            OneShot(_block, 0.72f, 1f);
        }

        public void PlayBell()
        {
            OneShot(_bell, 0.75f, 1f);
        }

        public void PlayReward()
        {
            OneShot(_reward, 0.8f, 1f);
        }

        public void PlayFail()
        {
            OneShot(_fail, 0.78f, 1f);
        }

        private void OneShot(AudioClip clip, float volume, float pitch)
        {
            if (_source == null || clip == null)
            {
                return;
            }
            _source.pitch = pitch;
            _source.PlayOneShot(clip, volume);
        }

        private static AudioClip MakeClip(string name, float seconds, Func<float, float> generator)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate));
            float[] data = new float[samples];
            float fadeOutStart = seconds * 0.82f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float fade = t > fadeOutStart ? Mathf.Clamp01((seconds - t) / (seconds - fadeOutStart)) : 1f;
                data[i] = Mathf.Clamp(generator(t) * fade, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeLoop(string name, float seconds, Func<float, float> generator)
        {
            int samples = Mathf.Max(1, Mathf.CeilToInt(seconds * SampleRate));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(generator(t), -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Note(float t, float start, float duration, float frequency, float decay, float amplitude)
        {
            float u = t - start;
            if (u < 0f || u > duration)
            {
                return 0f;
            }
            float attack = Mathf.Clamp01(u / 0.02f);
            float release = Mathf.Clamp01((duration - u) / (duration * 0.3f));
            return Mathf.Sin(2f * Mathf.PI * frequency * u) * Mathf.Exp(-u * decay) * attack * release * amplitude;
        }

        private static float Pad(float t, float frequency, float amplitude, float tremoloHz)
        {
            float wave = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.2f;
            return wave * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * tremoloHz * t)) * amplitude;
        }

        private static float Tone(float t, float startFrequency, float endFrequency, float decay)
        {
            float blend = Mathf.Clamp01(t * 5f);
            float frequency = Mathf.Lerp(startFrequency, endFrequency, blend);
            return Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * decay);
        }

        private static float Noise(float t, float duration)
        {
            if (t < 0f || t > duration)
            {
                return 0f;
            }
            int index = Mathf.FloorToInt(t * SampleRate);
            uint value = (uint)(index * 747796405 + 2891336453);
            value = ((value >> ((int)(value >> 28) + 4)) ^ value) * 277803737u;
            value = (value >> 22) ^ value;
            float sample = (value & 0xFFFF) / 32767.5f - 1f;
            return sample * (1f - t / duration);
        }
    }
}
