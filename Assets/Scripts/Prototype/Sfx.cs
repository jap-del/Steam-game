using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    public enum Sound
    {
        Slash,
        Hit,
        Pincer,
        Block,
        Hurt,
        Jump,
        Dash,
        Swap,
        Anchor,
        Warn,
        Shoot,
        EnemyDie,
        Explosion,
        Buy,
        Deny,
        DoorOpen,
        Solve,
        BossIntro,
        BossRage,
        BossSlam,
        BossDie,
        Shatter,
        Chime,
        Beam,
        Judgment,
        Mark,
        Tick,
        Cage,
        Freeze,
        Spike,
        Clear,
        /// <summary>성채와 시계탑의 큰 종. 컷신에서 울린다.</summary>
        Bell,
        /// <summary>아이와 그림자가 손바닥을 맞댈 때.</summary>
        Palm,
        /// <summary>그림자가 땅에서 일어설 때.</summary>
        Rise,
        /// <summary>분신을 고정하는 순간 분신에게서 퍼지는 그림자 파동.</summary>
        Pulse,
        /// <summary>새 보스들의 기믹에 쓰는 낮게 우는 소리(해, 밤, 빛).</summary>
        Hum,
    }

    /// <summary>
    /// 효과음과 보스전 음악. 효과음은 Resources/Audio/Sfx_이름.ogg 파일을 쓴다(Tools/MusicGen/sfx.py가 만든다).
    /// 자주 듣는 소리(칼질, 맞히기)는 Sfx_Slash_2처럼 여러 벌이 있어서 칠 때마다 하나를 골라 같은 소리가 되풀이되지 않는다.
    /// 파일이 없는 소리는 예전처럼 사인파와 사각파와 잡음을 섞어 만들어 낸다(Recipe).
    /// </summary>
    public static class Sfx
    {
        /// <summary>전체 음량. 0에서 1 사이.</summary>
        public const float MasterVolume = 0.7f;

        private const int SampleRate = 44100;
        /// <summary>같은 소리가 한꺼번에 여러 번 겹쳐 커지지 않게 하는 최소 간격(초).</summary>
        private const float MinRepeatGap = 0.04f;
        private const float MusicVolume = 0.5f;
        private const float MusicLength = 2.4f;
        private const float MusicBeat = 0.6f;

        /// <summary>음 하나. From에서 To로 높낮이가 변하고, Decay가 클수록 빨리 사라진다.</summary>
        private struct Tone
        {
            public float From;
            public float To;
            public float Volume;
            public float Decay;
            public float Delay;
            public bool Square;

            public Tone(float from, float to, float volume, float decay, float delay = 0f, bool square = false)
            {
                From = from;
                To = to;
                Volume = volume;
                Decay = decay;
                Delay = delay;
                Square = square;
            }
        }

        private const string FilePrefix = "Audio/Sfx_";
        /// <summary>한 소리의 여러 벌. 파일이 없으면 Recipe로 만든 한 벌.</summary>
        private static readonly Dictionary<Sound, AudioClip[]> Clips = new Dictionary<Sound, AudioClip[]>();
        private static readonly Dictionary<Sound, float> LastPlayed = new Dictionary<Sound, float>();
        private static AudioSource _source;
        private static AudioSource _music;
        private static AudioClip _musicClip;
        private static uint _noiseState = 12345u;
        private static uint _takeState = 2463534242u;

        /// <summary>Play를 시작할 때 한 번 부른다. host에 소리를 내는 부품을 붙인다.</summary>
        public static void Attach(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _music = host.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            LastPlayed.Clear();
            AudioListener.volume = 1f;

            // 처음 날 때 만들면 그 순간 화면이 멈칫하므로, 시작할 때 모두 만들어 둔다.
            foreach (Sound sound in System.Enum.GetValues(typeof(Sound)))
            {
                Get(sound);
            }
            if (_musicClip == null) _musicClip = BuildMusic();
        }

        public static bool Muted
        {
            get { return AudioListener.volume <= 0f; }
            set { AudioListener.volume = value ? 0f : 1f; }
        }

        public static void Play(Sound sound, float volume = 1f)
        {
            if (_source == null) return;

            float now = Time.unscaledTime;
            float last;
            if (LastPlayed.TryGetValue(sound, out last) && now - last < MinRepeatGap) return;
            LastPlayed[sound] = now;

            AudioClip clip = Get(sound);
            if (clip != null) _source.PlayOneShot(clip, Mathf.Clamp01(volume) * MasterVolume);
        }

        /// <summary>
        /// 보스전 음악. 음악 파일이 있으면 MusicPlayer가 튼다(북, 금관, 합창). 없으면 예전처럼
        /// 낮게 깔리는 음과 심장 박동을 만들어 틀고, 보스가 분노하면 빨라진다.
        /// </summary>
        public static void StartBossMusic()
        {
            if (MusicPlayer.Play(MusicTrack.Boss, 0f)) return;
            if (_music == null) return;

            if (_musicClip == null) _musicClip = BuildMusic();
            _music.clip = _musicClip;
            _music.volume = MusicVolume * MasterVolume;
            _music.pitch = 1f;
            _music.Play();
        }

        public static void SetBossMusicEnraged(bool enraged)
        {
            if (MusicPlayer.SetBossRage(enraged)) return;
            if (_music != null) _music.pitch = enraged ? 1.2f : 1f;
        }

        public static void StopBossMusic()
        {
            MusicPlayer.StopBoss(1.5f);
            if (_music != null) _music.Stop();
        }

        private static AudioClip Get(Sound sound)
        {
            AudioClip[] takes;
            // 플레이를 멈추면 만든 소리가 사라지므로, 사라진 것은 다시 만든다.
            if (!Clips.TryGetValue(sound, out takes) || takes == null || takes.Length == 0 || takes[0] == null)
            {
                takes = LoadTakes(sound);
                Clips[sound] = takes;
            }
            if (takes.Length == 0) return null;
            if (takes.Length == 1) return takes[0];
            // 게임의 무작위 값(방 만들기)과 섞이지 않게 따로 고른다.
            _takeState ^= _takeState << 13;
            _takeState ^= _takeState >> 17;
            _takeState ^= _takeState << 5;
            return takes[(int)(_takeState % (uint)takes.Length)];
        }

        private static AudioClip[] LoadTakes(Sound sound)
        {
            var takes = new List<AudioClip>();
            string name = sound.ToString();
            AudioClip first = Resources.Load<AudioClip>(FilePrefix + name);
            if (first != null)
            {
                takes.Add(first);
                for (int k = 2; k <= 4; k++)
                {
                    AudioClip more = Resources.Load<AudioClip>(FilePrefix + name + "_" + k);
                    if (more == null) break;
                    takes.Add(more);
                }
            }
            else
            {
                AudioClip made = Recipe(sound);
                if (made != null) takes.Add(made);
            }
            return takes.ToArray();
        }

        // Build(이름, 길이, 음들, 잡음 음량, 잡음 감쇠, 잡음 밝기(1이면 날카롭고 작을수록 둔탁함), 잡음이 부풀었다 꺼지는지)
        private static AudioClip Recipe(Sound sound)
        {
            string name = sound.ToString();
            switch (sound)
            {
                case Sound.Slash:
                    return Build(name, 0.13f, new[] { new Tone(900f, 300f, 0.08f, 12f) }, 0.5f, 0f, 0.9f, true);
                case Sound.Hit:
                    return Build(name, 0.14f, new[] { new Tone(190f, 70f, 0.7f, 22f) }, 0.45f, 45f, 0.6f, false);
                case Sound.Pincer:
                    return Build(name, 0.38f, new[] { new Tone(190f, 70f, 0.7f, 22f), new Tone(988f, 988f, 0.28f, 9f), new Tone(1480f, 1480f, 0.22f, 9f, 0.05f) }, 0.45f, 45f, 0.6f, false);
                case Sound.Block:
                    return Build(name, 0.14f, new[] { new Tone(1250f, 1250f, 0.3f, 30f, 0f, true), new Tone(1870f, 1870f, 0.2f, 35f, 0f, true) }, 0.2f, 60f, 1f, false);
                case Sound.Hurt:
                    return Build(name, 0.3f, new[] { new Tone(420f, 140f, 0.45f, 7f, 0f, true) }, 0.3f, 25f, 0.4f, false);
                case Sound.Jump:
                    return Build(name, 0.1f, new[] { new Tone(330f, 620f, 0.28f, 12f) }, 0f, 0f, 1f, false);
                case Sound.Dash:
                    return Build(name, 0.2f, new[] { new Tone(500f, 200f, 0.1f, 10f) }, 0.5f, 0f, 0.25f, true);
                case Sound.Swap:
                    return Build(name, 0.22f, new[] { new Tone(520f, 520f, 0.3f, 18f), new Tone(880f, 880f, 0.3f, 14f, 0.08f) }, 0f, 0f, 1f, false);
                case Sound.Anchor:
                    return Build(name, 0.3f, new[] { new Tone(196f, 196f, 0.35f, 8f), new Tone(392f, 392f, 0.2f, 10f), new Tone(98f, 98f, 0.1f, 10f, 0f, true) }, 0f, 0f, 1f, false);
                case Sound.Warn:
                    return Build(name, 0.07f, new[] { new Tone(1400f, 1400f, 0.16f, 25f, 0f, true) }, 0f, 0f, 1f, false);
                case Sound.Shoot:
                    return Build(name, 0.14f, new[] { new Tone(880f, 330f, 0.22f, 14f, 0f, true) }, 0f, 0f, 1f, false);
                case Sound.EnemyDie:
                    return Build(name, 0.32f, new[] { new Tone(320f, 70f, 0.5f, 9f) }, 0.4f, 14f, 0.5f, false);
                case Sound.Explosion:
                    return Build(name, 0.6f, new[] { new Tone(110f, 35f, 0.8f, 6f) }, 0.7f, 7f, 0.15f, false);
                case Sound.Buy:
                    return Build(name, 0.3f, new[] { new Tone(988f, 988f, 0.3f, 14f), new Tone(1319f, 1319f, 0.3f, 10f, 0.09f) }, 0f, 0f, 1f, false);
                case Sound.Deny:
                    return Build(name, 0.2f, new[] { new Tone(160f, 160f, 0.3f, 30f, 0f, true), new Tone(150f, 150f, 0.3f, 30f, 0.1f, true) }, 0f, 0f, 1f, false);
                case Sound.DoorOpen:
                    return Build(name, 0.5f, new[] { new Tone(523f, 523f, 0.25f, 7f), new Tone(659f, 659f, 0.25f, 7f, 0.08f), new Tone(784f, 784f, 0.25f, 6f, 0.16f) }, 0f, 0f, 1f, false);
                case Sound.Solve:
                    return Build(name, 0.7f, new[] { new Tone(523f, 523f, 0.24f, 5f), new Tone(659f, 659f, 0.24f, 5f, 0.09f), new Tone(784f, 784f, 0.24f, 5f, 0.18f), new Tone(1047f, 1047f, 0.24f, 5f, 0.27f) }, 0f, 0f, 1f, false);
                case Sound.BossIntro:
                    return Build(name, 1.3f, new[] { new Tone(55f, 45f, 0.6f, 1.2f), new Tone(82f, 60f, 0.2f, 1.5f, 0f, true) }, 0.5f, 0f, 0.06f, true);
                case Sound.BossRage:
                    return Build(name, 0.8f, new[] { new Tone(70f, 130f, 0.35f, 2f, 0f, true), new Tone(60f, 110f, 0.5f, 2f) }, 0.45f, 0f, 0.2f, true);
                case Sound.BossSlam:
                    return Build(name, 0.5f, new[] { new Tone(90f, 30f, 0.9f, 7f) }, 0.6f, 9f, 0.12f, false);
                case Sound.BossDie:
                    return Build(name, 1.5f, new[] { new Tone(220f, 28f, 0.7f, 2f), new Tone(110f, 30f, 0.2f, 2.5f, 0f, true) }, 0.6f, 3f, 0.1f, false);
                case Sound.Shatter:
                    return Build(name, 0.35f, new[] { new Tone(2600f, 1800f, 0.15f, 18f), new Tone(3400f, 2900f, 0.1f, 22f, 0.03f) }, 0.45f, 16f, 1f, false);
                case Sound.Chime:
                    return Build(name, 0.6f, new[] { new Tone(1318f, 1318f, 0.25f, 5f), new Tone(1976f, 1976f, 0.12f, 6f) }, 0f, 0f, 1f, false);
                case Sound.Beam:
                    return Build(name, 0.45f, new[] { new Tone(220f, 880f, 0.2f, 4f, 0f, true), new Tone(440f, 1760f, 0.12f, 5f) }, 0.35f, 0f, 0.5f, true);
                case Sound.Judgment:
                    return Build(name, 1.4f, new[] { new Tone(110f, 55f, 0.6f, 1.5f), new Tone(880f, 440f, 0.25f, 2f), new Tone(1320f, 660f, 0.15f, 2.5f) }, 0.6f, 2.5f, 0.3f, false);
                case Sound.Mark:
                    return Build(name, 0.5f, new[] { new Tone(660f, 990f, 0.25f, 6f), new Tone(990f, 1320f, 0.18f, 6f, 0.12f) }, 0f, 0f, 1f, false);
                case Sound.Tick:
                    // 시계 초침. 짧고 높은 딸깍.
                    return Build(name, 0.08f, new[] { new Tone(3200f, 2600f, 0.22f, 60f), new Tone(1600f, 1300f, 0.12f, 50f) }, 0.25f, 60f, 1f, false);
                case Sound.Cage:
                    // 쇠창살이 내려꽂히는 소리.
                    return Build(name, 0.7f, new[] { new Tone(440f, 415f, 0.25f, 4f, 0f, true), new Tone(660f, 622f, 0.18f, 5f), new Tone(1320f, 1245f, 0.1f, 6f) }, 0.3f, 9f, 0.7f, false);
                case Sound.Freeze:
                    // 시간이 멈출 때 얼어붙는 높은 화음.
                    return Build(name, 0.9f, new[] { new Tone(1568f, 1568f, 0.18f, 3f), new Tone(2093f, 2093f, 0.14f, 3f, 0.05f), new Tone(784f, 392f, 0.3f, 3f) }, 0.3f, 3f, 1f, true);
                case Sound.Spike:
                    return Build(name, 0.25f, new[] { new Tone(1800f, 2400f, 0.12f, 14f), new Tone(900f, 1200f, 0.1f, 12f) }, 0.35f, 18f, 0.9f, false);
                case Sound.Clear:
                    // 한 판 클리어. 올라가는 화음 뒤에 길게 울린다.
                    return Build(name, 1.8f, new[] { new Tone(523f, 523f, 0.22f, 3f), new Tone(659f, 659f, 0.22f, 3f, 0.14f), new Tone(784f, 784f, 0.22f, 3f, 0.28f), new Tone(1047f, 1047f, 0.26f, 1.4f, 0.42f), new Tone(784f, 784f, 0.16f, 1.4f, 0.42f) }, 0f, 0f, 1f, false);
                case Sound.Bell:
                    // 큰 종. 치는 소리 뒤로 맞지 않는 배음들이 길게 운다.
                    return Build(name, 2.8f, new[] { new Tone(196f, 196f, 0.38f, 1.1f), new Tone(392f, 392f, 0.2f, 1.5f), new Tone(467f, 467f, 0.16f, 1.9f), new Tone(588f, 588f, 0.12f, 2.3f), new Tone(988f, 988f, 0.07f, 3f) }, 0.25f, 28f, 0.6f, false);
                case Sound.Palm:
                    // 손바닥이 닿는 맑고 작은 울림.
                    return Build(name, 1.0f, new[] { new Tone(784f, 784f, 0.2f, 3.5f), new Tone(1175f, 1175f, 0.16f, 4f, 0.07f), new Tone(1568f, 1568f, 0.1f, 4.5f, 0.14f) }, 0f, 0f, 1f, false);
                case Sound.Rise:
                    // 땅에서 무언가 스르르 일어서는 낮은 바람 소리.
                    return Build(name, 0.75f, new[] { new Tone(90f, 240f, 0.22f, 2.5f) }, 0.35f, 0f, 0.15f, true);
                case Sound.Pulse:
                    // 낮게 둥 울리며 퍼지는 그림자 파동. 고정 소리 위에 겹친다.
                    return Build(name, 0.45f, new[] { new Tone(130f, 55f, 0.55f, 6f), new Tone(392f, 196f, 0.16f, 9f, 0.02f, true) }, 0.45f, 10f, 0.2f, false);
                case Sound.Hum:
                    // 해나 밤이 차오르는 낮고 긴 울림.
                    return Build(name, 1.2f, new[] { new Tone(110f, 147f, 0.3f, 1.5f), new Tone(220f, 294f, 0.14f, 1.8f), new Tone(55f, 73f, 0.2f, 1.5f, 0f, true) }, 0.25f, 0f, 0.2f, true);
                default:
                    return null;
            }
        }

        private static AudioClip Build(string name, float seconds, Tone[] tones, float noiseVolume, float noiseDecay, float noiseColor, bool noiseSwell)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate));
            var data = new float[count];
            var phases = new float[tones.Length];
            // 잡음을 둔탁하게 걸러도 크기가 줄지 않게 맞춘다.
            float noiseGain = Mathf.Sqrt((2f - noiseColor) / Mathf.Max(0.001f, noiseColor));
            float low = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float sample = 0f;

                for (int k = 0; k < tones.Length; k++)
                {
                    Tone tone = tones[k];
                    float local = t - tone.Delay;
                    if (local < 0f) continue;

                    float span = Mathf.Max(0.0001f, seconds - tone.Delay);
                    float hz = tone.From * Mathf.Pow(tone.To / tone.From, Mathf.Clamp01(local / span));
                    phases[k] += hz / SampleRate;
                    if (phases[k] >= 1f) phases[k] -= 1f;

                    float wave = tone.Square ? (phases[k] < 0.5f ? 0.6f : -0.6f) : Mathf.Sin(phases[k] * 2f * Mathf.PI);
                    float attack = Mathf.Clamp01(local / 0.004f);
                    sample += wave * tone.Volume * attack * Mathf.Exp(-tone.Decay * local);
                }

                if (noiseVolume > 0f)
                {
                    low += (NextNoise() - low) * noiseColor;
                    float envelope = noiseSwell ? Mathf.Sin(i / (float)count * Mathf.PI) : Mathf.Exp(-noiseDecay * t);
                    sample += low * noiseGain * noiseVolume * envelope;
                }

                // 시작과 끝을 부드럽게 해서 딱딱 끊기는 소리를 막는다.
                float edge = Mathf.Clamp01(i / 96f) * Mathf.Clamp01((count - 1 - i) / 256f);
                data[i] = Mathf.Clamp(sample * edge, -1f, 1f);
            }

            return ToClip(name, data);
        }

        /// <summary>
        /// 보스전 음악 한 마디(2.4초, 네 박자). 이음매 없이 반복되도록 모든 음이 마디 길이에 딱 맞게 돈다.
        /// </summary>
        private static AudioClip BuildMusic()
        {
            int count = Mathf.RoundToInt(MusicLength * SampleRate);
            var data = new float[count];
            float[] bassNotes = { 110f, 110f, 130.81f, 103.83f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                int beat = Mathf.Min(bassNotes.Length - 1, Mathf.FloorToInt(t / MusicBeat));
                float inBeat = t - beat * MusicBeat;

                // 심장 박동: 박자마다 큰 "쿵", 조금 뒤에 작은 "쿵".
                float sample = Kick(inBeat) * 0.8f + Kick(inBeat - 0.22f) * 0.45f;

                // 낮게 깔리는 두 음이 서로 울렁인다.
                sample += 0.16f * Mathf.Sin(2f * Mathf.PI * 55f * t) + 0.12f * Mathf.Sin(2f * Mathf.PI * 57.5f * t);

                // 박자마다 한 번씩 울리는 저음.
                float bassPhase = 2f * Mathf.PI * bassNotes[beat] * inBeat;
                float bassEnvelope = Mathf.Clamp01(inBeat / 0.005f) * Mathf.Exp(-inBeat * 5f) * (1f - inBeat / MusicBeat);
                sample += 0.14f * (Mathf.Sin(bassPhase) + 0.5f * Mathf.Sin(bassPhase * 2f)) * bassEnvelope;

                data[i] = Mathf.Clamp(sample * 0.7f, -1f, 1f);
            }

            return ToClip("BossMusic", data);
        }

        /// <summary>북소리 하나. local은 치고 나서 지난 시간(초)이고, 음수면 아직 치지 않은 것이다.</summary>
        private static float Kick(float local)
        {
            if (local < 0f) return 0f;

            // 높낮이가 120Hz에서 50Hz로 빠르게 떨어진다.
            float phase = 2f * Mathf.PI * (50f * local + 70f * (1f - Mathf.Exp(-30f * local)) / 30f);
            return Mathf.Sin(phase) * Mathf.Exp(-local * 14f);
        }

        private static AudioClip ToClip(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>-1에서 1 사이의 잡음. 게임의 무작위 값과 섞이지 않게 따로 계산한다.</summary>
        private static float NextNoise()
        {
            _noiseState = _noiseState * 1664525u + 1013904223u;
            return ((_noiseState >> 8) & 0xFFFFu) / 32768f - 1f;
        }
    }
}
