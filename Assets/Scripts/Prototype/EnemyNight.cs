using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 5스테이지 "첫 밤의 숲"의 보스 둘. 화면에는 풀이를 알려 주지 않는다. 아래는 개발자용 정답이다.
    ///
    /// 굶주린 그림자 (5-3 중간 보스)
    ///   공격: 턱 닫기(내 양옆에서 턱이 미끄러져 와 가운데서 닫힌다), 검은 늪(바닥에 한동안 남는 늪 셋),
    ///         그림자 손(분신 자리에서 먼저, 내 자리에서 조금 뒤에 손이 솟는다).
    ///   기믹, 주인 찾기(체력 75%부터): 가끔 분신을 끌어가 빼앗는다. 빼앗긴 분신은 검붉게 물들어 계속 나를 따라 하지만,
    ///     칼과 몸이 나를 다치게 한다. 분신을 품은 동안 보스는 공격을 받지 않고 체력이 조금씩 찬다.
    ///     12초 안에 되찾지 못하면 분신을 삼켜 체력을 크게 채우고, 분신은 한동안 돌아오지 않는다.
    ///     풀이: 빼앗긴 분신을 고정(Q)한 뒤, 고정이 풀리기 전에 자리 바꾸기(K)를 하면 되찾는다. 고정하지 않고 바꾸려 하면 튕겨 난다.
    ///     되찾으면 보스가 토해 내며 무너진다.
    ///   체력 40%부터(허기)는 더 자주 빼앗고, 빼앗긴 분신을 고정해도 1.2초만 붙잡힌다.
    ///
    /// 끝나지 않는 밤 (5-6 보스)
    ///   공격: 밤안개(천천히 밀려오는 안개 벽. 대시로 지나간다), 별자리(내 둘레에 별빛 줄이 감옥처럼 그어졌다가,
    ///         줄이 사라진 뒤 그 안이 터진다. 줄이 그어질 때는 가만히, 사라지면 바로 나간다), 검은 달(천천히 쫓아오다 터진다).
    ///   기믹, 꺼지지 않는 밤(체력 65%부터): 방이 어둠에 잠긴다. 빛이 없으니 분신이 사라지고, 어둠 속의 밤은 공격을 받지 않는다.
    ///     어둠 속에서 분신 고정 키(Q)를 누르면 아이 안의 빛이 켜진다. 빛이 있는 동안 분신이 돌아온다.
    ///     밤은 빛을 싫어해 한 번 멀리 물러나지만, 빛이 닿은 밤은 움직이지도 공격하지도 못한다.
    ///     빛이 켜져 있는 동안 빛 속의 밤을 나와 분신이 함께 치면(협공) 밤이 찢겨 어둠이 걷히고 무너진다.
    ///     찢지 못하고 빛이 꺼지면 처음부터 다시 해야 한다. 어둠은 얼마 뒤 다시 내린다.
    ///   체력 30%부터(깊은 밤)는 어둠이 더 빨리 돌아오고 밤이 더 빨리 물러난다.
    /// </summary>
    public sealed partial class Enemy
    {
        // ---- 굶주린 그림자 ----
        private const float StealAt = 0.75f;
        private const float HungerAt = 0.4f;
        private const float StealFirstDelay = 2f;
        private const float StealInterval = 15f;
        private const float StealIntervalHunger = 11f;
        private const float StolenLimit = 12f;
        private const float StolenHealPerSecond = 0.012f;
        private const float SwallowHeal = 0.08f;
        private const float SwallowSuppress = 10f;
        private const float VomitStagger = 5.5f;
        private const float HungerAnchorLimit = 1.2f;
        private const float JawReach = 4f;
        private const float JawSlide = 0.35f;
        private const float MireLife = 6f;

        // ---- 끝나지 않는 밤 ----
        private const float NightAt = 0.65f;
        private const float DeepNightAt = 0.3f;
        private const float NightFirstDelay = 1.5f;
        private const float NightReturn = 9f;
        private const float NightReturnDeep = 6f;
        private const float NightRetreatDelay = 1.2f;
        private const float NightRetreatDelayDeep = 0.8f;
        private const float NightRetreatDistance = 8f;
        private const float NightStagger = 5f;
        private const float FogSpeed = 3.2f;
        private const float FogLife = 5f;

        private static readonly Color HungerTextColor = new Color(0.85f, 0.35f, 0.45f, 1f);
        private static readonly Color JawColor = new Color(0.7f, 0.2f, 0.4f, 1f);
        private static readonly Color MireColor = new Color(0.45f, 0.25f, 0.6f, 1f);
        private static readonly Color HandColor = new Color(0.6f, 0.3f, 0.7f, 1f);
        private static readonly Color NightTextColor = new Color(0.6f, 0.65f, 1f, 1f);
        private static readonly Color FogColor = new Color(0.4f, 0.42f, 0.7f, 1f);
        private static readonly Color StarColor = new Color(0.75f, 0.85f, 1f, 1f);
        private static readonly Color BlackMoonColor = new Color(0.55f, 0.45f, 0.95f, 1f);
        private static readonly Color DarknessColor = new Color(0.01f, 0.01f, 0.04f, 0.8f);

        private static readonly Pattern[] HungryCycle = { Pattern.Jaws, Pattern.Tendrils, Pattern.Mire };
        private static readonly Pattern[] NightCycle = { Pattern.Fog, Pattern.Constellation, Pattern.BlackMoon };

        private bool _hungerPhase;
        private float _stealCooldown;
        private float _stolenTimer;
        private int _reclaimSeen;
        private float _stolenTouchCooldown;
        private float _jawX;

        private bool _nightPhase;
        private bool _night;
        private float _nightTimer;
        private float _retreatTimer;
        private bool _retreated;
        private SpriteRenderer _darkness;

        private bool HoldsShadow => Kind == EnemyKind.HungryShadow && _player != null && _player.ShadowStolen;

        /// <summary>빛 속에 있는 밤인지. 빛이 닿으면 움직이지도 공격하지도 못하고 맞는다.</summary>
        private bool NightInLight => Kind == EnemyKind.EndlessNight && _night && _player != null && _player.IsLit
            && Vector2.Distance(_player.Position, _body.position) <= PlayerController.LightRadius + _size.x * 0.5f;

        private void BuildNight()
        {
            if (Kind == EnemyKind.HungryShadow) _reclaimSeen = _player.ReclaimCount;
        }

        private void TickNight(float dt)
        {
            if (Kind == EnemyKind.HungryShadow) TickHungry(dt);
            else if (Kind == EnemyKind.EndlessNight) TickEndlessNight(dt);
        }

        private void CheckNightPhases()
        {
            if (Kind == EnemyKind.HungryShadow)
            {
                if (_phase == 1 && HealthRatio <= StealAt)
                {
                    _phase = 2;
                    _hungerPhase = true;
                    _stealCooldown = StealFirstDelay;
                    _game.OnBossPhase(this, "주인을 찾는다!");
                }
                else if (_phase == 2 && HealthRatio <= HungerAt)
                {
                    _phase = 3;
                    _baseColor = Color.Lerp(_baseColor, new Color(0.4f, 0.05f, 0.15f, 1f), 0.4f);
                    _game.OnBossPhase(this, "허기!");
                }
            }
            else if (Kind == EnemyKind.EndlessNight)
            {
                if (_phase == 1 && HealthRatio <= NightAt)
                {
                    _phase = 2;
                    _nightPhase = true;
                    _nightTimer = NightFirstDelay;
                    _game.OnBossPhase(this, "꺼지지 않는 밤!");
                }
                else if (_phase == 2 && HealthRatio <= DeepNightAt)
                {
                    _phase = 3;
                    _baseColor = Color.Lerp(_baseColor, new Color(0.08f, 0.06f, 0.2f, 1f), 0.4f);
                    _game.OnBossPhase(this, "깊은 밤!");
                }
            }
        }

        private string NightBarStatus
        {
            get
            {
                if (Kind == EnemyKind.HungryShadow)
                {
                    if (HoldsShadow) return "배부름";
                    return _phase >= 3 ? "허기" : null;
                }
                if (Kind == EnemyKind.EndlessNight)
                {
                    if (_night) return NightInLight ? "빛 속" : "어둠";
                    return _phase >= 3 ? "깊은 밤" : null;
                }
                return null;
            }
        }

        private bool BlockedByNight(HitSource source)
        {
            if (Kind == EnemyKind.HungryShadow && HoldsShadow && _staggerTimer <= 0f) return Block("배부름", HungerTextColor);
            if (Kind == EnemyKind.EndlessNight && _night && _staggerTimer <= 0f && !NightInLight) return Block("어둠", NightTextColor);
            return false;
        }

        /// <summary>빛 속의 밤을 협공하면 밤이 찢긴다.</summary>
        private void OnNightHit(bool pincer)
        {
            if (Kind != EnemyKind.EndlessNight || !pincer || !_night || !NightInLight) return;
            SetNight(false);
            _nightTimer = (_phase >= 3 ? NightReturnDeep : NightReturn) + NightStagger;
            Stagger(NightStagger);
            Sfx.Play(Sound.Shatter);
            _game.Feel.Flash(new Color(0.85f, 0.9f, 1f, 1f), 0.55f, 0.6f);
            _game.OnGimmickSolved(this, "밤이 찢겼다!");
        }

        private Color NightTint(Color color)
        {
            if (Kind == EnemyKind.EndlessNight && _night && !NightInLight)
            {
                // 어둠 속의 밤은 거의 보이지 않는다. 눈만 희미하게 남는다.
                color = Color.Lerp(color, new Color(0.05f, 0.05f, 0.12f, 1f), 0.7f);
                color.a = 0.45f;
            }
            return color;
        }

        private void UpdateNightVisuals()
        {
            if (_darkness != null)
            {
                Color target = _night ? DarknessColor : Color.clear;
                _darkness.color = Color.Lerp(_darkness.color, target, Time.deltaTime * 3f);
            }
        }

        private void ClearNightObjects()
        {
            if (Kind == EnemyKind.HungryShadow && _player != null) _player.ReturnShadow();
            if (Kind == EnemyKind.EndlessNight) SetNight(false);
            if (_darkness != null) Destroy(_darkness.gameObject);
            _darkness = null;
        }

        private bool TryNightChase(Vector2 toPlayer, out float speed)
        {
            speed = 0f;
            if (Kind == EnemyKind.EndlessNight)
            {
                // 빛이 닿은 밤은 움직이지 못한다.
                if (NightInLight) return true;
                float distance = Mathf.Abs(toPlayer.x);
                speed = distance > 5f && CanWalkToward(_facing) ? _facing * MoveSpeed * 0.8f : 0f;
                return true;
            }
            return false;
        }

        // ---- 굶주린 그림자 ----

        private Pattern NextHungryPattern(bool high)
        {
            if (ReadyToSteal()) return Pattern.Steal;
            if (high) return _patternIndex % 2 == 0 ? Pattern.Tendrils : Pattern.Jaws;
            return HungryCycle[_patternIndex % HungryCycle.Length];
        }

        private bool ReadyToSteal()
        {
            if (!_hungerPhase || _stealCooldown > 0f || HoldsShadow) return false;
            // 되찾을 길(자리 바꾸기)이 곧 없으면 기다린다.
            if (_player.SwapCooldownRemaining > 1f) return false;
            Vector2 shadow;
            return _player.TryGetShadow(out shadow);
        }

        private void TickHungry(float dt)
        {
            if (_hungerPhase && _stealCooldown > 0f && !HoldsShadow && _staggerTimer <= 0f) _stealCooldown -= dt;
            if (_stolenTouchCooldown > 0f) _stolenTouchCooldown -= dt;

            // 되찾았다: 보스가 분신을 토해 내며 무너진다.
            if (_player.ReclaimCount != _reclaimSeen)
            {
                _reclaimSeen = _player.ReclaimCount;
                _stealCooldown = _phase >= 3 ? StealIntervalHunger : StealInterval;
                Stagger(VomitStagger);
                Sfx.Play(Sound.Shatter);
                _game.Feel.Sparks(transform.position, HungerTextColor, 18, 8f);
                _game.OnGimmickSolved(this, "그림자를 되찾았다!");
                return;
            }

            if (!HoldsShadow) return;

            // 분신을 품은 동안 체력이 조금씩 찬다.
            _health = Mathf.Min(MaxHealth, _health + MaxHealth * StolenHealPerSecond * dt);
            UpdateHealthBar();

            // 빼앗긴 분신은 몸으로 부딪혀도 다치게 한다.
            Vector2 shadow;
            if (_stolenTouchCooldown <= 0f && _player.TryGetShadow(out shadow))
            {
                Vector2 offset = shadow - _player.Position;
                if (Mathf.Abs(offset.x) < 0.7f && Mathf.Abs(offset.y) < 1.1f && _player.TakeDamage(1, shadow.x)) _stolenTouchCooldown = 1f;
            }
            if (_phase >= 3 && _player.AreShadowsAnchored) _player.LimitAnchor(HungerAnchorLimit);

            _stolenTimer -= dt;
            if (_stolenTimer <= 0f) SwallowShadow();
        }

        /// <summary>제때 되찾지 못했다. 분신을 삼켜 체력을 채우고, 분신은 한동안 돌아오지 않는다.</summary>
        private void SwallowShadow()
        {
            _player.ReturnShadow();
            _player.SuppressShadows(SwallowSuppress);
            ClearCountdown();
            float healed = Mathf.Min(MaxHealth - _health, MaxHealth * SwallowHeal);
            _health += healed;
            UpdateHealthBar();
            _stealCooldown = _phase >= 3 ? StealIntervalHunger : StealInterval;
            Sfx.Play(Sound.BossRage);
            _game.Feel.Shake(0.35f, 0.4f);
            _game.ShowPopup((Vector2)transform.position + Vector2.up * (_size.y * 0.5f + 1.1f), "삼켰다 +" + Mathf.RoundToInt(healed), HealTextColor);
        }

        /// <summary>분신에서 보스로 끌려가는 줄을 그린다.</summary>
        private void AimSteal()
        {
            Vector2 shadow;
            if (_player.TryGetShadow(out shadow)) PathMarker.Aim(_body.position, shadow, WindupFor(Pattern.Steal), HungerTextColor);
        }

        private void StealNow()
        {
            Vector2 shadow;
            if (!_player.TryGetShadow(out shadow)) return;
            _player.StealShadow();
            _stolenTimer = StolenLimit;
            _reclaimSeen = _player.ReclaimCount;
            Sfx.Play(Sound.BossRage, 0.7f);
            _game.Feel.Sparks(shadow, HungerTextColor, 14, 6f);
            SetCountdown("배부름", StolenLimit);
        }

        private void AimJaws()
        {
            _jawX = _player.Position.x;
            float width = _game.RoomWidth;
            _jawX = Mathf.Clamp(_jawX, JawReach * 0.5f, width - JawReach * 0.5f);
        }

        /// <summary>양옆에서 턱이 미끄러져 와 가운데서 닫힌다. 닫히는 자리 밖으로 나가거나, 턱이 오기 전에 뛰어넘는다.</summary>
        private void CloseJaws()
        {
            float y = StageBuilder.GroundTop + 1.1f;
            var size = new Vector2(1.6f, 2.2f);
            float speed = (JawReach - 0.8f) / JawSlide;
            Hazard.Spawn(new Vector2(_jawX - JawReach, y), size, 0.45f, JawSlide, JawColor, 1, new Vector2(speed, 0f), true);
            Hazard.Spawn(new Vector2(_jawX + JawReach, y), size, 0.45f, JawSlide, JawColor, 1, new Vector2(-speed, 0f));
            Hazard.Spawn(new Vector2(_jawX, y), new Vector2(2.2f, 2.2f), 0.45f + JawSlide, 0.2f, JawColor, HeavyHitDamage);
        }

        /// <summary>내 자리와 양옆 바닥에 한동안 남는 검은 늪을 깐다.</summary>
        private void SpreadMire()
        {
            float width = _game.RoomWidth;
            float center = _player.Position.x;
            for (int i = -1; i <= 1; i++)
            {
                float x = Mathf.Clamp(center + i * 4.2f, 1.6f, width - 1.6f);
                Hazard.Spawn(new Vector2(x, StageBuilder.GroundTop + 0.3f), new Vector2(3f, 0.6f), 0.75f, MireLife, MireColor, 1, default(Vector2), i == 0);
            }
        }

        /// <summary>분신이 선 자리에서 먼저, 내 자리에서 조금 뒤에 그림자 손이 솟는다.</summary>
        private void RaiseHands()
        {
            Vector2 shadow;
            float firstX = _player.TryGetShadow(out shadow) ? shadow.x : _player.Position.x + Random.Range(-2f, 2f);
            float y = StageBuilder.GroundTop + 1.7f;
            Hazard.Spawn(new Vector2(firstX, y), new Vector2(1.3f, 3.4f), 0.55f, 0.2f, HandColor, 1, default(Vector2), true);
            Hazard.Spawn(new Vector2(_player.Position.x, y), new Vector2(1.3f, 3.4f), 1.0f, 0.2f, HandColor);
        }

        // ---- 끝나지 않는 밤 ----

        private Pattern NextNightPattern(bool high)
        {
            if (high) return _patternIndex % 2 == 0 ? Pattern.BlackMoon : Pattern.Constellation;
            return NightCycle[_patternIndex % NightCycle.Length];
        }

        private void TickEndlessNight(float dt)
        {
            if (_nightPhase && !_night && _staggerTimer <= 0f)
            {
                _nightTimer -= dt;
                if (_nightTimer <= 0f) SetNight(true);
            }
            if (!_night) return;

            if (_player.IsLit)
            {
                // 밤은 빛을 싫어해 한 번 멀리 물러난다.
                if (!_retreated)
                {
                    _retreatTimer += dt;
                    if (_retreatTimer >= (_phase >= 3 ? NightRetreatDelayDeep : NightRetreatDelay)) RetreatFromLight();
                }
                // 빛이 닿은 밤은 공격을 고르지 못한다.
                if (NightInLight && _state == State.Chase) _cooldown = Mathf.Max(_cooldown, 0.4f);
            }
            else
            {
                _retreated = false;
                _retreatTimer = 0f;
            }
        }

        private void SetNight(bool night)
        {
            _night = night;
            if (_player != null) _player.InDarkness = night;
            if (night)
            {
                Transform root = _game.RoomRoot;
                if (_darkness == null && root != null)
                {
                    float width = _game.RoomWidth;
                    _darkness = PrototypeArt.CreateBox("Night", root, new Vector2(width * 0.5f, StageBuilder.GroundTop + 6f), new Vector2(width + 60f, 60f), Color.clear, 3);
                }
                _retreated = false;
                _retreatTimer = 0f;
                Sfx.Play(Sound.Hum);
            }
        }

        /// <summary>빛에서 멀리, 방의 다른 쪽으로 물러난다.</summary>
        private void RetreatFromLight()
        {
            _retreated = true;
            float width = _game.RoomWidth;
            float px = _player.Position.x;
            float x = px < width * 0.5f ? Mathf.Min(width - 2f, px + NightRetreatDistance + Random.Range(0f, 3f)) : Mathf.Max(2f, px - NightRetreatDistance - Random.Range(0f, 3f));
            var destination = new Vector2(x, StageBuilder.GroundTop + _size.y * 0.5f + 0.05f);
            _game.Feel.Sparks(_body.position, NightTextColor, 10, 5f);
            _body.position = destination;
            transform.position = new Vector3(destination.x, destination.y, 0f);
            _body.linearVelocity = Vector2.zero;
            _game.Feel.Sparks(destination, NightTextColor, 10, 5f);
            Sfx.Play(Sound.Swap, 0.7f);
            if (_state == State.Windup) Rest(0.3f);
        }

        /// <summary>천천히 밀려오는 안개 벽. 높아서 넘기 어렵다. 대시로 지나간다.</summary>
        private void PushFog()
        {
            int direction = _player.Position.x >= _body.position.x ? 1 : -1;
            float x = _body.position.x + direction * (_size.x * 0.5f + 1.3f);
            Hazard.Spawn(new Vector2(x, StageBuilder.GroundTop + 2.1f), new Vector2(2.6f, 4.2f), 0.5f, FogLife, FogColor, 1, new Vector2(direction * FogSpeed, 0f), true);
        }

        /// <summary>
        /// 내 둘레에 별빛 줄을 감옥처럼 긋는다(양옆 세로줄과 머리 위 가로줄). 줄이 사라지면 조금 뒤 그 안이 터진다.
        /// 줄이 그어질 때는 가만히 있다가, 줄이 사라지면 바로 빠져나간다.
        /// </summary>
        private void DrawConstellation()
        {
            Vector2 feet = _player.Feet;
            const float halfWidth = 1.9f;
            const float roof = 2.7f;
            var vertical = new Vector2(0.45f, 5.5f);
            Hazard.Spawn(new Vector2(feet.x - halfWidth, feet.y + 2.75f), vertical, 0.8f, 0.3f, StarColor, 1, default(Vector2), true);
            Hazard.Spawn(new Vector2(feet.x + halfWidth, feet.y + 2.75f), vertical, 0.8f, 0.3f, StarColor);
            Hazard.Spawn(new Vector2(feet.x, feet.y + roof), new Vector2(halfWidth * 2f + 0.45f, 0.45f), 0.8f, 0.3f, StarColor);
            Hazard.Spawn(new Vector2(feet.x, feet.y + roof * 0.5f - 0.05f), new Vector2(halfWidth * 2f - 0.5f, roof - 0.3f), 1.65f, 0.2f, StarColor, HeavyHitDamage);
            Sfx.Play(Sound.Chime, 0.6f);
        }

        /// <summary>천천히 쫓아오는 검은 달. 닿거나 시간이 다 되면 터진다.</summary>
        private void ThrowBlackMoon()
        {
            Vector2 from = _body.position + Vector2.up * (_size.y * 0.5f + 0.6f);
            HomingOrb.Spawn(from, _phase >= 3 ? 3.8f : 3.2f, 5f, 4f, 2.6f, BlackMoonColor);
            if (_phase >= 3) HomingOrb.Spawn(from + new Vector2(-_facing * 1.2f, 0.6f), 2.6f, 4f, 5f, 2.6f, BlackMoonColor);
            Sfx.Play(Sound.Mark, 0.7f);
        }
    }
}
