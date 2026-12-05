using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 6스테이지 "해의 요람"의 보스 둘. 화면에는 풀이를 알려 주지 않는다. 아래는 개발자용 정답이다.
    ///
    /// 첫 번째 해의 아이 (6-3 중간 보스)
    ///   공격: 빛의 발자국(나를 향해 달려오며 남긴 발자국이 조금 뒤 솟는다), 햇무리 고리(몸에서 둥근 고리가 퍼진다.
    ///         고리 띠만 아프다. 대시로 지나간다), 뻗는 빛(나를 따라오는 가는 줄이 멈췄다가 굵은 빛으로 터진다).
    ///   기믹, 해의 빛(처음부터): 아이의 빛 때문에 그늘 밖의 분신은 점점 옅어지고, 옅은 분신은 칼도 파동도 약하다.
    ///     분신이 높은 차양 발판 아래(그늘)에 있으면 다시 짙어진다.
    ///   기믹, 햇무리(체력 70%부터): 햇무리를 두른 아이는 공격을 받지 않는다. 짙은 분신(거의 다 짙어진 분신)의 공격만
    ///     햇무리를 깨뜨린다. 풀이: 분신을 그늘에서 짙게 만든 뒤 데려 나와, 분신의 칼이나 고정 파동으로 친다.
    ///   체력 35%부터(한낮)는 분신이 더 빨리 옅어지고, 차양 하나가 번갈아 달아올라 그늘이 되지 못하며,
    ///     햇무리를 두른 아이를 내가 치면 빛이 되쏘여 내가 다친다.
    ///
    /// 빛의 나 (6-6 보스, 마지막 보스)
    ///   공격: 앞선 베기(내가 갈 자리를 먼저 벤다), 내일의 탄(내가 갈 자리로 쏜다), 빛의 길(내 너머로 달려가며
    ///         남긴 빛의 길이 조금 뒤 터진다).
    ///   기믹, 2초 앞의 나(처음부터): 빛의 나는 내 공격을 미리 읽고 흘린다. 2초 늦은 분신의 공격은 읽지 못해 들어간다.
    ///     나와 분신이 빛의 나를 사이에 두고 자리를 바꾸면(K) 시간이 섞여 빛의 나가 무너진다. 무너진 동안은 무엇이든 맞는다.
    ///   체력 60%부터(앞선 그림자)는 움직이는 분신의 공격도 읽는다. 고정된 분신의 공격과 고정 파동만 들어간다.
    ///   체력 30%부터(예언)는 가끔 2초 뒤에 내가 서 있을 자리를 예언하고 크게 내리친다(피할 수 없고 아프다).
    ///     예언한 자리에 2초 뒤 분신이 서 있으면 예언이 어긋나 내리치지 못하고 빛의 나가 무너진다.
    ///     풀이: 예언이 뜨는 순간 내가 서 있던 자리(가만히 서 있으면 바로 그 자리)를 떠나고, 분신은 고정하지 않고 둔다.
    /// </summary>
    public sealed partial class Enemy
    {
        // ---- 첫 번째 해의 아이 ----
        private const float FirstHaloAt = 0.7f;
        private const float FirstNoonAt = 0.35f;
        private const float ShadowDrain = 0.12f;
        private const float ShadowDrainNoon = 0.2f;
        private const float ShadowRecover = 0.5f;
        private const float DarkShadowPower = 0.85f;
        private const float HaloStaggerTime = 5f;
        private const float CanopyBurnInterval = 10f;
        private const float CanopyBurnTime = 4.5f;
        private const float FootprintSpeed = 9f;
        private const float FootprintRunTime = 0.9f;
        private const float FootprintStep = 0.12f;

        // ---- 빛의 나 ----
        private const float SelfForeseeAt = 0.6f;
        private const float SelfProphecyAt = 0.3f;
        private const float SwapStaggerTime = 4.5f;
        private const float SwapStaggerCooldown = 6f;
        public const float ProphecyTime = 2f;
        private const float ProphecyFirstDelay = 2f;
        private const float ProphecyInterval = 13f;
        private const float ProphecyStaggerTime = 5.5f;
        private const int ProphecyDamage = 3;
        private const int ForesightStrikes = 3;
        private const float ForesightInterval = 0.42f;
        private const float ForesightLead = 0.6f;
        private const float LightPathSpeed = 20f;
        private const float LightPathBeyond = 3f;

        private static readonly Color HaloColor = new Color(1f, 0.92f, 0.6f, 1f);
        private static readonly Color FootprintColor = new Color(1f, 0.85f, 0.45f, 1f);
        private static readonly Color ReachColor = new Color(1f, 0.95f, 0.75f, 1f);
        private static readonly Color CanopyBurnColor = new Color(1f, 0.55f, 0.2f, 0.45f);
        private static readonly Color SelfTextColor = new Color(0.95f, 0.97f, 1f, 1f);
        private static readonly Color ForesightColor = new Color(0.9f, 0.95f, 1f, 1f);
        private static readonly Color ProphecyColor = new Color(1f, 0.95f, 0.65f, 1f);

        private static readonly Pattern[] FirstChildCycle = { Pattern.Footprints, Pattern.HaloRing, Pattern.Reach };
        private static readonly Pattern[] LightSelfCycle = { Pattern.Foresight, Pattern.LightPath, Pattern.Tomorrow };

        private bool _haloPhase;
        private SpriteRenderer _halo;
        private float _footprintTimer;
        private int _footprintDirection = 1;
        private float _canopyTimer;
        private int _burningCanopy = -1;
        private float _burnLeft;
        private SpriteRenderer _burnGlow;
        private readonly List<Vector2> _canopies = new List<Vector2>();

        private float _swapStaggerCooldown;
        private int _foresightLeft;
        private float _foresightTimer;
        private float _lightPathTarget;
        private float _lightPathFrom;
        private bool _prophecyPhase;
        private float _prophecyCooldown;
        private Vector2 _prophecyCenter;
        private Hazard _prophecy;

        private bool HasHalo => Kind == EnemyKind.FirstChild && _haloPhase && _staggerTimer <= 0f;

        private void BuildCradle()
        {
            if (Kind == EnemyKind.FirstChild)
            {
                _halo = RaidArt.Create("Halo", transform, transform.position + Vector3.up * (_size.y * 0.5f + 0.2f), new Vector2(1.6f, 0.5f), RaidArt.Ring, HazardArt.WithAlpha(HaloColor, 0.8f), 9);
                IList<Vector2> points = _game.GimmickPoints;
                if (points != null)
                {
                    for (int i = 0; i < points.Count; i++) _canopies.Add(points[i]);
                }
            }
        }

        private void TickCradle(float dt)
        {
            if (Kind == EnemyKind.FirstChild) TickFirstChild(dt);
            else if (Kind == EnemyKind.LightSelf) TickLightSelf(dt);
        }

        private void CheckCradlePhases()
        {
            if (Kind == EnemyKind.FirstChild)
            {
                if (_phase == 1 && HealthRatio <= FirstHaloAt)
                {
                    _phase = 2;
                    _haloPhase = true;
                    _game.OnBossPhase(this, "햇무리!");
                }
                else if (_phase == 2 && HealthRatio <= FirstNoonAt)
                {
                    _phase = 3;
                    _canopyTimer = 2f;
                    _game.OnBossPhase(this, "한낮!");
                }
            }
            else if (Kind == EnemyKind.LightSelf)
            {
                if (_phase == 1 && HealthRatio <= SelfForeseeAt)
                {
                    _phase = 2;
                    _game.OnBossPhase(this, "앞선 그림자!");
                }
                else if (_phase == 2 && HealthRatio <= SelfProphecyAt)
                {
                    _phase = 3;
                    _prophecyPhase = true;
                    _prophecyCooldown = ProphecyFirstDelay;
                    _game.OnBossPhase(this, "예언!");
                }
            }
        }

        private string CradleBarStatus
        {
            get
            {
                if (Kind == EnemyKind.FirstChild)
                {
                    if (HasHalo) return "햇무리";
                    return _phase >= 3 ? "한낮" : null;
                }
                if (Kind == EnemyKind.LightSelf)
                {
                    if (IsProphesying) return "예언";
                    if (_phase >= 2) return "앞선 그림자";
                    return "2초 앞";
                }
                return null;
            }
        }

        private bool BlockedByCradle(HitSource source)
        {
            if (Kind == EnemyKind.FirstChild && HasHalo)
            {
                if (source == HitSource.Shadow && _player.ShadowPower >= DarkShadowPower)
                {
                    // 짙은 그림자가 햇무리를 깨뜨렸다. 이 공격은 들어간다.
                    Stagger(HaloStaggerTime);
                    Sfx.Play(Sound.Shatter);
                    _game.Feel.Sparks(transform.position, HaloColor, 16, 7f);
                    _game.OnGimmickSolved(this, "햇무리가 깨졌다!");
                    return false;
                }
                if (source == HitSource.Player && _phase >= 3)
                {
                    // 한낮의 햇무리는 나의 공격을 되쏜다.
                    _player.TakeDamage(1, _body.position.x);
                }
                return Block("햇무리", HaloColor);
            }
            if (Kind == EnemyKind.LightSelf && _staggerTimer <= 0f)
            {
                if (source == HitSource.Player) return Block("읽혔다", SelfTextColor);
                if (_phase >= 2 && !_player.AreShadowsAnchored) return Block("읽혔다", SelfTextColor);
            }
            return false;
        }

        private void UpdateCradleVisuals()
        {
            if (_halo != null)
            {
                _halo.enabled = HasHalo || !_haloPhase;
                Color color = HasHalo ? HaloColor : HazardArt.WithAlpha(HaloColor, 0.35f);
                color.a *= 0.7f + 0.3f * Mathf.Sin(Time.time * 4f);
                _halo.color = color;
                _halo.transform.localScale = HasHalo ? new Vector3(2.4f, 0.75f, 1f) : new Vector3(1.6f, 0.5f, 1f);
            }
            if (_burnGlow != null)
            {
                _burnGlow.enabled = _burningCanopy >= 0;
                if (_burningCanopy >= 0 && _burningCanopy < _canopies.Count)
                {
                    Vector2 c = _canopies[_burningCanopy];
                    _burnGlow.transform.position = new Vector3(c.x, c.y - 1.5f, 0f);
                    _burnGlow.color = HazardArt.WithAlpha(CanopyBurnColor, CanopyBurnColor.a * (0.75f + 0.25f * Mathf.Sin(Time.time * 10f)));
                }
            }
        }

        private void ClearCradleObjects()
        {
            if (Kind == EnemyKind.FirstChild && _player != null) _player.ShadowPower = 1f;
            if (_burnGlow != null) Destroy(_burnGlow.gameObject);
            _burnGlow = null;
            if (_prophecy != null) Destroy(_prophecy.gameObject);
            _prophecy = null;
        }

        private bool TryCradleChase(Vector2 toPlayer, out float speed)
        {
            speed = 0f;
            if (Kind == EnemyKind.LightSelf)
            {
                // 빛의 나는 내가 갈 쪽으로 먼저 간다.
                float ahead = _player.Position.x + _player.Velocity.x * 0.8f - _body.position.x;
                int way = ahead >= 0f ? 1 : -1;
                speed = Mathf.Abs(ahead) > 2.5f && CanWalkToward(way) ? way * MoveSpeed * 1.3f : 0f;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 나와 분신이 빛의 나를 사이에 두고 자리를 바꿨다. 시간이 섞여 빛의 나가 무너진다.
        /// </summary>
        private void OnCradleSwap()
        {
            if (Kind != EnemyKind.LightSelf || _staggerTimer > 0f || _swapStaggerCooldown > 0f) return;
            Vector2 from = _player.LastSwapFrom;
            Vector2 to = _player.LastSwapTo;
            float x = _body.position.x;
            float margin = _size.x * 0.5f;
            bool between = x > Mathf.Min(from.x, to.x) - margin && x < Mathf.Max(from.x, to.x) + margin
                && Mathf.Abs(from.x - to.x) > _size.x;
            bool level = Mathf.Abs(from.y - _body.position.y) < 2.5f || Mathf.Abs(to.y - _body.position.y) < 2.5f;
            if (!between || !level) return;
            _swapStaggerCooldown = SwapStaggerCooldown;
            Stagger(SwapStaggerTime);
            Sfx.Play(Sound.Shatter);
            _game.Feel.Flash(new Color(0.8f, 0.7f, 1f, 1f), 0.45f, 0.5f);
            _game.OnGimmickSolved(this, "시간이 섞였다!");
        }

        // ---- 첫 번째 해의 아이 ----

        private Pattern NextFirstChildPattern(bool high)
        {
            if (high) return _patternIndex % 2 == 0 ? Pattern.Reach : Pattern.HaloRing;
            return FirstChildCycle[_patternIndex % FirstChildCycle.Length];
        }

        private void TickFirstChild(float dt)
        {
            // 그늘 밖의 분신은 아이의 빛에 옅어지고, 그늘 안에서는 다시 짙어진다.
            Vector2 shadow;
            if (_player.TryGetShadow(out shadow))
            {
                float drain = _phase >= 3 ? ShadowDrainNoon : ShadowDrain;
                float power = _player.ShadowPower + (InShade(shadow) ? ShadowRecover : -drain) * dt;
                _player.ShadowPower = Mathf.Clamp01(power);
            }

            if (_phase >= 3 && _canopies.Count > 0)
            {
                if (_burningCanopy >= 0)
                {
                    _burnLeft -= dt;
                    if (_burnLeft <= 0f) _burningCanopy = -1;
                }
                _canopyTimer -= dt;
                if (_canopyTimer <= 0f)
                {
                    _canopyTimer = CanopyBurnInterval;
                    _burningCanopy = (_burningCanopy + 1 + Random.Range(0, _canopies.Count)) % _canopies.Count;
                    _burnLeft = CanopyBurnTime;
                    if (_burnGlow == null && _game.RoomRoot != null)
                    {
                        _burnGlow = PrototypeArt.CreateBox("CanopyBurn", _game.RoomRoot, Vector2.zero, new Vector2(5.4f, 3.2f), CanopyBurnColor, 3);
                    }
                    Sfx.Play(Sound.Hum, 0.6f);
                }
            }

            if (_state == State.Attack && _pattern == Pattern.Footprints)
            {
                _footprintTimer -= dt;
                if (_footprintTimer <= 0f)
                {
                    _footprintTimer = FootprintStep;
                    float x = _body.position.x;
                    Hazard.Spawn(new Vector2(x, StageBuilder.GroundTop + 1.2f), new Vector2(1f, 2.4f), 0.9f, 0.2f, FootprintColor);
                }
            }
        }

        /// <summary>그 자리 위 6유닛 안에 차양 발판이 있으면 그늘이다. 달아오른 차양은 그늘이 되지 못한다.</summary>
        private bool InShade(Vector2 point)
        {
            for (int i = 0; i < _canopies.Count; i++)
            {
                if (i == _burningCanopy) continue;
                Vector2 c = _canopies[i];
                if (Mathf.Abs(point.x - c.x) <= 2.5f && c.y > point.y && c.y - point.y <= 6f) return true;
            }
            return false;
        }

        private float StartFootprints()
        {
            _footprintDirection = _player.Position.x >= _body.position.x ? 1 : -1;
            _facing = _footprintDirection;
            _footprintTimer = 0f;
            Enter(State.Attack, FootprintRunTime);
            return DashBlocked(_footprintDirection) ? 0f : _footprintDirection * FootprintSpeed;
        }

        private float TickFootprints()
        {
            _stateTimer -= Time.fixedDeltaTime;
            TouchPlayer(1);
            if (_stateTimer <= 0f || DashBlocked(_footprintDirection)) return Rest(0.8f);
            return _footprintDirection * FootprintSpeed;
        }

        private void SpreadHaloRing()
        {
            RingWave.Spawn(_body.position, 0.15f, 11f, 7f, HaloColor);
            if (_phase >= 3) RingWave.Spawn(_body.position, 0.75f, 11f, 7f, HaloColor);
            Sfx.Play(Sound.Chime);
        }

        private void ReachLight()
        {
            LineBeam.Spawn(transform, 0.9f, 0.4f, 0.25f, 0.9f, 30f, ReachColor);
            if (_phase >= 3) LineBeam.Spawn(transform, 1.4f, 0.4f, 0.25f, 0.9f, 30f, ReachColor);
            Sfx.Play(Sound.Mark, 0.6f);
        }

        // ---- 빛의 나 ----

        private bool IsProphesying => Kind == EnemyKind.LightSelf && _pattern == Pattern.Prophecy && _state == State.Attack;

        private Pattern NextLightSelfPattern(bool high)
        {
            if (_prophecyPhase && _prophecyCooldown <= 0f) return Pattern.Prophecy;
            if (high) return _patternIndex % 2 == 0 ? Pattern.Tomorrow : Pattern.Foresight;
            return LightSelfCycle[_patternIndex % LightSelfCycle.Length];
        }

        private void TickLightSelf(float dt)
        {
            if (_swapStaggerCooldown > 0f) _swapStaggerCooldown -= dt;
            if (_prophecyPhase && _prophecyCooldown > 0f && !IsProphesying && _staggerTimer <= 0f) _prophecyCooldown -= dt;

            if (_foresightLeft > 0)
            {
                _foresightTimer -= dt;
                if (_foresightTimer <= 0f)
                {
                    _foresightTimer = ForesightInterval;
                    _foresightLeft--;
                    Vector2 at = PredictPlayer(ForesightLead);
                    Hazard.Spawn(at, new Vector2(2.1f, 2.1f), 0.45f, 0.15f, ForesightColor);
                    Sfx.Play(Sound.Slash, 0.6f);
                }
            }
        }

        /// <summary>지금 움직임대로라면 seconds 뒤에 내가 있을 자리. 방 안, 바닥 위로 맞춘다.</summary>
        private Vector2 PredictPlayer(float seconds)
        {
            Vector2 velocity = _player.Velocity;
            Vector2 at = _player.Position + new Vector2(velocity.x * seconds, Mathf.Clamp(velocity.y, -6f, 6f) * seconds * 0.4f);
            float width = _game.RoomWidth;
            at.x = Mathf.Clamp(at.x, 1f, Mathf.Max(1f, width - 1f));
            at.y = Mathf.Max(at.y, StageBuilder.GroundTop + PlayerController.BodySize.y * 0.5f);
            return at;
        }

        private void StartForesight()
        {
            _foresightLeft = ForesightStrikes;
            _foresightTimer = 0f;
        }

        private void FireTomorrow()
        {
            Vector2 from = _body.position + new Vector2(_facing * 0.5f, 0.4f);
            float[] leads = { 0.4f, 0.75f, 1.1f };
            for (int i = 0; i < leads.Length; i++)
            {
                Vector2 target = PredictPlayer(leads[i]);
                Vector2 direction = (target - from).sqrMagnitude > 0.01f ? (target - from).normalized : new Vector2(_facing, 0f);
                _game.SpawnShot(from, direction * (11f + i * 2f), 0.45f, ForesightColor);
                PathMarker.Aim(from, target, 0.35f, ForesightColor);
            }
            Sfx.Play(Sound.Shoot);
        }

        /// <summary>내 너머로 달려갈 길을 정해 보여 준다.</summary>
        private void AimLightPath()
        {
            int way = _player.Position.x >= _body.position.x ? 1 : -1;
            float width = _game.RoomWidth;
            _lightPathTarget = Mathf.Clamp(_player.Position.x + way * LightPathBeyond, 1.5f, width - 1.5f);
            _facing = way;
            float distance = Mathf.Abs(_lightPathTarget - _body.position.x);
            float reach = DashReach(way, LightPathSpeed, distance / LightPathSpeed);
            ShowDashPath(way, reach, WindupFor(Pattern.LightPath), ForesightColor);
        }

        private float StartLightPath()
        {
            _lightPathFrom = _body.position.x;
            float distance = Mathf.Abs(_lightPathTarget - _body.position.x);
            Enter(State.Attack, Mathf.Clamp(distance / LightPathSpeed, 0.05f, 1.2f));
            Sfx.Play(Sound.Dash);
            return DashBlocked(_facing) ? 0f : _facing * LightPathSpeed;
        }

        private float TickLightPath()
        {
            _stateTimer -= Time.fixedDeltaTime;
            TouchPlayer(HeavyHitDamage);
            if (_stateTimer > 0f && !DashBlocked(_facing)) return _facing * LightPathSpeed;

            // 지나온 길에 남은 빛이 조금 뒤 터진다.
            float from = _lightPathFrom;
            float to = _body.position.x;
            float length = Mathf.Abs(to - from);
            if (length > 0.5f)
            {
                float feet = _body.position.y - _size.y * 0.5f;
                Hazard.Spawn(new Vector2((from + to) * 0.5f, feet + 0.8f), new Vector2(length, 1.6f), 0.6f, 0.2f, ForesightColor, 1, default(Vector2), true);
            }
            return Rest(0.7f);
        }

        /// <summary>2초 뒤 내가 서 있을 자리를 예언하고 크게 내리친다.</summary>
        private void BeginProphecy()
        {
            _prophecyCenter = PredictPlayer(ProphecyTime);
            _prophecyCenter.y = Mathf.Max(_player.Feet.y, StageBuilder.GroundTop) + 2f;
            _prophecy = Hazard.Spawn(_prophecyCenter, new Vector2(2.2f, 4f), ProphecyTime + 0.08f, 0.25f, ProphecyColor, ProphecyDamage, default(Vector2), true, true);
            Sfx.Play(Sound.Judgment, 0.6f);
            SetCountdown("예언", ProphecyTime);
        }

        private float TickProphecy()
        {
            float before = _stateTimer;
            _stateTimer -= Time.fixedDeltaTime;
            if (_stateTimer > 0f && Mathf.CeilToInt(_stateTimer) < Mathf.CeilToInt(before)) Sfx.Play(Sound.Tick);
            // 내리치기 바로 전에 예언한 자리를 본다.
            if (_stateTimer > 0.04f) return 0f;

            _prophecyCooldown = ProphecyInterval;
            ClearCountdown();
            Vector2 shadow;
            bool broken = !_player.AreShadowsAnchored && _player.TryGetShadow(out shadow)
                && Mathf.Abs(shadow.x - _prophecyCenter.x) <= 1.3f && Mathf.Abs(shadow.y - _prophecyCenter.y) <= 2.2f;
            if (broken)
            {
                if (_prophecy != null) Destroy(_prophecy.gameObject);
                _prophecy = null;
                Stagger(ProphecyStaggerTime);
                _game.OnGimmickSolved(this, "예언이 어긋났다!");
                return 0f;
            }
            _prophecy = null;
            return Rest(0.8f);
        }
    }
}
