using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 메인 화면의 무대. 게임 방과 도입 장면의 마을에서 멀리 떨어진 곳(Origin)에 따로 짓고,
    /// 메인 화면이 떠 있는 동안 카메라가 여기만 비춘다. 그래서 메인 화면 뒤로 게임 방이 보이지 않는다.
    ///
    /// 해 질 녘의 들판: 띠로 칠한 하늘, 지지 않는 한낮의 해, 먼 산맥 위의 성채와 멈춘 시계탑, 소나무 언덕,
    /// 그리고 아이가 선 벼랑. 아이는 가끔 걷고 둘러보고 손을 흔들고, 그림자는 2초 늦게 그대로 따라 한다.
    /// 메인 화면에서는 게임 시간이 멈춰 있으므로 모두 실제 시간으로 움직인다.
    /// 배경 그림 세 장(TitleFar, TitleMid, TitleNear)은 Tools/ArtGen/title.py가 만든다. 크기를 바꾸면 여기 값도 맞춘다.
    /// </summary>
    public sealed class TitleStage : MonoBehaviour
    {
        /// <summary>방(0 근처)과 도입 장면의 마을(아래로 400)과 겹치지 않게 더 아래에 짓는다.</summary>
        public static readonly Vector2 Origin = new Vector2(0f, -800f);
        /// <summary>하늘 띠 밖(화면이 아주 넓을 때)에 보이는 색. 맨 위 띠와 같다.</summary>
        public static readonly Color SkyColor = new Color(0.043f, 0.027f, 0.094f, 1f);

        /// <summary>아이가 선 벼랑 윗면의 높이(무대 기준).</summary>
        private const float FeetY = -3.3f;
        /// <summary>먼 산맥 그림과 언덕 그림의 윗변 높이.</summary>
        private const float FarTop = 4.6f;
        private const float MidTop = -0.6f;
        /// <summary>벼랑 그림에서 윗면이 있는 줄(위에서 센 픽셀). title.py의 NEAR_TOP.</summary>
        private const float NearTopRow = 40f;
        /// <summary>벼랑 그림의 왼쪽 끝.</summary>
        private const float NearLeft = -20f;
        private const float ChildX = -6.4f;
        private const float ShadowGap = 1.4f;
        private const float EchoDelay = 2f;
        private static readonly Vector2 SunCenter = new Vector2(6.5f, 0.2f);

        /// <summary>위에서 아래로 하늘 띠의 색. 밤하늘에서 해 쪽 노을로.</summary>
        private static readonly string[] SkyBands =
        {
            "#0b0718", "#100a22", "#160d2c", "#1d1036", "#261340", "#311748", "#3e1b50", "#4d2056",
            "#5e2658", "#702c58", "#843456", "#983e54", "#ab4a52", "#bc5a50", "#cb6c4e", "#d8804e",
        };
        private const float SkyTop = 7.4f;
        private const float SkyBandHeight = 0.6f;

        private static readonly Color SunColor = new Color(1f, 0.89f, 0.67f, 0.95f);
        private static readonly Color SunGlowColor = new Color(1f, 0.62f, 0.45f, 0.16f);
        private static readonly Color CloudColor = new Color(0.95f, 0.58f, 0.62f, 0.2f);
        private static readonly Color MistColor = new Color(0.55f, 0.32f, 0.6f, 0.12f);
        private static readonly Color DustColor = new Color(1f, 0.86f, 0.6f, 0.7f);
        private static readonly Color ShadowMoteColor = new Color(0.72f, 0.5f, 1f, 0.8f);

        /// <summary>카메라가 따라갈 점. 카메라는 대상보다 1.5 위를 비추므로 그만큼 아래에 둔다.</summary>
        public Transform Focus { get; private set; }

        private Transform _far;
        private Transform _mid;
        private Transform _near;
        private Vector3 _farBase;
        private Vector3 _midBase;
        private Vector3 _nearBase;
        private readonly List<Transform> _clouds = new List<Transform>();
        private readonly List<float> _cloudSpeeds = new List<float>();
        private CutsceneActor _child;
        private CutsceneActor _shadow;
        private float _shownAt;
        private float _nextDust;
        private float _nextShadowMote;
        private int _step = -1;
        private float _stepEnds;

        public static TitleStage Create()
        {
            var go = new GameObject("TitleStage");
            go.transform.position = new Vector3(Origin.x, Origin.y, 0f);
            var stage = go.AddComponent<TitleStage>();
            stage.Build();
            return stage;
        }

        private void Build()
        {
            _shownAt = Time.unscaledTime;
            var focus = new GameObject("Focus");
            focus.transform.SetParent(transform, false);
            focus.transform.localPosition = new Vector3(0f, -1.5f, 0f);
            Focus = focus.transform;

            // 하늘: 위는 밤, 아래로 갈수록 해 쪽 노을. 띠마다 색을 달리 칠한다.
            for (int i = 0; i < SkyBands.Length; i++)
            {
                float top = SkyTop - i * SkyBandHeight;
                float bottom = i == SkyBands.Length - 1 ? -9f : top - SkyBandHeight;
                PrototypeArt.CreateBox("SkyBand", transform, new Vector2(0f, (top + bottom) * 0.5f), new Vector2(70f, top - bottom), Hex(SkyBands[i]), -60);
            }

            // 지지 않는 한낮의 해. 둘레로 번지는 빛과 가는 햇무리.
            HazardArt.Create("SunGlow", transform, SunCenter + new Vector2(0f, 0.3f), new Vector2(26f, 18f), HazardArt.Glow, SunGlowColor, -57);
            GroundArt.Orb("SunHalo", transform, SunCenter, 13f, new Color(1f, 0.85f, 0.62f, 0.16f), -56, 1f, 0.12f);
            GroundArt.Orb("Sun", transform, SunCenter, 9f, SunColor, -55, 0.75f);

            // 가는 구름 띠. 천천히 오른쪽으로 흘러간다.
            float[] cloudY = { 5.2f, 4.1f, 3.3f, 2.2f, 1.4f };
            for (int i = 0; i < cloudY.Length; i++)
            {
                float width = 4f + (i * 37 % 7);
                // 가장자리가 부드럽게 흐려지는 긴 구름 자락.
                SpriteRenderer cloud = HazardArt.Create("Cloud", transform, new Vector2(-16f + i * 8.3f, cloudY[i]), new Vector2(width * 1.2f, i % 2 == 0 ? 1.1f : 0.8f), HazardArt.Glow, CloudColor, -52);
                _clouds.Add(cloud.transform);
                _cloudSpeeds.Add(0.12f + i * 0.035f);
            }

            _far = Layer("TitleFar", new Vector2(0f, FarTop), -40, true);
            HazardArt.Create("FarMist", transform, new Vector2(0f, -0.9f), new Vector2(70f, 2.2f), HazardArt.Soft, MistColor, -35);
            _mid = Layer("TitleMid", new Vector2(0f, MidTop), -30, true);
            HazardArt.Create("NearMist", transform, new Vector2(0f, -4.4f), new Vector2(70f, 1.6f), HazardArt.Soft, HazardArt.WithAlpha(MistColor, 0.08f), -25);
            _near = Layer("TitleNear", new Vector2(NearLeft, FeetY + NearTopRow / ArtLibrary.PixelsPerUnit), -20, false);
            if (_far != null) _farBase = _far.localPosition;
            if (_mid != null) _midBase = _mid.localPosition;
            if (_near != null) _nearBase = _near.localPosition;

            // 아이와 2초 늦은 그림자. 둘 다 해 쪽(오른쪽)을 본다.
            Vector2 o = Origin;
            _child = CutsceneActor.Create("Child", transform, "Player", o + new Vector2(ChildX, FeetY), 1, 10);
            _shadow = CutsceneActor.Create("Shadow", transform, "PlayerShadow", o + new Vector2(ChildX - ShadowGap, FeetY), 1, 9);
            _shadow.SetAlpha(0.92f);
            _shadow.Echo(_child, EchoMode.Follow, EchoDelay);
        }

        /// <summary>
        /// 배경 그림 한 장을 놓는다. 위치는 그림의 윗변 가운데(centered) 또는 윗변 왼쪽 끝이다.
        /// 그림이 없으면 아무것도 놓지 않는다(하늘과 해만 보인다).
        /// </summary>
        private Transform Layer(string name, Vector2 top, int order, bool centered)
        {
            ArtSheet art = ArtLibrary.Get(name);
            if (art == null) return null;
            var size = new Vector2(art.Info.Width / ArtLibrary.PixelsPerUnit, art.Info.Height / ArtLibrary.PixelsPerUnit);
            var center = new Vector2(centered ? top.x : top.x + size.x * 0.5f, top.y - size.y * 0.5f);
            SpriteRenderer renderer = PrototypeArt.CreateBox(name, transform, center, size, Color.white, order);
            PixelSprites.Dress(renderer, name, size);
            return renderer.transform;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            float age = now - _shownAt;

            // 먼 것일수록 조금만, 가까운 것일수록 많이 흔들려서 깊이가 느껴지게 한다.
            float sway = Mathf.Sin(age * 0.12f);
            if (_far != null) _far.localPosition = _farBase + new Vector3(sway * 0.15f, 0f, 0f);
            if (_mid != null) _mid.localPosition = _midBase + new Vector3(sway * 0.35f, 0f, 0f);
            if (_near != null) _near.localPosition = _nearBase + new Vector3(sway * 0.05f, 0f, 0f);

            float delta = Time.unscaledDeltaTime;
            for (int i = 0; i < _clouds.Count; i++)
            {
                Vector3 p = _clouds[i].localPosition;
                p.x += _cloudSpeeds[i] * delta;
                if (p.x > 24f) p.x = -24f;
                _clouds[i].localPosition = p;
            }

            SpawnMotes(now);
            UpdateChild(now);
        }

        private void SpawnMotes(float now)
        {
            Vector2 o = Origin;
            if (now >= _nextDust)
            {
                // 해 쪽에서 떠다니는 금빛 먼지.
                _nextDust = now + 0.35f;
                var at = o + new Vector2(Random.Range(-14f, 14f), Random.Range(-5f, 3f));
                CutsceneMote.Spawn(transform, at, new Vector2(Random.Range(0.05f, 0.25f), Random.Range(0.08f, 0.22f)),
                    Random.value < 0.25f ? 0.0938f : 0.0625f, DustColor, Random.Range(3f, 6f), -15);
            }
            if (_shadow != null && now >= _nextShadowMote)
            {
                // 그림자에서 보랏빛 알갱이가 조금씩 피어오른다.
                _nextShadowMote = now + 0.5f;
                var at = _shadow.Feet + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(0.2f, 1.2f));
                CutsceneMote.Spawn(transform, at, new Vector2(Random.Range(-0.1f, 0.1f), Random.Range(0.3f, 0.6f)), 0.0625f,
                    ShadowMoteColor, Random.Range(1.2f, 2f), 11);
            }
        }

        /// <summary>아이가 할 일. 하나씩 하고 다음으로 넘어가며, 끝나면 처음(걷기)부터 다시 한다.</summary>
        private void UpdateChild(float now)
        {
            if (_child == null) return;
            if (_step >= 0 && (now < _stepEnds || _child.Moving)) return;

            _step = _step >= 7 ? 1 : _step + 1;
            Vector2 o = Origin;
            switch (_step)
            {
                case 0:
                    _child.Play("idle");
                    _stepEnds = now + 2.6f;
                    break;
                case 1:
                    _child.WalkTo(o.x + ChildX + 1.3f, 1.1f);
                    _stepEnds = now;
                    break;
                case 2:
                    _child.Play("look");
                    _stepEnds = now + 2.4f;
                    break;
                case 3:
                    _child.Play("wave");
                    _stepEnds = now + 1.9f;
                    break;
                case 4:
                    _child.Play("idle");
                    _stepEnds = now + 2.2f;
                    break;
                case 5:
                    _child.WalkTo(o.x + ChildX, 1.1f);
                    _stepEnds = now;
                    break;
                case 6:
                    _child.Face(1);
                    _child.Play("lookup");
                    _stepEnds = now + 2.6f;
                    break;
                default:
                    _child.Play("idle");
                    _stepEnds = now + 2.4f;
                    break;
            }
        }

        private static Color Hex(string hex)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? color : Color.magenta;
        }
    }
}
