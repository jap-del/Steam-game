using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 발밑 그림자: 캐릭터 바로 아래 땅에 드리우는 납작하고 둥근 그늘. 캐릭터가 땅에 붙어 있는 것처럼 보이게 한다.
    /// 뛰어오르거나 날면 그늘이 작아지고 옅어지며, 아래에 땅이 없으면(구덩이 위) 사라진다.
    /// 캐릭터의 몸 그림이 꺼지면(컷신에서 숨거나 쓰러져 사라지면) 같이 꺼진다.
    /// 그늘은 캐릭터의 자식이 아니라 같은 방에 따로 두어, 캐릭터가 뒤집히거나 커져도 모양이 그대로다.
    /// </summary>
    public sealed class GroundShadow : MonoBehaviour
    {
        /// <summary>이 높이보다 높이 뜨면 그늘이 다 사라진다(유닛).</summary>
        private const float MaxHeight = 5f;
        private const int SortingOrder = 4;

        private Transform _owner;
        private SpriteRenderer _body;
        private SpriteRenderer _blot;
        private float _width;
        private float _feet;
        private float _alpha;

        /// <summary>
        /// owner의 발밑에 그늘을 단다. feetOffset은 owner 위치에서 발까지 내려가는 거리, width는 그늘의 너비(유닛).
        /// body가 꺼져 있으면 그늘도 보이지 않는다.
        /// </summary>
        public static GroundShadow Attach(Transform owner, SpriteRenderer body, float feetOffset, float width, float alpha = 0.45f)
        {
            if (owner == null) return null;
            var go = new GameObject(owner.name + "GroundShadow");
            go.transform.SetParent(owner.parent, false);
            var shadow = go.AddComponent<GroundShadow>();
            shadow._owner = owner;
            shadow._body = body;
            shadow._feet = feetOffset;
            shadow._width = width;
            shadow._alpha = alpha;
            shadow._blot = HazardArt.Create("Blot", go.transform, Vector2.zero, new Vector2(width, width * 0.28f), HazardArt.Glow,
                new Color(0f, 0f, 0f, alpha), SortingOrder);
            shadow.LateUpdate();
            return shadow;
        }

        private void LateUpdate()
        {
            if (_owner == null)
            {
                Destroy(gameObject);
                return;
            }
            bool visible = _owner.gameObject.activeInHierarchy && (_body == null || (_body.enabled && _body.color.a > 0.05f));
            if (!visible)
            {
                _blot.enabled = false;
                return;
            }

            Vector2 feet = (Vector2)_owner.position + Vector2.down * _feet;
            const float lift = 0.15f;
            float distance = Combat.SolidDistanceBelow(feet + Vector2.up * lift, MaxHeight + lift);
            if (distance < 0f)
            {
                _blot.enabled = false;
                return;
            }
            float height = Mathf.Max(0f, distance - lift);
            float near = 1f - Mathf.Clamp01(height / MaxHeight);
            _blot.enabled = true;
            transform.position = new Vector3(feet.x, feet.y + lift - distance + 0.02f, 0f);
            float scale = Mathf.Lerp(0.45f, 1f, near);
            transform.localScale = new Vector3(scale, scale, 1f);
            Color color = _blot.color;
            color.a = _alpha * near * near * (_body != null ? _body.color.a : 1f);
            _blot.color = color;
        }
    }
}
