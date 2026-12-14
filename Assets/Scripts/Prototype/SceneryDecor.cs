using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>지역 풍경에 쓰는 그림을 원래 크기 그대로 놓는다. 그림은 Tools/ArtGen/scenery.py가 만든다.</summary>
    public static class SceneryArt
    {
        /// <summary>
        /// name 그림을 position에 놓는다. 그림의 기준점(문과 소품은 아래 가운데, 배경은 왼쪽 아래)이 position에 온다.
        /// 그림 파일이 없으면 null을 돌려준다.
        /// </summary>
        public static SpriteRenderer Place(string name, Transform parent, Vector2 position, Color color, int sortingOrder)
        {
            ArtSheet art = ArtLibrary.Get(name);
            if (art == null || art.FrameCount < 1) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = art.Frame(0);
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            Material material = PrototypeArt.UnlitMaterial;
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        public static bool Has(string name)
        {
            return ArtCatalog.Find(name) != null;
        }

        /// <summary>
        /// 그림 위의 불빛 자리마다 둥글게 번지며 흔들리는 빛을 단다. 바닥 가까운 불빛은 빛이 땅속으로 번지지 않게 작게 단다.
        /// </summary>
        public static void Light(Transform parent, string name, Color color, float size, int sortingOrder, bool flip = false)
        {
            Vector2[] lights = SceneryLights.For(name);
            for (int i = 0; i < lights.Length; i++)
            {
                Vector2 at = flip ? new Vector2(-lights[i].x, lights[i].y) : lights[i];
                float fit = Mathf.Min(size, at.y * 2f + 0.3f);
                SpriteRenderer glow = HazardArt.Create("Glow", parent, at, new Vector2(fit, fit), HazardArt.Glow, color, sortingOrder);
                glow.gameObject.AddComponent<LampFlicker>();
            }
        }
    }

    /// <summary>
    /// 카메라보다 느리게 따라 움직이는 먼 배경. Factor가 1에 가까울수록 멀리 있는 것처럼 보인다.
    /// 카메라가 자리를 잡은 뒤에 움직이도록 늦게 돈다.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        public float Factor = 0.5f;
        private float _baseX;
        private bool _ready;
        private Camera _camera;

        private void LateUpdate()
        {
            if (!_ready)
            {
                _baseX = transform.localPosition.x;
                _ready = true;
            }
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            Vector3 position = transform.localPosition;
            position.x = _baseX + _camera.transform.position.x * Factor;
            transform.localPosition = position;
        }
    }

    /// <summary>
    /// 방 안을 천천히 떠다니는 빛 알갱이(먼지, 반딧불, 불티). 카메라 둘레에만 몇 개 띄운다.
    /// 싸움 뒤쪽에 그려서 적의 탄과 헷갈리지 않게 작고 흐리게 둔다.
    /// </summary>
    public sealed class AmbientMotes : MonoBehaviour
    {
        public Color Color = new Color(1f, 0.9f, 0.7f, 0.3f);
        public Vector2 Drift = new Vector2(0.15f, 0.2f);
        public float Wander = 0.3f;
        public float Size = 0.09f;
        public int Count = 18;
        /// <summary>반딧불처럼 밝아졌다 어두워졌다 한다.</summary>
        public bool Blink;
        public int SortingOrder = -4;

        private sealed class Mote
        {
            public SpriteRenderer Renderer;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Age;
            public float Life;
            public float Phase;
        }

        private readonly List<Mote> _motes = new List<Mote>();
        private Camera _camera;

        private void Update()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            Vector2 center = _camera.transform.position;
            float delta = Time.deltaTime;
            // 카메라가 이 방을 비추지 않을 때(메인 화면 무대)는 알갱이를 숨긴다.
            bool away = Mathf.Abs(center.y - transform.position.y) > 60f;
            for (int i = 0; i < _motes.Count; i++) _motes[i].Renderer.enabled = !away;
            if (away) return;

            while (_motes.Count < Count)
            {
                var mote = new Mote();
                mote.Renderer = HazardArt.Create("Mote", transform, Vector2.zero, new Vector2(Size, Size), HazardArt.Glow, Color, SortingOrder);
                Respawn(mote, center, halfWidth, halfHeight, true);
                _motes.Add(mote);
            }

            for (int i = 0; i < _motes.Count; i++)
            {
                Mote mote = _motes[i];
                mote.Age += delta;
                float t = Time.time + mote.Phase;
                Vector2 sway = new Vector2(Mathf.Sin(t * 0.9f), Mathf.Cos(t * 0.7f)) * Wander;
                mote.Position += (mote.Velocity + sway) * delta;
                Vector2 offset = mote.Position - center;
                bool outside = Mathf.Abs(offset.x) > halfWidth + 1f || Mathf.Abs(offset.y) > halfHeight + 1f;
                if (mote.Age >= mote.Life || outside)
                {
                    Respawn(mote, center, halfWidth, halfHeight, false);
                }
                mote.Renderer.transform.position = new Vector3(mote.Position.x, mote.Position.y, 0f);
                float fade = Mathf.Clamp01(mote.Age / 1.2f) * Mathf.Clamp01((mote.Life - mote.Age) / 1.2f);
                if (Blink) fade *= 0.25f + 0.75f * Mathf.Max(0f, Mathf.Sin(t * 2.3f));
                Color color = Color;
                color.a *= fade;
                mote.Renderer.color = color;
            }
        }

        private void Respawn(Mote mote, Vector2 center, float halfWidth, float halfHeight, bool first)
        {
            mote.Position = center + new Vector2(Random.Range(-halfWidth, halfWidth), Random.Range(-halfHeight, halfHeight));
            mote.Velocity = new Vector2(Drift.x * Random.Range(0.5f, 1.5f), Drift.y * Random.Range(0.5f, 1.5f));
            mote.Life = Random.Range(4f, 8f);
            mote.Age = first ? Random.Range(0f, mote.Life * 0.8f) : 0f;
            mote.Phase = Random.Range(0f, 100f);
        }
    }

    /// <summary>
    /// 지역마다 생김새가 다른 문. 틀(Gate_지역) 안에 소용돌이(GatePortal)가 있고, 잠겨 있을 때는 창살(GateBars)이 막는다.
    /// 방을 깨면 창살이 위로 걷히며 사라지고 소용돌이가 밝게 빛나며 빛 알갱이가 피어오른다.
    /// 그림이 없으면 예전 문 그림을 색으로 물들여 쓴다.
    /// </summary>
    public sealed class Gate : MonoBehaviour
    {
        public const float Width = 72f / ArtLibrary.PixelsPerUnit;
        public const float Height = 104f / ArtLibrary.PixelsPerUnit;
        private const float OpeningCenterY = 42f / ArtLibrary.PixelsPerUnit;
        private const float BarsRise = 1.1f;
        private const float OpenTime = 0.8f;
        private static readonly Color SealedTint = new Color(0.17f, 0.12f, 0.22f, 1f);

        private SpriteRenderer _frame;
        private SpriteRenderer _portal;
        private SpriteRenderer _bars;
        private SpriteRenderer _glow;
        private SpriteRenderer _flash;
        private Color _openColor;
        private bool _hasState;
        private bool _open;
        private float _openedAt = -100f;
        private float _nextMote;
        private float _seed;

        /// <summary>문의 틀. 바깥에서 켜고 끄거나 위치를 볼 때 쓴다.</summary>
        public SpriteRenderer Frame => _frame;

        /// <summary>
        /// feet(문 아래 가운데)에 문을 세운다. look은 지역 이름(Citadel, Sanctum, Clock, Canyon, Forest, Cradle),
        /// openColor는 열렸을 때 소용돌이 색. barred가 거짓이면 창살 없이 늘 열린 문이다.
        /// </summary>
        public static Gate Create(string name, Transform parent, Vector2 feet, string look, Color openColor, bool barred, Color lampColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = feet;
            var gate = go.AddComponent<Gate>();
            gate.Build(look, openColor, barred, lampColor);
            return gate;
        }

        private void Build(string look, Color openColor, bool barred, Color lampColor)
        {
            _openColor = openColor;
            _seed = transform.position.x;
            string frameName = "Gate_" + look;
            if (!SceneryArt.Has(frameName)) frameName = "Gate_Citadel";
            _frame = SceneryArt.Place(frameName, transform, Vector2.zero, Color.white, 1);
            if (_frame != null)
            {
                _portal = SceneryArt.Place("GatePortal", transform, Vector2.zero, SealedTint, -2);
                if (barred) _bars = SceneryArt.Place("GateBars", transform, Vector2.zero, Color.white, -1);
                SceneryArt.Light(transform, frameName, lampColor, 1.8f, 2);
            }
            else
            {
                // 그림 파일이 없을 때: 예전 문 하나를 색으로 물들인다.
                var size = new Vector2(1.6f, 2.6f);
                _frame = PrototypeArt.CreateBox("Door", transform, new Vector2(0f, size.y * 0.5f), size, SealedTint, 1);
                PixelSprites.Dress(_frame, "Door", size);
            }
            _glow = HazardArt.Create("GateGlow", transform, new Vector2(0f, OpeningCenterY + 0.2f), new Vector2(4.2f, 4.6f), HazardArt.Glow, HazardArt.WithAlpha(openColor, 0f), -3);
            _flash = HazardArt.Create("GateFlash", transform, new Vector2(0f, OpeningCenterY), new Vector2(3f, 3.6f), HazardArt.Glow, HazardArt.WithAlpha(Color.white, 0f), 3);
        }

        /// <summary>열림 상태를 알린다. 매 프레임 불러도 된다. 처음 알린 상태는 연출 없이 바로 보인다.</summary>
        public void SetOpen(bool open)
        {
            if (_hasState && open == _open) return;
            bool animate = _hasState && open;
            _hasState = true;
            _open = open;
            _openedAt = animate ? Time.time : (open ? -100f : _openedAt);
            if (animate)
            {
                for (int i = 0; i < 14; i++)
                {
                    float angle = i / 14f * Mathf.PI * 2f;
                    var velocity = new Vector2(Mathf.Cos(angle) * 2.2f, Mathf.Sin(angle) * 2.2f + 1.2f);
                    CutsceneMote.Spawn(transform, (Vector2)transform.position + new Vector2(0f, OpeningCenterY), velocity, 0.12f, Color.Lerp(_openColor, Color.white, 0.4f), 0.9f, 4);
                }
            }
            Apply();
        }

        private void Update()
        {
            if (!_hasState) return;
            Apply();
            if (!_open || _portal == null || !_frame.enabled) return;
            if (Time.time >= _nextMote)
            {
                _nextMote = Time.time + 0.22f;
                var from = (Vector2)transform.position + new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(0.3f, 1.2f));
                CutsceneMote.Spawn(transform, from, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.5f, 0.9f)), 0.08f, Color.Lerp(_openColor, Color.white, 0.3f), 1.4f, 2);
            }
        }

        private void Apply()
        {
            float t = Mathf.Clamp01((Time.time - _openedAt) / OpenTime);
            float eased = t * t * (3f - 2f * t);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.4f + _seed);
            float lit = _open ? eased : 0f;

            if (_portal != null)
            {
                Color bright = Color.Lerp(_openColor, Color.white, 0.15f * pulse);
                _portal.color = Color.Lerp(SealedTint, bright, lit);
            }
            else if (_frame != null)
            {
                _frame.color = Color.Lerp(SealedTint, _openColor, lit);
            }
            if (_bars != null)
            {
                float gone = _open ? eased : 0f;
                _bars.transform.localPosition = new Vector3(0f, gone * BarsRise, 0f);
                _bars.color = HazardArt.WithAlpha(Color.white, 1f - gone);
                _bars.enabled = gone < 0.999f;
            }
            if (_glow != null) _glow.color = HazardArt.WithAlpha(_openColor, lit * (0.22f + 0.1f * pulse));
            if (_flash != null)
            {
                float flash = _open && t < 1f ? Mathf.Sin(t * Mathf.PI) * 0.75f : 0f;
                _flash.color = HazardArt.WithAlpha(Color.Lerp(_openColor, Color.white, 0.6f), flash);
                _flash.transform.localScale = new Vector3(3f + t * 3f, 3.6f + t * 3f, 1f);
            }
        }
    }
}
