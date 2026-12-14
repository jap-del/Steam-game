using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>컷신에서 한 인물이 다른 인물을 따라 하는 방식.</summary>
    public enum EchoMode
    {
        /// <summary>따라 하지 않는다.</summary>
        None,
        /// <summary>그 인물이 지나간 길을 늦게 그대로 따라간다. 자세와 보는 쪽도 같다.</summary>
        Follow,
        /// <summary>제자리에서 그 인물을 마주 보고, 늦게 같은 동작을 한다. 거울처럼.</summary>
        Mirror,
    }

    /// <summary>
    /// 컷신에 나오는 인물 하나. 게임이 멈춰 있어도 실제 시간으로 움직인다.
    /// 위치는 발밑이고, 그림은 오른쪽을 보게 그려져 있다.
    /// 걷기(WalkTo), 뛰어넘기(HopTo), 땅에서 솟아오르기(SetRise)를 하고,
    /// 다른 인물이 몇 초 전에 한 일을 그대로 따라 할 수 있다(Echo). 그림자는 이렇게 아이를 2초 늦게 따라 한다.
    /// 발밑에 눕는 그림자 얼룩(AddBlot)을 붙일 수 있다. 이 세계에서 그림자가 있는 사람은 드물다.
    /// </summary>
    public sealed class CutsceneActor : MonoBehaviour
    {
        private struct Sample
        {
            public float Time;
            public Vector2 Feet;
            public string Clip;
            public int Facing;
        }

        /// <summary>따라 하기에 쓰려고 기억해 두는 과거(초).</summary>
        private const float HistorySeconds = 4f;

        private SpriteRenderer _sprite;
        private PixelRig _rig;
        private SpriteRenderer _blot;
        private Vector3 _baseScale = Vector3.one;
        private Color _tint = Color.white;
        private Color _blotColor = Color.black;
        private float _alpha = 1f;
        private float _blotAlpha;
        private float _rise = 1f;
        private int _facing = 1;
        private string _clip = "idle";
        private readonly List<Sample> _history = new List<Sample>();

        private bool _moving;
        private Vector2 _from;
        private Vector2 _to;
        private float _moveTime;
        private float _moveDuration;
        private float _hopHeight;
        private string _moveClip;
        private string _arriveClip;

        private CutsceneActor _echoSource;
        private EchoMode _echoMode;
        private float _echoDelay;
        private Vector2 _echoOffset;
        private float _echoOffsetFade;
        private float _echoSince;

        /// <summary>그림 판 이름(Player, Elder, 보스 종류 같은 것). 대사창 초상화를 고를 때 쓴다.</summary>
        public string Sheet { get; private set; }
        public Vector2 Feet => transform.position;
        public int Facing => _facing;
        public bool Moving => _moving;
        public string Clip => _clip;
        public float Alpha => _alpha;
        public float Rise => _rise;
        public float BlotAlpha => _blotAlpha;

        /// <summary>
        /// 인물을 만든다. sheet는 움직이는 그림 판 이름(Player, PlayerShadow, Elder, 보스 이름 같은 것)이다.
        /// 그림 판이 없으면 tint 색의 사각형으로 서 있는다.
        /// </summary>
        public static CutsceneActor Create(string name, Transform parent, string sheet, Vector2 feet, int facing, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(feet.x, feet.y, 0f);

            var actor = go.AddComponent<CutsceneActor>();
            actor.Sheet = sheet;
            actor._sprite = PrototypeArt.CreateBox("Body", go.transform, Vector2.zero, Vector2.one, Color.white, sortingOrder);
            actor._rig = PixelRig.Attach(actor._sprite, sheet, Vector2.zero);
            if (actor._rig != null)
            {
                actor._rig.UnscaledTime = true;
            }
            else
            {
                // 그림 판이 없으면 사람 크기의 사각형으로 대신한다.
                actor._baseScale = new Vector3(0.8f, 1.4f, 1f);
                actor._sprite.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            }
            actor._facing = facing < 0 ? -1 : 1;
            actor.Apply();
            return actor;
        }

        /// <summary>발밑에 눕는 그림자 얼룩을 붙인다. 처음에는 보이지 않는다(SetBlotAlpha로 보이게 한다).</summary>
        public void AddBlot(Vector2 size, Color color)
        {
            if (_blot != null) return;
            _blotColor = color;
            _blot = PrototypeArt.CreateBox("Blot", transform, Vector2.zero, size, color, _sprite.sortingOrder - 1);
            PixelSprites.Dress(_blot, "Blot", size);
            Apply();
        }

        public void Play(string clip)
        {
            _clip = clip;
            if (_rig != null) _rig.Play(clip);
        }

        /// <summary>같은 동작이라도 처음부터 다시 한다.</summary>
        public void Restart(string clip)
        {
            _clip = clip;
            if (_rig != null) _rig.Restart(clip);
        }

        public void Face(int facing)
        {
            _facing = facing < 0 ? -1 : 1;
        }

        public void FaceTowards(float x)
        {
            if (Mathf.Abs(x - transform.position.x) > 0.01f) Face(x > transform.position.x ? 1 : -1);
        }

        public void SetTint(Color color)
        {
            _tint = color;
        }

        public void SetAlpha(float alpha)
        {
            _alpha = Mathf.Clamp01(alpha);
        }

        public void SetBlotAlpha(float alpha)
        {
            _blotAlpha = Mathf.Clamp01(alpha);
        }

        /// <summary>땅에서 솟아오른 정도. 0이면 땅속에 누워 있고 1이면 다 섰다. 1보다 크면 길게 늘어난다.</summary>
        public void SetRise(float rise)
        {
            _rise = Mathf.Max(0f, rise);
        }

        /// <summary>실루엣에 덮는 빛. 빛의 병사처럼 빛나게 할 때 쓴다.</summary>
        public void SetFlash(Color color)
        {
            if (_rig != null) _rig.SetFlash(color);
        }

        public void Teleport(Vector2 feet)
        {
            _moving = false;
            transform.position = new Vector3(feet.x, feet.y, 0f);
        }

        /// <summary>x까지 걸어간다(초당 speed). 다 오면 arriveClip(없으면 서 있기)을 한다.</summary>
        public void WalkTo(float x, float speed, string clip = "walk", string arriveClip = "idle")
        {
            Vector2 to = new Vector2(x, transform.position.y);
            float distance = Mathf.Abs(to.x - transform.position.x);
            if (distance < 0.01f || speed <= 0f)
            {
                Play(arriveClip);
                return;
            }
            Begin(to, distance / speed, 0f, clip, arriveClip);
            FaceTowards(x);
            Play(clip);
        }

        /// <summary>feet까지 포물선을 그리며 뛰어간다. 올라갈 때와 내려올 때 자세가 바뀐다.</summary>
        public void HopTo(Vector2 feet, float height, float duration, string arriveClip = "idle")
        {
            Begin(feet, Mathf.Max(0.05f, duration), height, null, arriveClip);
            FaceTowards(feet.x);
            Play("jump");
        }

        /// <summary>
        /// source가 delay초 전에 한 일을 따라 한다. Follow는 그 길을 그대로 가고(지금 떨어진 만큼 떨어져서),
        /// offsetFade초가 지나면 떨어진 거리가 줄어 바로 그 발자국을 밟는다. Mirror는 제자리에서 마주 보고 따라 한다.
        /// </summary>
        public void Echo(CutsceneActor source, EchoMode mode, float delay, float offsetFade = 0f)
        {
            _echoSource = mode == EchoMode.None ? null : source;
            _echoMode = mode;
            _echoDelay = delay;
            _echoOffset = source != null ? (Vector2)transform.position - source.Feet : Vector2.zero;
            _echoOffsetFade = offsetFade;
            _echoSince = Time.unscaledTime;
        }

        public void StopEcho()
        {
            _echoSource = null;
            _echoMode = EchoMode.None;
        }

        private void Begin(Vector2 to, float duration, float hop, string clip, string arriveClip)
        {
            _moving = true;
            _from = transform.position;
            _to = to;
            _moveTime = 0f;
            _moveDuration = duration;
            _hopHeight = hop;
            _moveClip = clip;
            _arriveClip = arriveClip;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            if (_moving) UpdateMove(Time.unscaledDeltaTime);
            else if (_echoSource != null) UpdateEcho(now);
            Record(now);
            Apply();
        }

        private void UpdateMove(float delta)
        {
            _moveTime += delta;
            float t = Mathf.Clamp01(_moveTime / _moveDuration);
            Vector2 position = Vector2.Lerp(_from, _to, t);
            if (_hopHeight > 0f)
            {
                position.y += _hopHeight * 4f * t * (1f - t);
                Play(t < 0.5f ? "jump" : "fall");
            }
            transform.position = new Vector3(position.x, position.y, 0f);
            if (t >= 1f)
            {
                _moving = false;
                Play(_arriveClip ?? "idle");
            }
        }

        private void UpdateEcho(float now)
        {
            Sample sample;
            if (!_echoSource.TryGetSample(now - _echoDelay, out sample)) return;

            if (_echoMode == EchoMode.Follow)
            {
                Vector2 offset = _echoOffset;
                if (_echoOffsetFade > 0f) offset *= 1f - Mathf.Clamp01((now - _echoSince) / _echoOffsetFade);
                transform.position = new Vector3(sample.Feet.x + offset.x, sample.Feet.y + offset.y, 0f);
                _facing = sample.Facing;
                Play(sample.Clip);
                return;
            }

            // 거울: 자리는 지키고 마주 본다. 걷고 뛰는 동작은 제자리에서 할 수 없으니 서 있는다.
            FaceTowards(_echoSource.Feet.x);
            string clip = sample.Clip;
            if (clip == "walk" || clip == "run" || clip == "jump" || clip == "fall") clip = "idle";
            Play(clip);
        }

        private void Record(float now)
        {
            _history.Add(new Sample { Time = now, Feet = transform.position, Clip = _clip, Facing = _facing });
            int old = 0;
            while (old < _history.Count - 1 && _history[old].Time < now - HistorySeconds) old++;
            if (old > 0) _history.RemoveRange(0, old);
        }

        /// <summary>time 때(또는 그 직전)의 모습. 그만큼 오래된 기록이 없으면 false.</summary>
        private bool TryGetSample(float time, out Sample sample)
        {
            for (int i = _history.Count - 1; i >= 0; i--)
            {
                if (_history[i].Time <= time)
                {
                    sample = _history[i];
                    return true;
                }
            }
            sample = default;
            return false;
        }

        private void Apply()
        {
            if (_sprite == null) return;

            Color color = _tint;
            color.a *= _alpha;
            _sprite.color = color;
            _sprite.enabled = _alpha > 0.005f && _rise > 0.02f;

            Transform body = _sprite.transform;
            body.localScale = new Vector3(_baseScale.x * _facing, _baseScale.y * _rise, 1f);

            if (_blot != null)
            {
                Color blot = _blotColor;
                blot.a *= _blotAlpha;
                _blot.color = blot;
                _blot.enabled = _blotAlpha > 0.005f;
            }
        }
    }

    /// <summary>컷신의 작은 빛 알갱이. 실제 시간으로 날아가며 흐려진다. 대상이 있으면 그쪽으로 빨려 들어간다.</summary>
    public sealed class CutsceneMote : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Vector2 _velocity;
        private Color _color;
        private float _life;
        private float _age;
        private float _gravity;
        private Transform _target;
        private Vector2 _targetOffset;

        public static CutsceneMote Spawn(Transform parent, Vector2 position, Vector2 velocity, float size, Color color, float life, int sortingOrder,
            float gravity = 0f, Transform target = null, Vector2 targetOffset = default)
        {
            SpriteRenderer box = PrototypeArt.CreateBox("Mote", parent, Vector2.zero, new Vector2(size, size), color, sortingOrder);
            box.transform.position = new Vector3(position.x, position.y, 0f);
            var mote = box.gameObject.AddComponent<CutsceneMote>();
            mote._renderer = box;
            mote._velocity = velocity;
            mote._color = color;
            mote._life = Mathf.Max(0.05f, life);
            mote._gravity = gravity;
            mote._target = target;
            mote._targetOffset = targetOffset;
            return mote;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            _age += delta;
            if (_age >= _life)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 position = transform.position;
            if (_target != null)
            {
                // 처음에는 제 갈 길로 날다가 점점 대상 쪽으로 휘어 들어간다.
                Vector2 goal = (Vector2)_target.position + _targetOffset;
                Vector2 toward = goal - position;
                float pull = Mathf.Clamp01(_age / (_life * 0.6f));
                _velocity = Vector2.Lerp(_velocity, toward.normalized * Mathf.Max(3f, toward.magnitude * 3f), pull * delta * 6f);
                if (toward.magnitude < 0.15f && _age > _life * 0.3f)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            _velocity.y += _gravity * delta;
            position += _velocity * delta;
            transform.position = new Vector3(position.x, position.y, 0f);

            Color color = _color;
            color.a *= 1f - Mathf.Clamp01((_age - _life * 0.5f) / (_life * 0.5f));
            _renderer.color = color;
        }
    }
}
