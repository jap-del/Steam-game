using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 지형의 이음매를 자연스럽게 하는 작은 그림들. 코드로 만든다(텍스처 파일이 없다).
    ///   MossDrip: 윗면의 이끼가 모서리에서 옆면으로 흘러내린 모양. 오른쪽 모서리 기준이고, 왼쪽은 뒤집어 쓴다.
    ///   Tuft: 벽 밑동에 돋아 벽을 타고 오르는 풀포기.
    ///   Fade: 아래가 진하고 위로 갈수록 사라지는 띠. 블록이 땅에 닿은 곳의 그늘에 쓴다.
    ///   Disc: 가장자리가 계단처럼 깎인 둥근 판. 나무 잎에 쓴다. 하늘의 해와 달은 크게 걸어도 깨지지 않는 Orb를 쓴다.
    /// 이끼와 풀은 회색으로 그려 두고 지역의 이끼 색을 곱해 쓴다(Cap 타일과 같은 방식).
    /// </summary>
    public static class GroundArt
    {
        public const float PixelsPerUnit = 32f;

        private static Sprite _mossDrip;
        private static Sprite _tuft;
        private static Sprite _fade;
        private static Sprite _disc;

        /// <summary>폭 4픽셀, 높이 16픽셀. 바깥쪽 열이 가장 길게 흘러내린다.</summary>
        public static Sprite MossDrip
        {
            get
            {
                if (_mossDrip == null)
                {
                    int[] lengths = { 5, 9, 13, 16 };
                    _mossDrip = Build("GroundMossDrip", 4, 16, (x, y) =>
                    {
                        // y는 위에서부터 센다.
                        int length = lengths[x];
                        if (y >= length) return Color.clear;
                        float level = y == 0 ? 0.98f : (y == length - 1 ? 0.42f : 0.7f - 0.012f * y);
                        if ((x + y) % 5 == 0 && y > 1 && y < length - 1) level += 0.12f;
                        return new Color(level, level, level, 1f);
                    }, new Vector2(1f, 1f));
                }
                return _mossDrip;
            }
        }

        /// <summary>폭 10픽셀, 높이 7픽셀. 벽 쪽(오른쪽)이 높이 자란 풀포기.</summary>
        public static Sprite Tuft
        {
            get
            {
                if (_tuft == null)
                {
                    int[] heights = { 1, 2, 2, 3, 2, 4, 3, 5, 6, 7 };
                    _tuft = Build("GroundTuft", 10, 7, (x, y) =>
                    {
                        // 여기서 y는 아래에서부터 센다.
                        int h = heights[x];
                        if (y >= h) return Color.clear;
                        float level = y == h - 1 ? 0.95f : 0.6f + 0.05f * y;
                        return new Color(level, level, level, 1f);
                    }, new Vector2(1f, 0f), true);
                }
                return _tuft;
            }
        }

        /// <summary>높이 16픽셀의 세로 그라데이션. 아래가 불투명하다.</summary>
        public static Sprite Fade
        {
            get
            {
                if (_fade == null)
                {
                    _fade = Build("GroundFade", 1, 16, (x, y) =>
                    {
                        float t = 1f - y / 15f;
                        return new Color(1f, 1f, 1f, t * t);
                    }, new Vector2(0.5f, 0f), true);
                }
                return _fade;
            }
        }

        /// <summary>지름 16픽셀(0.5유닛)의 둥근 판. 가운데가 기준점이다. 크기는 localScale로 키운다.</summary>
        public static Sprite Disc
        {
            get
            {
                if (_disc == null)
                {
                    _disc = Build("GroundDisc", 16, 16, (x, y) =>
                    {
                        float dx = x - 7.5f;
                        float dy = y - 7.5f;
                        return dx * dx + dy * dy <= 64f ? Color.white : Color.clear;
                    }, new Vector2(0.5f, 0.5f), true);
                }
                return _disc;
            }
        }

        /// <summary>
        /// 텍스처를 한 칸씩 칠해 스프라이트를 만든다. paint(x, y)의 y는 bottomUp이면 아래에서부터, 아니면 위에서부터 센다.
        /// </summary>
        private static Sprite Build(string name, int width, int height, System.Func<int, int, Color> paint, Vector2 pivot, bool bottomUp = false)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int row = bottomUp ? y : height - 1 - y;
                    texture.SetPixel(x, row, paint(x, y));
                }
            }
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> Orbs = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>
        /// 하늘의 해, 달, 햇무리. 지름 diameter유닛을 1/8유닛 칸으로 그린 둥근 판이라, 크게 걸어도 가장자리가 큰 계단으로 깨지지 않는다.
        /// core는 지름 중 진한 가운데의 비율이다. 그 밖은 세 겹의 띠로 점점 옅어진다(1이면 띠 없이 꽉 찬 판).
        /// ring이 0보다 크면 판 대신 그 두께(유닛)의 가는 고리만 그린다.
        /// </summary>
        public static SpriteRenderer Orb(string name, Transform parent, Vector2 center, float diameter, Color color, int sortingOrder, float core = 1f, float ring = 0f)
        {
            int px = Mathf.Clamp(Mathf.RoundToInt(diameter * 8f), 8, 256);
            int ringPx = ring > 0f ? Mathf.Max(1, Mathf.RoundToInt(ring * px / diameter)) : 0;
            string key = px + "/" + Mathf.RoundToInt(core * 100f) + "/" + ringPx;
            Sprite sprite;
            if (!Orbs.TryGetValue(key, out sprite) || sprite == null)
            {
                float radius = px * 0.5f;
                float coreRadius = radius * Mathf.Clamp01(core);
                var texture = new Texture2D(px, px, TextureFormat.RGBA32, false);
                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < px; y++)
                {
                    for (int x = 0; x < px; x++)
                    {
                        float dx = x + 0.5f - radius;
                        float dy = y + 0.5f - radius;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = 0f;
                        if (ringPx > 0)
                        {
                            alpha = d <= radius && d > radius - ringPx ? 1f : 0f;
                        }
                        else if (d <= coreRadius)
                        {
                            alpha = 1f;
                        }
                        else if (d <= radius)
                        {
                            // 바깥 띠 셋: 진한 쪽부터 0.55, 0.3, 0.14.
                            float t = (d - coreRadius) / Mathf.Max(0.001f, radius - coreRadius);
                            alpha = t < 0.34f ? 0.55f : (t < 0.67f ? 0.3f : 0.14f);
                        }
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                sprite = Sprite.Create(texture, new Rect(0f, 0f, px, px), new Vector2(0.5f, 0.5f), px / diameter);
                sprite.name = "SkyOrb" + key;
                Orbs[key] = sprite;
            }
            return Place(name, parent, sprite, center, color, sortingOrder);
        }

        /// <summary>그림 하나를 놓는다. flip이면 좌우를 뒤집는다. 크기는 그림 그대로(32픽셀이 1유닛)다.</summary>
        public static SpriteRenderer Place(string name, Transform parent, Sprite sprite, Vector2 position, Color color, int sortingOrder, bool flip = false, Vector2 scale = default(Vector2))
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(position.x, position.y, 0f);
            if (scale != default(Vector2)) go.transform.localScale = new Vector3(scale.x, scale.y, 1f);

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.flipX = flip;
            renderer.sortingOrder = sortingOrder;
            Material material = PrototypeArt.UnlitMaterial;
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }
    }
}
