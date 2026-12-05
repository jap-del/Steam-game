using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 끝나지 않는 밤의 검은 달. 천천히 플레이어를 쫓아가다가, 닿거나 시간이 다 되면 터진다.
    /// 터지는 자리는 잠깐 예고된다. 대시로 지나가면 몸에 닿아도 다치지 않는다.
    /// </summary>
    public sealed class HomingOrb : MonoBehaviour
    {
        private PlayerController _player;
        private Vector2 _velocity;
        private float _speed;
        private float _turn;
        private float _life;
        private float _burstSize;
        private Color _color;
        private SpriteRenderer _body;
        private SpriteRenderer _glow;

        public static HomingOrb Spawn(Vector2 origin, float speed, float turnRate, float life, float burstSize, Color color)
        {
            PrototypeGame game = PrototypeGame.Current;
            if (game == null || game.RoomRoot == null || game.Player == null) return null;
            var go = new GameObject("HomingOrb");
            go.transform.SetParent(game.RoomRoot, false);
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            var orb = go.AddComponent<HomingOrb>();
            orb._player = game.Player;
            orb._speed = speed;
            orb._turn = turnRate;
            orb._life = life;
            orb._burstSize = burstSize;
            orb._color = color;
            Vector2 toPlayer = game.Player.Position - origin;
            orb._velocity = (toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : Vector2.up) * speed;
            orb._glow = HazardArt.Create("Glow", go.transform, Vector2.zero, new Vector2(1.8f, 1.8f), HazardArt.Soft, HazardArt.WithAlpha(color, 0.35f), 14);
            orb._body = RaidArt.Create("Moon", go.transform, origin, new Vector2(0.8f, 0.8f), RaidArt.Disc, new Color(0.06f, 0.04f, 0.12f, 1f), 15);
            RaidArt.Create("Rim", go.transform, origin, new Vector2(0.86f, 0.86f), RaidArt.Ring, color, 16);
            return orb;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _life -= dt;
            if (_player == null || _life <= 0f)
            {
                Burst();
                return;
            }

            Vector2 position = transform.position;
            Vector2 want = (_player.Position - position).normalized * _speed;
            _velocity = Vector2.MoveTowards(_velocity, want, _turn * dt);
            position += _velocity * dt;
            transform.position = new Vector3(position.x, position.y, 0f);
            _glow.color = HazardArt.WithAlpha(_color, 0.25f + 0.15f * Mathf.Sin(Time.time * 8f));

            Vector2 offset = _player.Position - position;
            if (Mathf.Abs(offset.x) < 0.7f && Mathf.Abs(offset.y) < 0.95f)
            {
                if (_player.TakeDamage(1, position.x)) Burst();
            }
        }

        private void Burst()
        {
            Hazard.Spawn(transform.position, new Vector2(_burstSize, _burstSize), 0.3f, 0.2f, _color);
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 첫 번째 해의 아이의 햇무리 고리. 몸에서 둥근 고리가 퍼져 나가며, 고리 띠에 걸린 플레이어를 다치게 한다.
    /// 고리 안쪽과 바깥쪽은 안전하다. 대시로 띠를 지나가면 다치지 않는다.
    /// </summary>
    public sealed class RingWave : MonoBehaviour
    {
        private const float Band = 0.45f;

        private PlayerController _player;
        private float _radius;
        private float _maxRadius;
        private float _speed;
        private float _delay;
        private bool _hit;
        private Color _color;
        private SpriteRenderer _ring;
        private SpriteRenderer _inner;

        public static RingWave Spawn(Vector2 center, float delay, float maxRadius, float speed, Color color)
        {
            PrototypeGame game = PrototypeGame.Current;
            if (game == null || game.RoomRoot == null) return null;
            var go = new GameObject("RingWave");
            go.transform.SetParent(game.RoomRoot, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var wave = go.AddComponent<RingWave>();
            wave._player = game.Player;
            wave._delay = delay;
            wave._maxRadius = maxRadius;
            wave._speed = speed;
            wave._color = color;
            wave._radius = 0.4f;
            wave._ring = RaidArt.Create("Ring", go.transform, center, Vector2.one, RaidArt.Ring, HazardArt.WithAlpha(color, 0.5f), 6);
            wave._inner = RaidArt.Create("Inner", go.transform, center, Vector2.one, RaidArt.Ring, HazardArt.WithAlpha(Color.white, 0.4f), 6);
            wave.Resize();
            return wave;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_delay > 0f)
            {
                // 예고: 몸 둘레에서 고리가 깜빡인다.
                _delay -= dt;
                bool blink = Mathf.FloorToInt(Time.time * 14f) % 2 == 0;
                _ring.color = HazardArt.WithAlpha(_color, blink ? 0.9f : 0.4f);
                return;
            }

            _radius += _speed * dt;
            Resize();
            float fade = 1f - Mathf.Clamp01((_radius - _maxRadius * 0.8f) / (_maxRadius * 0.2f));
            _ring.color = HazardArt.WithAlpha(_color, 0.9f * fade);
            _inner.color = HazardArt.WithAlpha(Color.white, 0.5f * fade);

            if (!_hit && _player != null)
            {
                float distance = Vector2.Distance(_player.Position, transform.position);
                if (Mathf.Abs(distance - _radius) <= Band + 0.35f && _player.TakeDamage(1, transform.position.x)) _hit = true;
            }
            if (_radius >= _maxRadius) Destroy(gameObject);
        }

        private void Resize()
        {
            float d = _radius * 2f;
            _ring.transform.localScale = new Vector3(d, d, 1f);
            _inner.transform.localScale = new Vector3(Mathf.Max(0.01f, d - Band), Mathf.Max(0.01f, d - Band), 1f);
        }
    }

    /// <summary>
    /// 첫 번째 해의 아이의 뻗는 빛. 몸에서 플레이어 쪽으로 가는 가는 줄이 플레이어를 따라가다가(조준),
    /// 멈춘 뒤 잠깐 있다가 굵은 빛줄기로 터진다. 비스듬한 줄이라서 줄에서 벗어나거나 대시로 피한다.
    /// </summary>
    public sealed class LineBeam : MonoBehaviour
    {
        private Transform _source;
        private PlayerController _player;
        private Vector2 _from;
        private Vector2 _direction;
        private float _track;
        private float _lock;
        private float _active;
        private float _width;
        private float _length;
        private bool _hit;
        private bool _fired;
        private Color _color;
        private SpriteRenderer _line;
        private SpriteRenderer _core;

        public static LineBeam Spawn(Transform source, float trackTime, float lockTime, float activeTime, float width, float length, Color color)
        {
            PrototypeGame game = PrototypeGame.Current;
            if (game == null || game.RoomRoot == null || source == null) return null;
            var go = new GameObject("LineBeam");
            go.transform.SetParent(game.RoomRoot, false);
            var beam = go.AddComponent<LineBeam>();
            beam._source = source;
            beam._player = game.Player;
            beam._track = trackTime;
            beam._lock = lockTime;
            beam._active = activeTime;
            beam._width = width;
            beam._length = length;
            beam._color = color;
            beam._line = PrototypeArt.CreateBox("Aim", go.transform, Vector2.zero, new Vector2(length, 0.07f), HazardArt.WithAlpha(color, 0.7f), 6);
            beam._core = PrototypeArt.CreateBox("Core", go.transform, Vector2.zero, new Vector2(length, width), HazardArt.WithAlpha(color, 0f), 6);
            beam.Aim();
            return beam;
        }

        private void Aim()
        {
            if (_source != null) _from = _source.position;
            Vector2 to = _player != null ? _player.Position : _from + Vector2.right;
            Vector2 span = to - _from;
            _direction = span.sqrMagnitude > 0.01f ? span.normalized : Vector2.right;
            transform.position = new Vector3(_from.x + _direction.x * _length * 0.5f, _from.y + _direction.y * _length * 0.5f, 0f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_track > 0f)
            {
                _track -= dt;
                Aim();
                return;
            }
            if (_lock > 0f)
            {
                // 멈춘 뒤에는 줄이 깜빡이며 굵어진다.
                _lock -= dt;
                bool blink = Mathf.FloorToInt(Time.time * 18f) % 2 == 0;
                _line.color = HazardArt.WithAlpha(blink ? Color.white : _color, 0.9f);
                _line.transform.localScale = new Vector3(_length, 0.07f + 0.1f * (1f - Mathf.Clamp01(_lock / 0.4f)), 1f);
                return;
            }
            if (!_fired)
            {
                _fired = true;
                _line.enabled = false;
                Sfx.Play(Sound.Beam, 0.7f);
            }

            _active -= dt;
            _core.color = HazardArt.WithAlpha(Color.Lerp(_color, Color.white, 0.4f), 0.9f * Mathf.Clamp01(_active / 0.1f + 0.3f));
            if (!_hit && _player != null)
            {
                Vector2 offset = _player.Position - _from;
                float along = Vector2.Dot(offset, _direction);
                float across = Mathf.Abs(offset.x * _direction.y - offset.y * _direction.x);
                if (along > 0f && along < _length && across < _width * 0.5f + 0.45f && _player.TakeDamage(1, _from.x)) _hit = true;
            }
            if (_active <= 0f) Destroy(gameObject);
        }
    }
}
