using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 4~6스테이지 보스 여섯이 함께 쓰는 연결부. EnemyRaid.cs와 EnemyBoss.cs가 여기를 부르고,
    /// 여기서 지역별 파일로 나눠 보낸다.
    ///   EnemyDusk.cs: 노을 사냥꾼(노을빛 망토와 긴 그림자), 해를 붙드는 거인(해 붓기와 거인의 그림자)
    ///   EnemyNight.cs: 굶주린 그림자(빼앗긴 분신), 끝나지 않는 밤(어둠과 아이의 빛)
    ///   EnemyCradle.cs: 첫 번째 해의 아이(옅어지는 분신과 햇무리), 빛의 나(읽히는 공격, 시간 섞기, 예언)
    /// 카운트다운(해 붓기, 배부름, 예언)도 여기서 화면에 알린다.
    /// </summary>
    public sealed partial class Enemy
    {
        private string _countdownLabel;
        private float _countdownTotal;
        private float _countdownEnd;

        private bool IsRealmBoss => Kind == EnemyKind.DuskHunter || Kind == EnemyKind.SunGiant || Kind == EnemyKind.HungryShadow
            || Kind == EnemyKind.EndlessNight || Kind == EnemyKind.FirstChild || Kind == EnemyKind.LightSelf;

        /// <summary>화면 위에 띄울 카운트다운의 이름. 없으면 null.</summary>
        public string CountdownLabel => _countdownLabel != null && CountdownRemaining > 0f ? _countdownLabel : null;
        public float CountdownRemaining => _countdownLabel != null ? Mathf.Max(0f, _countdownEnd - Time.time) : 0f;
        public float CountdownTotal => _countdownTotal;

        private void SetCountdown(string label, float seconds)
        {
            _countdownLabel = label;
            _countdownTotal = seconds;
            _countdownEnd = Time.time + seconds;
        }

        private void ClearCountdown()
        {
            _countdownLabel = null;
        }

        private void BuildRealms()
        {
            if (!IsRealmBoss) return;
            BuildDusk();
            BuildNight();
            BuildCradle();
        }

        private void TickRealms(float dt)
        {
            if (!IsRealmBoss) return;
            // 기믹을 풀어 무너지면(다른 상태로 넘어가면) 카운트다운도 내린다.
            if (_countdownLabel != null && _state != State.Attack && !HoldsShadow) ClearCountdown();
            TickDusk(dt);
            TickNight(dt);
            TickCradle(dt);
        }

        private void CheckRealmPhases()
        {
            if (!IsRealmBoss) return;
            CheckDuskPhases();
            CheckNightPhases();
            CheckCradlePhases();
        }

        private bool BlockedByRealms(HitSource source)
        {
            if (!IsRealmBoss) return false;
            return BlockedByDusk(source) || BlockedByNight(source) || BlockedByCradle(source);
        }

        private string RealmBarStatus
        {
            get
            {
                if (!IsRealmBoss) return null;
                return DuskBarStatus ?? NightBarStatus ?? CradleBarStatus;
            }
        }

        private float RealmDamageScale()
        {
            return IsRealmBoss ? DuskDamageScale() : 1f;
        }

        private Color RealmTint(Color color)
        {
            if (!IsRealmBoss) return color;
            return NightTint(DuskTint(color));
        }

        private void UpdateRealmVisuals()
        {
            if (!IsRealmBoss) return;
            UpdateDuskVisuals();
            UpdateNightVisuals();
            UpdateCradleVisuals();
        }

        private void ClearRealmObjects()
        {
            if (!IsRealmBoss) return;
            ClearCountdown();
            ClearDuskObjects();
            ClearNightObjects();
            ClearCradleObjects();
        }

        private void OnRealmHit(bool pincer)
        {
            if (!IsRealmBoss) return;
            OnNightHit(pincer);
        }

        private void OnRealmSwap()
        {
            if (!IsRealmBoss) return;
            OnCradleSwap();
        }

        private bool TryRealmChase(Vector2 toPlayer, out float speed)
        {
            speed = 0f;
            if (!IsRealmBoss) return false;
            return TryDuskChase(toPlayer, out speed) || TryNightChase(toPlayer, out speed) || TryCradleChase(toPlayer, out speed);
        }

        private Pattern NextRealmPattern(bool high)
        {
            switch (Kind)
            {
                case EnemyKind.DuskHunter: return NextHunterPattern(high);
                case EnemyKind.SunGiant: return NextGiantPattern(high);
                case EnemyKind.HungryShadow: return NextHungryPattern(high);
                case EnemyKind.EndlessNight: return NextNightPattern(high);
                case EnemyKind.FirstChild: return NextFirstChildPattern(high);
                default: return NextLightSelfPattern(high);
            }
        }
    }
}
