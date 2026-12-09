using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 플레이어의 몇 초 전 행동을 같은 자리에서 그대로 재현하는 분신.
    /// 충돌체가 없어서 피해를 받지 않고, 공격만 적에게 닿는다.
    /// 고정하면 그 자리에 멈춰 서서 플레이어가 공격할 때 함께 공격한다.
    /// </summary>
    public sealed class ShadowClone : MonoBehaviour
    {
        /// <summary>새 그림일 때 고정된 분신에 덮는 보랏빛.</summary>
        private static readonly Color AnchoredGlow = new Color(0.75f, 0.55f, 1f, 0.35f);
        /// <summary>굶주린 그림자에게 빼앗긴 분신에 덮는 검붉은 빛.</summary>
        private static readonly Color StolenGlow = new Color(0.55f, 0.05f, 0.12f, 0.6f);
        private const float AttackPoseTime = 0.22f;

        private SpriteRenderer _body;
        private SpriteRenderer _slash;
        private PixelRig _rig;
        private Color _bodyColor;
        private float _poseTimer;
        private Vector2 _previous;
        private Vector2 _target;
        private float _slashTimer;
        private float _slashScale = 1f;
        private bool _active;
        private bool _anchored;
        private bool _suppressed;
        private bool _stolen;
        private float _power = 1f;

        /// <summary>나타나 있는지. 사라져 있는(베이거나 어둠 속인) 분신은 나타나 있지 않은 것으로 친다.</summary>
        public bool IsActive => _active && !_suppressed;
        public bool IsStolen => _stolen;
        public bool IsAnchored => _anchored;
        public Vector2 Position => _target;

        public void Build(Vector2 bodySize, float slashScale, float alpha)
        {
            _slashScale = slashScale;
            _bodyColor = new Color(0.45f, 0.25f, 0.85f, alpha);
            _body = PrototypeArt.CreateBox("Body", transform, Vector2.zero, bodySize, _bodyColor, 9);
            // 새 그림이면 플레이어 그림을 보랏빛 그림자 색으로 바꾼 그림 판을 쓰고, 플레이어가 그때 보이던 자세를 따라 한다.
            _rig = PixelRig.Attach(_body, "PlayerShadow", bodySize);
            if (_rig != null)
            {
                _bodyColor = new Color(1f, 1f, 1f, alpha);
                _body.color = _bodyColor;
            }
            else
            {
                // 예전 그림이면 플레이어와 같은 그림을 한 가지 색으로만 칠한 실루엣이다.
                PixelSprites.Dress(_body, "Player", bodySize, false);
            }
            _slash = PrototypeArt.CreateBox("Slash", transform, Vector2.zero, Combat.SlashSize * slashScale, new Color(0.7f, 0.5f, 1f, 0.6f), 11);
            PixelSprites.Dress(_slash, "Slash", Combat.SlashSize * slashScale);
            _slash.enabled = false;
            _body.enabled = false;
        }

        /// <summary>플레이어가 매 물리 틱마다 호출한다. frame은 지연 시간만큼 과거의 플레이어 상태다.</summary>
        public void Replay(ShadowFrame frame, float damage)
        {
            // 고정된 동안에는 과거 행동을 따라 하지 않는다.
            if (_anchored) return;

            if (!_active)
            {
                _active = true;
                _previous = frame.Position;
                _body.enabled = !_suppressed;
            }
            else
            {
                _previous = _target;
            }
            _target = frame.Position;
            PixelSprites.Face(_body, frame.Facing);
            if (_rig != null && frame.Pose >= 0) _rig.ShowFrame(frame.Pose);

            if (frame.Attacked && !_suppressed) Attack(frame.Position, frame.Facing, damage);
        }

        /// <summary>분신을 숨기거나 다시 보인다. 숨은 동안에도 기록을 따라 자리는 옮겨 간다. 바뀔 때만 그림을 켜고 끈다.</summary>
        public void SetSuppressed(bool suppressed)
        {
            if (_suppressed == suppressed) return;
            _suppressed = suppressed;
            if (_body == null) return;
            if (suppressed)
            {
                _body.enabled = false;
                _slash.enabled = false;
                _anchored = false;
            }
            else if (_active)
            {
                _body.enabled = true;
                ApplyLook();
            }
        }

        /// <summary>분신의 짙기(0~1). 옅을수록 투명해진다.</summary>
        public void SetPower(float power)
        {
            power = Mathf.Clamp01(power);
            if (Mathf.Abs(power - _power) < 0.01f) return;
            _power = power;
            ApplyLook();
        }

        /// <summary>빼앗긴 분신은 검붉게 물들고, 칼이 적이 아니라 나를 벤다.</summary>
        public void SetStolen(bool stolen)
        {
            _stolen = stolen;
            ApplyLook();
        }

        /// <summary>고정, 빼앗김, 짙기에 맞춰 색을 다시 칠한다.</summary>
        private void ApplyLook()
        {
            if (_body == null) return;
            float fade = Mathf.Lerp(0.2f, 1f, _power);
            if (_rig != null)
            {
                Color body = _anchored ? new Color(1f, 1f, 1f, 0.95f) : _bodyColor;
                body.a *= fade;
                _body.color = body;
                _rig.SetFlash(_stolen ? StolenGlow : (_anchored ? AnchoredGlow : Color.clear));
            }
            else
            {
                Color body = _stolen ? new Color(0.5f, 0.08f, 0.15f, 0.9f) : (_anchored ? new Color(0.75f, 0.55f, 1f, 0.9f) : _bodyColor);
                body.a *= fade;
                _body.color = body;
            }
        }

        /// <summary>고정하면 지금 자리에 멈추고, 풀면 다시 과거 행동을 따라 한다.</summary>
        public void SetAnchored(bool anchored)
        {
            if (!_active) return;

            _anchored = anchored;
            _previous = _target;
            ApplyLook();
            if (_rig != null)
            {
                // 멈춰 선 동안에는 제자리에서 숨 쉬는 그림을 보여 준다.
                if (anchored) _rig.Play("idle");
                _poseTimer = 0f;
            }
        }

        /// <summary>고정된 분신이 플레이어의 공격에 맞춰 바로 공격한다.</summary>
        public void AttackNow(int facing, float damage)
        {
            if (!IsActive) return;
            Attack(_target, facing, damage);
            if (_rig != null)
            {
                _rig.Restart("attack");
                _poseTimer = AttackPoseTime;
            }
        }

        public void MoveTo(Vector2 position)
        {
            _previous = position;
            _target = position;
        }

        private void Attack(Vector2 origin, int facing, float damage)
        {
            if (_stolen)
            {
                // 빼앗긴 분신의 칼은 나를 벤다.
                PrototypeGame game = PrototypeGame.Current;
                PlayerController player = game != null ? game.Player : null;
                if (player != null)
                {
                    Vector2 center = origin + new Vector2(facing * Combat.SlashReach * _slashScale, 0f);
                    Vector2 half = Combat.SlashSize * _slashScale * 0.5f;
                    Vector2 delta = player.Position - center;
                    if (Mathf.Abs(delta.x) <= half.x + 0.4f && Mathf.Abs(delta.y) <= half.y + 0.7f) player.TakeDamage(1, origin.x);
                }
            }
            else
            {
                // 가까이에 적이 있으면 그쪽을 보고 공격한다. 헛손질을 줄이기 위함이다.
                facing = Combat.FacingToNearestEnemy(origin, facing, 2.6f * _slashScale);
                Combat.Slash(origin, facing, damage, HitSource.Shadow, _slashScale);
            }
            _slash.transform.localPosition = new Vector3(facing * Combat.SlashReach * _slashScale, 0f, 0f);
            PixelSprites.Face(_slash, facing);
            PixelSprites.Face(_body, facing);
            _slash.enabled = true;
            _slashTimer = 0.12f;
        }

        private void Update()
        {
            if (!_active) return;

            // 물리 틱 사이를 부드럽게 이어서 보여 준다.
            float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            Vector2 shown = Vector2.Lerp(_previous, _target, t);
            transform.position = new Vector3(shown.x, shown.y, 0f);

            if (_slashTimer > 0f)
            {
                _slashTimer -= Time.deltaTime;
                if (_slashTimer <= 0f) _slash.enabled = false;
            }

            if (_poseTimer > 0f)
            {
                _poseTimer -= Time.deltaTime;
                // 고정된 채로 휘두른 뒤에는 다시 제자리 자세로 돌아간다.
                if (_poseTimer <= 0f && _anchored && _rig != null) _rig.Play("idle");
            }
        }
    }
}
