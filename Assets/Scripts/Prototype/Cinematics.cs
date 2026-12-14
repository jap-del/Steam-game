using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 보스 컷신과 보스가 쓰러지는 순간을 영화처럼 보이게 하는 화면 효과. 모두 실제 시간(Time.unscaledTime)으로 움직인다.
    ///   Rays: 가운데에서 사방으로 뻗는 빛살. 보스가 쓰러지는 순간 뒤에서 터지며 천천히 돈다.
    ///   Pillar: 하늘에서 내려꽂히는 빛기둥. 쓰러진 보스가 빛이 되어 사라질 때.
    ///   Spotlight: 컷신 동안 방 전체를 어둡게 덮고, 인물들 둘레만 빛이 고이게 한다.
    /// </summary>
    public static class Cinematics
    {
        private static Sprite _rays;

        /// <summary>빛살 그림. 가운데가 밝고 12갈래로 뻗으며 끝으로 갈수록 사라진다.</summary>
        public static Sprite RaysSprite
        {
            get
            {
                if (_rays == null) _rays = BuildRays(128);
                return _rays;
            }
        }

        /// <summary>position에서 빛살이 터진다. size는 다 퍼졌을 때의 지름(유닛), life는 사라지기까지(초).</summary>
        public static void Rays(Transform parent, Vector2 position, Color color, float size, float life, int sortingOrder = 7)
        {
            SpriteRenderer renderer = HazardArt.Create("BossRays", parent, position, Vector2.one, RaysSprite, color, sortingOrder);
            var fx = renderer.gameObject.AddComponent<CinematicFx>();
            fx.Setup(renderer, CinematicFx.Kind.Rays, size, life, color);
            // 빛살 가운데의 하얀 섬광.
            SpriteRenderer core = HazardArt.Create("BossRaysCore", parent, position, Vector2.one, HazardArt.Glow, Color.white, sortingOrder + 1);
            core.gameObject.AddComponent<CinematicFx>().Setup(core, CinematicFx.Kind.Flare, size * 0.16f, life * 0.35f, new Color(1f, 1f, 1f, 0.7f));
        }

        /// <summary>feet 위로 하늘에서 빛기둥이 내려선다. width는 굵기(유닛), life 동안 굵어졌다가 가늘어지며 사라진다.</summary>
        public static void Pillar(Transform parent, Vector2 feet, Color color, float width, float life)
        {
            const float height = 16f;
            Vector2 foot = feet + Vector2.down * 0.15f;
            // 빛기둥 그림은 가로 1유닛, 세로 4유닛이고 발밑이 기준점이다.
            SpriteRenderer outer = HazardArt.Create("LightPillar", parent, foot, new Vector2(width, height / 4f), BeamSprite, color, 11);
            outer.gameObject.AddComponent<CinematicFx>().Setup(outer, CinematicFx.Kind.Pillar, width, life, Ui.Alpha(color, 0.6f));
            SpriteRenderer inner = HazardArt.Create("LightPillarCore", parent, foot, new Vector2(width * 0.3f, height / 4f), BeamSprite, Color.white, 11);
            inner.gameObject.AddComponent<CinematicFx>().Setup(inner, CinematicFx.Kind.Pillar, width * 0.3f, life, new Color(1f, 1f, 1f, 0.8f));
            // 발밑에 고이는 빛.
            SpriteRenderer pool = HazardArt.Create("LightPool", parent, feet + Vector2.up * 0.05f, new Vector2(width * 2.4f, width * 0.55f), HazardArt.Glow, color, 7);
            pool.gameObject.AddComponent<CinematicFx>().Setup(pool, CinematicFx.Kind.Pillar, width * 2.4f, life, Ui.Alpha(color, 0.7f));
        }

        private static Sprite _beam;
        private static Sprite _spot;

        /// <summary>빛기둥 그림. 가로 가운데가 밝고, 아래 끝은 짧게, 위로는 길게 사라진다. 기준점은 아래 가운데.</summary>
        public static Sprite BeamSprite
        {
            get
            {
                if (_beam == null) _beam = BuildBeam(32, 128);
                return _beam;
            }
        }

        /// <summary>가운데가 뚫리고 가장자리로 갈수록 어두워지는 그림. 컷신에서 인물들 둘레만 밝게 남긴다.</summary>
        public static Sprite SpotSprite
        {
            get
            {
                if (_spot == null) _spot = BuildSpot(128);
                return _spot;
            }
        }

        private static Sprite BuildBeam(int width, int height)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float bottom = Mathf.Clamp01(v / 0.06f);
                float top = Mathf.Clamp01((1f - v) / 0.55f);
                float along = bottom * bottom * (3f - 2f * bottom) * top;
                for (int x = 0; x < width; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / width * 2f - 1f);
                    float across = Mathf.Clamp01(1f - u);
                    float a = across * across * (0.5f + 0.5f * across) * along;
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(a)));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), width);
            sprite.name = "CinematicBeam";
            return sprite;
        }

        private static Sprite BuildSpot(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float t = Mathf.Clamp01((r - 0.22f) / 0.7f);
                    float a = t * t * (3f - 2f * t);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * a));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "CinematicSpot";
            return sprite;
        }

        private static Sprite BuildRays(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float angle = Mathf.Atan2(v, u);
                    // 굵기가 다른 빛살 두 벌을 겹친다.
                    float spokes = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 12f), 6f);
                    float thin = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 12f + Mathf.PI), 14f) * 0.6f;
                    float fall = Mathf.Clamp01(1f - r);
                    float a = (spokes + thin) * fall * fall * Mathf.Clamp01(r * 6f) + Mathf.Clamp01(1f - r * 8f) * 0.5f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(a)));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "CinematicRays";
            return sprite;
        }
    }

    /// <summary>빛살, 섬광, 빛기둥 하나의 움직임. 실제 시간으로 커지고 돌고 사라진 뒤 스스로 지운다.</summary>
    public sealed class CinematicFx : MonoBehaviour
    {
        public enum Kind
        {
            Rays,
            Flare,
            Pillar,
        }

        private SpriteRenderer _renderer;
        private Kind _kind;
        private float _size;
        private float _life;
        private float _born;
        private Color _color;
        private Vector3 _scale;
        private float _spin;

        public void Setup(SpriteRenderer renderer, Kind kind, float size, float life, Color color)
        {
            _renderer = renderer;
            _kind = kind;
            _size = size;
            _life = Mathf.Max(0.05f, life);
            _born = Time.unscaledTime;
            _color = color;
            _scale = renderer.transform.localScale;
            _spin = Random.value < 0.5f ? -14f : 14f;
            Step();
        }

        private void Update()
        {
            Step();
        }

        private void Step()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _born) / _life);
            if (_renderer == null) return;
            Color c = _color;
            switch (_kind)
            {
                case Kind.Rays:
                {
                    // 빠르게 퍼지고 천천히 돌며 옅어진다.
                    float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 3f), 3f);
                    float s = _size * (0.35f + 0.65f * grow) * (1f + 0.15f * t);
                    transform.localScale = new Vector3(s, s, 1f);
                    transform.localRotation = Quaternion.Euler(0f, 0f, _spin * t * _life);
                    c.a *= (1f - t) * (1f - t) * Mathf.Clamp01(t * 12f);
                    break;
                }
                case Kind.Flare:
                {
                    float s = _size * (0.6f + 0.8f * t);
                    transform.localScale = new Vector3(s, s, 1f);
                    c.a *= (1f - t) * (1f - t);
                    break;
                }
                default:
                {
                    // 빛기둥: 가늘게 내려와 굵어지고, 끝에는 가늘어지며 사라진다.
                    float rise = Mathf.Clamp01(t * 5f);
                    float fade = t < 0.65f ? 1f : 1f - (t - 0.65f) / 0.35f;
                    float w = Mathf.Lerp(0.2f, 1f, rise) * Mathf.Lerp(1f, 0.4f, Mathf.Clamp01((t - 0.65f) / 0.35f));
                    transform.localScale = new Vector3(_scale.x * w, _scale.y, 1f);
                    c.a *= rise * fade * (0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 18f));
                    break;
                }
            }
            _renderer.color = c;
            if (t >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>
    /// 컷신 동안 카메라에 붙어 화면 가장자리의 땅과 배경을 어둡게 덮는다. 인물(그리는 순서 7 이상)은 덮지 않아서
    /// 어둠 속에 인물들만 떠오른다. 실제 시간으로 천천히 짙어지고, Release하면 옅어진 뒤 스스로 지운다.
    /// </summary>
    public sealed class CinematicSpotlight : MonoBehaviour
    {
        /// <summary>땅(0~4)과 땅 그림자 위, 마을 사람(7)과 인물들 아래.</summary>
        public const int SortingOrder = 5;
        private const float FadeInSpeed = 0.9f;
        private const float FadeOutSpeed = 2.8f;
        /// <summary>화면보다 조금 크게 덮어서 가장자리가 비지 않게 한다.</summary>
        private const float Cover = 1.12f;

        private SpriteRenderer _renderer;
        private Camera _camera;
        private Color _color;
        private float _strength;
        private float _alpha;
        private float _target;
        private bool _releasing;

        public static CinematicSpotlight Begin(Camera camera, Color color, float strength)
        {
            if (camera == null) return null;
            var go = new GameObject("CinematicSpotlight");
            go.transform.SetParent(camera.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, -camera.transform.position.z);
            var spotlight = go.AddComponent<CinematicSpotlight>();
            spotlight._camera = camera;
            spotlight._color = color;
            spotlight._strength = Mathf.Clamp01(strength);
            spotlight._target = 1f;
            spotlight._renderer = HazardArt.Create("Spot", go.transform, Vector2.zero, Vector2.one, Cinematics.SpotSprite, Color.clear, SortingOrder);
            spotlight.Step();
            return spotlight;
        }

        /// <summary>천천히 옅어지고 사라진다.</summary>
        public void Release()
        {
            _releasing = true;
            _target = 0f;
        }

        private void LateUpdate()
        {
            Step();
        }

        private void Step()
        {
            if (_camera == null)
            {
                Destroy(gameObject);
                return;
            }
            float speed = _target > _alpha ? FadeInSpeed : FadeOutSpeed;
            _alpha = Mathf.MoveTowards(_alpha, _target, Time.unscaledDeltaTime * speed);
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            _renderer.transform.localScale = new Vector3(halfWidth * 2f * Cover, halfHeight * 2f * Cover, 1f);
            float eased = _alpha * _alpha * (3f - 2f * _alpha);
            Color c = _color;
            c.a = _strength * eased;
            _renderer.color = c;
            if (_releasing && _alpha <= 0.001f) Destroy(gameObject);
        }
    }
}
