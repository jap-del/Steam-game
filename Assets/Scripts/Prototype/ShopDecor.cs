using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>진열대 위에 떠 있는 상점 물건. 천천히 위아래로 떠다닌다. 팔리면 멈춘다.</summary>
    public sealed class HoverBob : MonoBehaviour
    {
        public float Amplitude = 0.08f;
        public float Speed = 2.2f;
        private Vector3 _home;
        private float _phase;

        private void Start()
        {
            _home = transform.localPosition;
            // 물건마다 박자가 조금씩 어긋나게 자리로 정한다.
            _phase = _home.x * 1.7f;
        }

        private void Update()
        {
            transform.localPosition = _home + new Vector3(0f, Mathf.Sin(Time.time * Speed + _phase) * Amplitude, 0f);
        }
    }

    /// <summary>등불 빛 번짐. 촛불처럼 조금씩 흔들린다.</summary>
    public sealed class LampFlicker : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private float _alpha;
        private float _seed;

        private void Start()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _alpha = _renderer != null ? _renderer.color.a : 0f;
            _seed = transform.position.x * 3.1f;
        }

        private void Update()
        {
            if (_renderer == null) return;
            float t = Time.time + _seed;
            float flicker = 0.85f + 0.1f * Mathf.Sin(t * 7.3f) + 0.05f * Mathf.Sin(t * 17.9f);
            Color color = _renderer.color;
            color.a = _alpha * flicker;
            _renderer.color = color;
        }
    }
}
