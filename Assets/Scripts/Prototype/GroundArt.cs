using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 지형의 이음매를 자연스럽게 하는 작은 그림들. 코드로 만든다(텍스처 파일이 없다).
    ///   MossDrip: 윗면의 이끼가 모서리에서 옆면으로 흘러내린 모양. 오른쪽 모서리 기준이고, 왼쪽은 뒤집어 쓴다.
    ///   Tuft: 벽 밑동에 돋아 벽을 타고 오르는 풀포기.
    ///   Fade: 아래가 진하고 위로 갈수록 사라지는 띠. 블록이 땅에 닿은 곳의 그늘에 쓴다.
    ///   Disc: 가장자리가 계단처럼 깎인 둥근 판. 배경의 해, 달, 나무 잎에 쓴다.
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
