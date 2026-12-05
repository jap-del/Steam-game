using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 4스테이지 "황혼의 협곡"의 보스 둘. 화면에는 풀이를 알려 주지 않는다. 아래는 개발자용 정답이다.
    ///
    /// 노을 사냥꾼 (4-3 중간 보스)
    ///   공격: 쫓는 화살비(내가 지나간 자리를 따라 화살이 쏟아진다), 긴 그림자 사격(조준선 뒤 아주 빠른 화살 한 발),
    ///         그림자 베기(분신이 있는 자리로 달려가 벤다. 분신이 맞으면 몇 초 동안 사라진다).
    ///   기믹, 노을빛 망토(체력 65%부터): 방 한쪽 끝에 낮게 걸린 해가 있다. 망토를 두른 사냥꾼은 모든 공격을 흘린다.
    ///     해의 반대쪽으로 사냥꾼의 긴 그림자가 바닥에 늘어져 있는데, 그 긴 그림자 위에 선 분신의 공격(분신의 칼이나
    ///     고정할 때의 파동)만 망토를 찢는다. 찢기면 잠깐 무너지고 무엇에든 더 아프게 맞는다. 그 뒤 망토를 다시 두른다.
    ///   체력 30%부터(땅거미)는 해가 10초마다 반대쪽 끝으로 옮겨 가서 긴 그림자의 방향도 바뀌고, 그림자 베기를 더 자주 쓴다.
    ///
    /// 해를 붙드는 거인 (4-6 보스)
    ///   공격: 해 굴리기(지는 해를 바닥으로 굴려 벽에 맞고 되돌아온다), 양손 치기(내 양옆을 먼저 내리치고 조금 뒤 가운데를 친다),
    ///         노을 열기(방 전체 바닥에서 줄무늬로 열기가 번갈아 솟는다).
    ///   기믹, 해 붓기(체력 70%부터): 거인이 해를 한쪽 어깨 위로 들어 올리고 카운트다운 뒤 방에 햇빛을 쏟는다.
    ///     거인의 그림자(해 반대쪽 7유닛)에 있지 않으면 체력 2를 잃는다(피할 수 없다). 그늘 밖의 분신은 타서 몇 초 동안 사라진다.
    ///     풀이: 해 쪽, 거인 몸 바로 앞에 분신을 고정해 두면 그림자가 해를 가려 햇빛이 쏟아지지 않고 거인이 무너진다.
    ///   70%부터는 무너졌을 때만 제대로 맞고(평소 40%), 35%부터(지지 않는 해)는 무너졌을 때만 맞으며 해를 더 자주 붓는다.
    /// </summary>
    public sealed partial class Enemy
    {
        // ---- 노을 사냥꾼 ----
        private const float HunterCloakAt = 0.65f;
        private const float HunterDuskAt = 0.3f;
        private const float HunterLongShadow = 5f;
        private const float HunterExposeTime = 4.5f;
        private const float HunterSunFlipTime = 10f;
        private const float HunterCutSuppress = 5f;
        private const float HunterCutSpeed = 17f;
        private const int VolleyArrows = 9;
        private const float VolleyInterval = 0.17f;
        private const float VolleyWarn = 0.55f;
        private const float LongShotAim = 0.6f;
        private const float LongShotSpeed = 24f;
        /// <summary>사냥꾼이 지키려는 거리. 이보다 가까우면 물러나고 멀면 다가온다.</summary>
        private const float HunterKeepNear = 5f;
        private const float HunterKeepFar = 10f;

        // ---- 해를 붙드는 거인 ----
        private const float GiantPourAt = 0.7f;
        private const float GiantNoonAt = 0.35f;
        public const float PourCastTime = 3.2f;
        private const float PourFirstDelay = 4f;
        private const float PourInterval = 12f;
        private const float PourIntervalNoon = 10f;
        private const float GiantShadowReach = 7f;
        private const float GiantEclipseRange = 2.5f;
        private const int PourDamage = 2;
        private const float PourBurnTime = 6f;
        private const float GiantStaggerTime = 6f;
        private const float GiantArmorScale = 0.4f;
        private const float SunRollSpeed = 10f;
        private const float SunRollSize = 2f;
        private const float FistSpread = 2.6f;
        private const float FistWidth = 2.2f;
        private const float HeatStripe = 1.6f;

        private static readonly Color DuskSunColor = new Color(1f, 0.55f, 0.25f, 0.9f);
        private static readonly Color DuskTextColor = new Color(1f, 0.62f, 0.38f, 1f);
        private static readonly Color VolleyColor = new Color(1f, 0.5f, 0.32f, 1f);
        private static readonly Color LongShotColor = new Color(1f, 0.78f, 0.42f, 1f);
        private static readonly Color CutColor = new Color(0.75f, 0.2f, 0.35f, 1f);
        private static readonly Color LongShadowColor = new Color(0.05f, 0.02f, 0.08f, 0.55f);
        private static readonly Color SunRollColor = new Color(1f, 0.6f, 0.2f, 1f);
        private static readonly Color FistColor = new Color(0.95f, 0.45f, 0.3f, 1f);
        private static readonly Color HeatColor = new Color(1f, 0.72f, 0.3f, 1f);
        private static readonly Color PourLightColor = new Color(1f, 0.85f, 0.5f, 0.14f);
        private static readonly Color GiantShadeColor = new Color(0.04f, 0.02f, 0.08f, 0.35f);

        private static readonly Pattern[] HunterCycle = { Pattern.DuskVolley, Pattern.LongShot, Pattern.ShadowCut };
        private static readonly Pattern[] HunterDuskCycle = { Pattern.ShadowCut, Pattern.DuskVolley, Pattern.ShadowCut, Pattern.LongShot };
        private static readonly Pattern[] GiantCycle = { Pattern.SunRoll, Pattern.Fists, Pattern.Heat };

        private bool _cloaked;
        private float _cloakReturn;
        private int _sunSide = 1;
        private float _sunFlipTimer;
        private SpriteRenderer _duskSun;
        private SpriteRenderer _duskSunGlow;
        private SpriteRenderer _longShadow;
        private int _volleyLeft;
        private float _volleyTimer;
        private float _volleyX;
        private Vector2 _longShotFrom;
        private Vector2 _longShotDirection;
        private Vector2 _cutTarget;
        private int _cutDirection = 1;

        private bool _pourPhase;
        private float _pourCooldown;
        private int _pourSide = 1;
        private SpriteRenderer _pourSun;
        private SpriteRenderer _pourLight;
        private SpriteRenderer _pourShade;
        private float _fistX;

        private bool IsDuskBoss => Kind == EnemyKind.DuskHunter || Kind == EnemyKind.SunGiant;
        private bool IsPouring => _pattern == Pattern.Pour && _state == State.Attack;

        private void BuildDusk()
        {
            if (Kind == EnemyKind.DuskHunter)
            {
                Transform root = _game.RoomRoot;
                if (root == null) return;
                // 해는 처음에 사냥꾼 뒤쪽(방 오른쪽 끝)에 낮게 걸려 있다.
                _sunSide = transform.position.x >= _game.RoomWidth * 0.5f ? 1 : -1;
                _duskSunGlow = HazardArt.Create("DuskSunGlow", root, SunSpot(), new Vector2(7f, 7f), HazardArt.Soft, new Color(1f, 0.5f, 0.25f, 0.18f), -13);
                _duskSun = RaidArt.Create("DuskSun", root, SunSpot(), new Vector2(3f, 3f), RaidArt.Disc, DuskSunColor, -12);
                _longShadow = GroundArt.Place("LongShadow", root, GroundArt.Fade, Vector2.zero, LongShadowColor, 2);
            }
        }

        private Vector2 SunSpot()
        {
            float width = _game.RoomWidth;
            return new Vector2(_sunSide > 0 ? width - 1.8f : 1.8f, StageBuilder.GroundTop + 3.2f);
        }

        private void TickDusk(float dt)
        {
            if (Kind == EnemyKind.DuskHunter) TickHunter(dt);
            else if (Kind == EnemyKind.SunGiant) TickGiant(dt);
        }

        private void CheckDuskPhases()
        {
            if (Kind == EnemyKind.DuskHunter)
            {
                if (_phase == 1 && HealthRatio <= HunterCloakAt)
                {
                    _phase = 2;
                    _cloaked = true;
                    _game.OnBossPhase(this, "노을빛!");
                }
                else if (_phase == 2 && HealthRatio <= HunterDuskAt)
                {
                    _phase = 3;
                    _sunFlipTimer = HunterSunFlipTime;
                    _baseColor = Color.Lerp(_baseColor, new Color(0.35f, 0.18f, 0.3f, 1f), 0.45f);
                    _game.OnBossPhase(this, "땅거미!");
                }
            }
            else if (Kind == EnemyKind.SunGiant)
            {
                if (_phase == 1 && HealthRatio <= GiantPourAt)
                {
                    _phase = 2;
                    _pourPhase = true;
                    _pourCooldown = PourFirstDelay;
                    _game.OnBossPhase(this, "해를 든다!");
                }
                else if (_phase == 2 && HealthRatio <= GiantNoonAt)
                {
                    _phase = 3;
                    _baseColor = Color.Lerp(_baseColor, new Color(1f, 0.85f, 0.5f, 1f), 0.35f);
                    _game.OnBossPhase(this, "지지 않는 해!");
                }
            }
        }

        private string DuskBarStatus
        {
            get
            {
                if (Kind == EnemyKind.DuskHunter)
                {
                    if (_cloaked) return "노을빛";
                    return _phase >= 3 ? "땅거미" : null;
                }
                if (Kind == EnemyKind.SunGiant)
                {
                    if (IsPouring) return "해 붓기";
                    if (_phase >= 3) return "지지 않는 해";
                    if (_phase >= 2) return "햇빛 갑옷";
                }
                return null;
            }
        }

        /// <summary>true이면 막혔다.</summary>
        private bool BlockedByDusk(HitSource source)
        {
            if (Kind == EnemyKind.DuskHunter)
            {
                if (!_cloaked || _staggerTimer > 0f) return false;
                if (source == HitSource.Shadow && ShadowOnLongShadow())
                {
                    // 긴 그림자 위의 분신이 망토를 찢었다. 이 공격은 들어간다.
                    _cloaked = false;
                    _cloakReturn = HunterExposeTime + 0.6f;
                    Stagger(HunterExposeTime);
                    Sfx.Play(Sound.Shatter);
                    _game.Feel.Sparks(transform.position, DuskTextColor, 16, 7f);
                    _game.OnGimmickSolved(this, "망토가 찢겼다!");
                    return false;
                }
                return Block("노을빛", DuskTextColor);
            }
            if (Kind == EnemyKind.SunGiant)
            {
                if (_phase >= 3 && _staggerTimer <= 0f) return Block("햇빛", DuskTextColor);
            }
            return false;
        }

        private float DuskDamageScale()
        {
            if (Kind == EnemyKind.SunGiant && _phase == 2 && _staggerTimer <= 0f) return GiantArmorScale;
            return 1f;
        }

        private void UpdateDuskVisuals()
        {
            if (Kind == EnemyKind.DuskHunter && _duskSun != null)
            {
                // 해가 옮겨 갈 때는 미끄러지듯 간다.
                Vector2 target = SunSpot();
                Vector2 now = Vector2.Lerp(_duskSun.transform.position, target, Time.deltaTime * 2.5f);
                _duskSun.transform.position = now;
                _duskSunGlow.transform.position = now;

                // 해 반대쪽 바닥에 사냥꾼의 긴 그림자가 늘어진다.
                if (_longShadow != null && _body != null)
                {
                    float feet = _body.position.y - _size.y * 0.5f;
                    float start = _body.position.x - _sunSide * _size.x * 0.3f;
                    float length = HunterLongShadow + _size.x * 0.2f;
                    float centerX = start - _sunSide * length * 0.5f;
                    _longShadow.transform.position = new Vector3(centerX, feet - 0.12f, 0f);
                    _longShadow.transform.localScale = new Vector3(length * GroundArt.PixelsPerUnit, 0.7f, 1f);
                    _longShadow.color = _cloaked ? LongShadowColor : HazardArt.WithAlpha(LongShadowColor, 0.3f);
                }
            }
            if (Kind == EnemyKind.SunGiant) UpdatePourVisuals();
        }

        private Color DuskTint(Color color)
        {
            if (Kind == EnemyKind.DuskHunter && _cloaked && _staggerTimer <= 0f)
            {
                // 노을빛 망토: 붉은 빛이 몸을 덮어 흐릿하다.
                Color tint = Color.Lerp(color, new Color(1f, 0.6f, 0.4f, 1f), 0.35f);
                tint.a = 0.82f + 0.12f * Mathf.Sin(Time.time * 5f);
                return tint;
            }
            return color;
        }

        private void ClearDuskObjects()
        {
            if (_duskSun != null) Destroy(_duskSun.gameObject);
            if (_duskSunGlow != null) Destroy(_duskSunGlow.gameObject);
            if (_longShadow != null) Destroy(_longShadow.gameObject);
            _duskSun = null;
            _duskSunGlow = null;
            _longShadow = null;
            ClearPour();
        }

        /// <summary>사냥꾼은 일정한 거리를 지키고, 거인은 느리게 다가온다.</summary>
        private bool TryDuskChase(Vector2 toPlayer, out float speed)
        {
            speed = 0f;
            float distance = Mathf.Abs(toPlayer.x);
            if (Kind == EnemyKind.DuskHunter)
            {
                if (distance < HunterKeepNear && CanWalkToward(-_facing)) speed = -_facing * MoveSpeed * 1.1f;
                else if (distance > HunterKeepFar && CanWalkToward(_facing)) speed = _facing * MoveSpeed;
                return true;
            }
            if (Kind == EnemyKind.SunGiant)
            {
                if (IsPouring) return true;
                speed = distance > 3.5f && CanWalkToward(_facing) ? _facing * MoveSpeed * 0.55f : 0f;
                return true;
            }
            return false;
        }

        // ---- 노을 사냥꾼 ----

        private Pattern NextHunterPattern(bool high)
        {
            if (high) return _patternIndex % 2 == 0 ? Pattern.LongShot : Pattern.DuskVolley;
            Pattern[] cycle = _phase >= 3 ? HunterDuskCycle : HunterCycle;
            return cycle[_patternIndex % cycle.Length];
        }

        private void TickHunter(float dt)
        {
            if (_phase >= 2 && !_cloaked && _staggerTimer <= 0f)
            {
                _cloakReturn -= dt;
                if (_cloakReturn <= 0f)
                {
                    _cloaked = true;
                    Sfx.Play(Sound.Hum, 0.5f);
                }
            }
            if (_phase >= 3)
            {
                _sunFlipTimer -= dt;
                if (_sunFlipTimer <= 0f)
                {
                    _sunFlipTimer = HunterSunFlipTime;
                    _sunSide = -_sunSide;
                    Sfx.Play(Sound.Hum);
                    _game.Feel.Flash(new Color(1f, 0.55f, 0.3f, 1f), 0.2f, 0.4f);
                }
            }

            if (_volleyLeft > 0)
            {
                _volleyTimer -= dt;
                if (_volleyTimer <= 0f)
                {
                    _volleyTimer = VolleyInterval;
                    _volleyLeft--;
                    // 화살비는 내가 있는 쪽으로 조금씩 늦게 따라온다. 계속 움직이면 뒤에서 쏟아진다.
                    _volleyX = Mathf.MoveTowards(_volleyX, _player.Position.x, 2.2f);
                    float x = Mathf.Clamp(_volleyX, 0.8f, _game.RoomWidth - 0.8f);
                    Hazard.Spawn(new Vector2(x, StageBuilder.GroundTop + 4.5f), new Vector2(1.3f, 9f), VolleyWarn, 0.15f, VolleyColor);
                    Sfx.Play(Sound.Shoot, 0.35f);
                }
            }
        }

        /// <summary>분신이 사냥꾼의 긴 그림자 위에 있는지. 망토는 거기서 온 분신의 공격에만 찢긴다.</summary>
        private bool ShadowOnLongShadow()
        {
            Vector2 shadow;
            if (!_player.TryGetShadow(out shadow)) return false;
            float dx = (shadow.x - _body.position.x) * -_sunSide;
            if (dx < -_size.x * 0.25f) return false;
            if (dx > HunterLongShadow + _size.x * 0.5f + 0.4f) return false;
            float shadowFeet = shadow.y - PlayerController.BodySize.y * 0.5f;
            float hunterFeet = _body.position.y - _size.y * 0.5f;
            return Mathf.Abs(shadowFeet - hunterFeet) < 1f;
        }

        private void StartVolley()
        {
            _volleyLeft = VolleyArrows;
            _volleyTimer = 0f;
            _volleyX = _player.Position.x - Mathf.Sign(_player.Position.x - _body.position.x) * 3f;
            Sfx.Play(Sound.Shoot);
        }

        private void AimLongShot()
        {
            _longShotFrom = _body.position + new Vector2(_facing * 0.6f, 0.4f);
            Vector2 span = _player.Position - _longShotFrom;
            _longShotDirection = span.sqrMagnitude > 0.01f ? span.normalized : new Vector2(_facing, 0f);
            PathMarker.Aim(_longShotFrom, _longShotFrom + _longShotDirection * 40f, LongShotAim, LongShotColor);
        }

        private void FireLongShot()
        {
            Projectile shot = _game.SpawnShot(_longShotFrom, _longShotDirection * LongShotSpeed, 0.55f, LongShotColor);
            if (shot != null) shot.transform.localScale = new Vector3(1.1f, 0.4f, 1f);
            Sfx.Play(Sound.Beam, 0.8f);
        }

        /// <summary>분신이 있는 자리로 달려갈 길을 보여 준다. 분신이 없으면 나를 노린다.</summary>
        private void AimShadowCut()
        {
            Vector2 shadow;
            _cutTarget = _player.TryGetShadow(out shadow) ? shadow : _player.Position;
            _cutDirection = _cutTarget.x >= _body.position.x ? 1 : -1;
            _facing = _cutDirection;
            float distance = Mathf.Max(0f, Mathf.Abs(_cutTarget.x - _body.position.x) - 0.6f);
            float reach = DashReach(_cutDirection, HunterCutSpeed, distance / HunterCutSpeed + 0.05f);
            ShowDashPath(_cutDirection, reach, WindupFor(Pattern.ShadowCut), CutColor);
            PathMarker.Reticle(_cutTarget, 1.6f, WindupFor(Pattern.ShadowCut), CutColor);
        }

        private float StartShadowCut()
        {
            float distance = Mathf.Max(0f, Mathf.Abs(_cutTarget.x - _body.position.x) - 0.6f);
            Enter(State.Attack, Mathf.Clamp(distance / HunterCutSpeed, 0.05f, 0.9f));
            Sfx.Play(Sound.Dash);
            return DashBlocked(_cutDirection) ? 0f : _cutDirection * HunterCutSpeed;
        }

        private float TickShadowCut()
        {
            _stateTimer -= Time.fixedDeltaTime;
            TouchPlayer(1);
            if (_stateTimer > 0f && !DashBlocked(_cutDirection)) return _cutDirection * HunterCutSpeed;

            // 도착: 분신이 있던 자리를 벤다. 거기 아직 분신이 있으면 분신이 베여 사라진다.
            Vector2 at = new Vector2(_body.position.x + _cutDirection * 0.8f, _body.position.y);
            Hazard.Spawn(at, new Vector2(2.4f, 2.2f), 0.12f, 0.15f, CutColor);
            Vector2 shadow;
            if (_player.TryGetShadow(out shadow) && Mathf.Abs(shadow.x - at.x) < 1.7f && Mathf.Abs(shadow.y - at.y) < 1.6f)
            {
                _player.SuppressShadows(_phase >= 3 ? HunterCutSuppress + 1f : HunterCutSuppress);
                _game.Feel.Sparks(shadow, CutColor, 12, 6f);
                _game.ShowPopup(shadow + Vector2.up * 1.2f, "베임", CutColor);
                Sfx.Play(Sound.Shatter, 0.7f);
            }
            return Rest(0.75f);
        }

        // ---- 해를 붙드는 거인 ----

        private Pattern NextGiantPattern(bool high)
        {
            if (ReadyToPour()) return Pattern.Pour;
            if (high) return _patternIndex % 2 == 0 ? Pattern.Heat : Pattern.Fists;
            return GiantCycle[_patternIndex % GiantCycle.Length];
        }

        private void TickGiant(float dt)
        {
            if (_pourPhase && _pourCooldown > 0f && !IsPouring && _staggerTimer <= 0f) _pourCooldown -= dt;
        }

        private bool ReadyToPour()
        {
            return _pourPhase && _pourCooldown <= 0f;
        }

        /// <summary>지는 해를 바닥으로 굴린다. 벽에 맞으면 같은 길로 되돌아온다. 높이 뛰거나 발판에 올라 피한다.</summary>
        private void RollSun()
        {
            float width = _game.RoomWidth;
            if (width <= 2f) return;
            int direction = _player.Position.x >= _body.position.x ? 1 : -1;
            float startX = _body.position.x + direction * (_size.x * 0.5f + SunRollSize * 0.5f);
            float wallX = direction > 0 ? width - SunRollSize * 0.5f - 0.1f : SunRollSize * 0.5f + 0.1f;
            float outTime = Mathf.Max(0.1f, Mathf.Abs(wallX - startX) / SunRollSpeed);
            float y = StageBuilder.GroundTop + SunRollSize * 0.5f;
            Hazard.Spawn(new Vector2(startX, y), new Vector2(SunRollSize, SunRollSize), 0.2f, outTime, SunRollColor, 1, new Vector2(direction * SunRollSpeed, 0f), true);
            // 벽에 맞은 해가 되돌아온다. 돌아오는 길은 벽 앞에서 미리 깜빡인다.
            float backTime = (width - SunRollSize - 0.2f) / SunRollSpeed;
            Hazard.Spawn(new Vector2(wallX, y), new Vector2(SunRollSize, SunRollSize), 0.2f + outTime + 0.15f, backTime, SunRollColor, 1, new Vector2(-direction * SunRollSpeed, 0f));
            _game.Feel.Shake(0.2f, 0.3f);
        }

        private void AimFists()
        {
            _fistX = _player.Position.x;
        }

        /// <summary>내 양옆을 먼저 내리치고, 조금 뒤 내가 서 있던 가운데를 친다. 먼저 친 자리로 옮겨 가 피한다.</summary>
        private void SmashFists()
        {
            float width = _game.RoomWidth;
            float y = StageBuilder.GroundTop + 2.25f;
            var size = new Vector2(FistWidth, 4.5f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = Mathf.Clamp(_fistX + side * FistSpread, FistWidth * 0.5f, width - FistWidth * 0.5f);
                Hazard.Spawn(new Vector2(x, y), size, 0.55f, 0.2f, FistColor, 1, default(Vector2), side < 0);
            }
            float center = Mathf.Clamp(_fistX, FistWidth * 0.5f, width - FistWidth * 0.5f);
            Hazard.Spawn(new Vector2(center, y), new Vector2(FistWidth + 0.6f, 4.5f), 1.05f, 0.2f, FistColor, HeavyHitDamage, default(Vector2), true);
            _game.Feel.Shake(0.2f, 0.2f);
        }

        /// <summary>방 전체 바닥에서 줄무늬로 열기가 솟는다. 한 줄이 솟을 때 그 옆 줄로 옮겨 가 피한다.</summary>
        private void RiseHeat()
        {
            float width = _game.RoomWidth;
            int count = Mathf.CeilToInt(width / HeatStripe);
            float y = StageBuilder.GroundTop + 1.6f;
            for (int i = 0; i < count; i++)
            {
                float x = (i + 0.5f) * HeatStripe;
                float warn = i % 2 == 0 ? 0.8f : 1.55f;
                Hazard.Spawn(new Vector2(x, y), new Vector2(HeatStripe - 0.1f, 3.2f), warn, 0.25f, HeatColor, 1, default(Vector2), i == 0 || i == 1);
            }
            Sfx.Play(Sound.Hum, 0.7f);
        }

        /// <summary>해를 한쪽 어깨 위로 들어 올린다. 해가 있는 쪽과 그림자가 지는 쪽을 보여 준다.</summary>
        private void BeginPour()
        {
            ClearPour();
            Transform root = _game.RoomRoot;
            _pourSide = Random.value < 0.5f ? -1 : 1;
            if (root != null)
            {
                _pourSun = RaidArt.Create("PourSun", root, PourSunSpot(), new Vector2(2.4f, 2.4f), RaidArt.Disc, DuskSunColor, 12);
                _pourLight = PrototypeArt.CreateBox("PourLight", root, Vector2.zero, Vector2.one, PourLightColor, 3);
                _pourShade = PrototypeArt.CreateBox("PourShade", root, Vector2.zero, Vector2.one, GiantShadeColor, 3);
            }
            Sfx.Play(Sound.Hum);
            _game.Feel.Shake(0.25f, 0.4f);
            SetCountdown("해 붓기", PourCastTime);
        }

        private Vector2 PourSunSpot()
        {
            return _body.position + new Vector2(_pourSide * (_size.x * 0.5f + 0.9f), _size.y * 0.5f + 1.4f);
        }

        private void UpdatePourVisuals()
        {
            if (_pourSun == null || _body == null) return;
            float progress = IsPouring ? 1f - Mathf.Clamp01(_stateTimer / PourCastTime) : 1f;
            _pourSun.transform.position = PourSunSpot();
            float size = Mathf.Lerp(1.4f, 3f, progress);
            _pourSun.transform.localScale = new Vector3(size, size, 1f);

            float width = _game.RoomWidth;
            float edge = _body.position.x;
            // 해 쪽: 몸에서 그쪽 벽까지 빛이 든다. 반대쪽: 몸에서 7유닛까지 그림자가 진다.
            float lightFrom = edge + _pourSide * _size.x * 0.5f;
            float lightTo = _pourSide > 0 ? width : 0f;
            _pourLight.transform.position = new Vector3((lightFrom + lightTo) * 0.5f, StageBuilder.GroundTop + 5f, 0f);
            _pourLight.transform.localScale = new Vector3(Mathf.Abs(lightTo - lightFrom), 10f, 1f);
            _pourLight.color = HazardArt.WithAlpha(PourLightColor, PourLightColor.a * (0.4f + progress));

            float shadeFrom = edge - _pourSide * _size.x * 0.5f;
            float shadeTo = Mathf.Clamp(shadeFrom - _pourSide * GiantShadowReach, 0f, width);
            _pourShade.transform.position = new Vector3((shadeFrom + shadeTo) * 0.5f, StageBuilder.GroundTop + 2.5f, 0f);
            _pourShade.transform.localScale = new Vector3(Mathf.Abs(shadeTo - shadeFrom), 5f, 1f);
        }

        private float TickPour()
        {
            float before = _stateTimer;
            _stateTimer -= Time.fixedDeltaTime;
            if (_stateTimer > 0f && Mathf.CeilToInt(_stateTimer) < Mathf.CeilToInt(before)) Sfx.Play(Sound.Tick);
            if (_stateTimer > 0f) return 0f;

            _pourCooldown = _phase >= 3 ? PourIntervalNoon : PourInterval;
            ClearCountdown();

            Vector2 shadow;
            bool hasShadow = _player.TryGetShadow(out shadow);
            float bodyX = _body.position.x;
            bool eclipse = hasShadow && _player.AreShadowsAnchored
                && (shadow.x - bodyX) * _pourSide > 0f
                && Mathf.Abs(shadow.x - bodyX) - _size.x * 0.5f <= GiantEclipseRange
                && Mathf.Abs(shadow.y - _body.position.y) < 3f;
            ClearPour();
            if (eclipse)
            {
                Sfx.Play(Sound.Shatter);
                _game.Feel.Flash(new Color(0.15f, 0.05f, 0.2f, 1f), 0.45f, 0.6f);
                Stagger(GiantStaggerTime);
                _game.OnGimmickSolved(this, "해가 가려졌다!");
                return 0f;
            }

            // 햇빛이 쏟아진다. 거인의 그림자 밖은 탄다.
            Sfx.Play(Sound.Judgment);
            _game.Feel.Flash(new Color(1f, 0.85f, 0.55f, 1f), 0.6f, 0.7f);
            _game.Feel.Shake(0.4f, 0.5f);
            if (!InGiantShade(_player.Position)) _player.TakeDamage(PourDamage, bodyX, true);
            if (hasShadow && !InGiantShade(shadow)) _player.SuppressShadows(PourBurnTime);
            return Rest(0.9f);
        }

        /// <summary>그 자리가 해 반대쪽, 거인 몸에서 7유닛 안의 그림자 속인지.</summary>
        private bool InGiantShade(Vector2 point)
        {
            float away = (point.x - _body.position.x) * -_pourSide;
            if (away < _size.x * 0.5f - 0.4f) return false;
            if (away > _size.x * 0.5f + GiantShadowReach) return false;
            return point.y < StageBuilder.GroundTop + 6f;
        }

        private void ClearPour()
        {
            if (_pourSun != null) Destroy(_pourSun.gameObject);
            if (_pourLight != null) Destroy(_pourLight.gameObject);
            if (_pourShade != null) Destroy(_pourShade.gameObject);
            _pourSun = null;
            _pourLight = null;
            _pourShade = null;
        }
    }
}
