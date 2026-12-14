using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 프로토타입 진행 담당. SampleScene에서 Play를 누르면 씬을 따로 손대지 않아도
    /// 방, 플레이어, 분신, 적을 코드로 만들어 준다.
    /// 한 스테이지는 방 여섯 개(전투, 전투, 중간 보스, 상점, 퍼즐 또는 전투, 보스)이고,
    /// 스테이지마다 앞에 거점이 있다. 1-6 다음에 2스테이지 거점, 그다음에 2-1이 온다.
    /// 첫 거점에서는 난이도 문으로 들어가 판을 시작하고, 그 뒤의 거점에서는 그림자 조각으로 강화를 하나 산다.
    /// 적을 잡아 모은 그림자 조각은 죽어도 남고 상점에서도 쓴다.
    /// 중간 보스방과 보스방에 들어가면 짧은 등장 연출이 나온 뒤에 싸움이 시작된다.
    /// 보스는 풀어야 할 기믹이 있다(EnemyCitadel.cs, EnemySanctum.cs, EnemyClock.cs, EnemyDusk.cs, EnemyNight.cs, EnemyCradle.cs).
    /// 기믹의 풀이나 힌트는 화면에 띄우지 않는다.
    /// 한 판은 여섯 스테이지다(무너진 성채, 빛의 성소, 멈춘 시계탑, 황혼의 협곡, 첫 밤의 숲, 해의 요람).
    /// 6-6의 빛의 나를 쓰러뜨리고 문으로 나가면 클리어 화면이 나오고 첫 거점으로 돌아간다.
    /// Play를 누르면 메인 화면(PrototypeGameTitle.cs)이 먼저 뜨고, 새 게임이나 이어하기를 고른다.
    /// 판의 진행은 방에 들어갈 때마다 저장된다(RunSave.cs). 방은 판의 씨앗으로 만들어서 이어해도 같은 방이 나온다.
    /// 보스를 쓰러뜨리거나 큰 사건이 있으면 인물이 움직이는 짧은 컷신이 나오고, 3-6을 넘어 4스테이지 마을에 들어가면 그림자 닻(체크포인트)이 생긴다
    /// (PrototypeGameStory.cs, PrototypeGameScenes.cs).
    /// </summary>
    public sealed partial class PrototypeGame : MonoBehaviour
    {
        /// <summary>이 이름의 씬에서만 프로토타입이 자동으로 켜진다.</summary>
        public const string PrototypeSceneName = "SampleScene";

        public const int RoomsPerStage = 6;
        /// <summary>마지막 스테이지. 이 스테이지의 보스방을 나가면 한 판이 끝난다.</summary>
        public const int FinalStage = 6;

        private const float PopupLifetime = 0.8f;
        /// <summary>떠오르는 글자 한 줄의 높이(유닛)와, 막 떠서 그 자리를 차지하는 시간.</summary>
        private const float PopupLineHeight = 0.6f;
        private const float PopupMergeAge = 0.35f;
        private const int HealOnStageClear = 2;
        private const int PuzzleRewardGold = 30;
        private const int HealPrice = 15;
        private const int UpgradePrice = 40;
        private const float PlateHalfWidth = 0.9f;
        private const int ShardsPerEnemy = 1;
        private const int ShardsPerMidBoss = 5;
        private const int ShardsPerBoss = 10;
        /// <summary>쌍둥이 수문장은 둘이라서 하나당 조금 적게 준다.</summary>
        private const int ShardsPerTwin = 3;
        /// <summary>한 판을 클리어하면 더 주는 그림자 조각.</summary>
        private const int ShardsPerClear = 20;
        private const float ResetConfirmWindow = 2f;
        /// <summary>그림자 조각으로 내는 값: 거점의 제단에서 강화 하나, 상점의 마지막 물건.</summary>
        private const int AltarPrice = 12;
        private const int ShopShardPrice = 8;
        /// <summary>
        /// 보스 등장 연출의 길이(초)와 그 안의 순서. 실제 시간 기준이고, 등장 효과음(Sting_BossIntro)과 박자가 맞는다.
        /// 심장 박동이 빨라지며 땅이 울리고 카메라가 보스에게 다가간다. 보스가 힘을 모았다가 IntroTitleAt에
        /// 큰 타격과 함께 이름이 뜬다. IntroReturnAt에 카메라가 돌아오고, 북이 몰아친 뒤 싸움이 시작된다.
        /// </summary>
        private const float IntroDuration = 3.8f;
        private const float IntroSkipAfter = 0.3f;
        private const float IntroRoarAt = 1.15f;
        private const float IntroTitleAt = 1.6f;
        private const float IntroReturnAt = 3.0f;
        private const float IntroPanSmoothing = 2.6f;
        /// <summary>보스에게 다가갈 때의 화면 크기 비율. 작을수록 가까이 간다.</summary>
        private const float IntroZoom = 0.72f;
        /// <summary>이름이 뜰 때 화면이 확 다가가는 정도(IntroZoom에 곱한다).</summary>
        private const float IntroPunch = 0.86f;
        /// <summary>보스가 둘 이상일 때, 가장 바깥 보스와 화면 끝 사이에 남길 여백.</summary>
        private const float IntroGroupMargin = 1.2f;
        private static readonly float[] IntroHeartbeats = { 0.15f, 0.7f, 1.15f, 1.45f };
        private const float BossBarFillTime = 0.7f;

        private static readonly Color DoorOpenColor = new Color(0.3f, 0.9f, 0.5f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.85f, 0.3f, 1f);
        private static readonly Color PlateIdleColor = new Color(0.2f, 0.4f, 0.5f, 1f);
        private static readonly Color PlatePressedColor = new Color(0.4f, 0.95f, 1f, 1f);
        private static readonly Color ShardColor = new Color(0.72f, 0.6f, 1f, 1f);
        private static readonly Color EventDoorLockedColor = new Color(0.3f, 0.3f, 0.36f, 1f);
        private static readonly Vector2 AltarSize = new Vector2(1.2f, 1.2f);
        private static readonly Color DenyColor = new Color(1f, 0.4f, 0.4f, 1f);
        private static readonly Color BossVignetteColor = new Color(0f, 0f, 0f, 1f);
        private static readonly Color RageVignetteColor = new Color(0.45f, 0f, 0f, 1f);

        private static PrototypeGame _instance;

        private struct Popup
        {
            public Vector2 Position;
            public string Text;
            public Color Color;
            public float Age;
            /// <summary>떠 있는 시간(초).</summary>
            public float Life;
            /// <summary>공격 이름처럼 판에 담아 띄우는 글자인지.</summary>
            public bool Callout;
        }

        /// <summary>상점에 놓인 물건 하나.</summary>
        private sealed class ShopItem
        {
            public Vector2 Position;
            public string Title;
            public string Description;
            public int Price;
            /// <summary>true이면 골드가 아니라 그림자 조각으로 산다.</summary>
            public bool PaysShards;
            /// <summary>null이면 체력 회복 물약이다.</summary>
            public Upgrade Upgrade;
            public bool Sold;
            /// <summary>진열대 위에 떠 있는 물건 그림. 팔리면 어둡게 한다.</summary>
            public SpriteRenderer Pedestal;
            /// <summary>물건 뒤의 빛 번짐. 팔리면 끈다.</summary>
            public SpriteRenderer Glow;
        }

        /// <summary>퍼즐방의 발판 하나.</summary>
        private sealed class Plate
        {
            public Vector2 Position;
            public SpriteRenderer Renderer;
            public bool Pressed;
        }

        private readonly List<Enemy> _enemies = new List<Enemy>();
        private readonly List<Popup> _popups = new List<Popup>();
        private readonly List<ShopItem> _shopItems = new List<ShopItem>();
        /// <summary>상점방의 떠돌이 상인. 상점방에만 있다.</summary>
        private CutsceneActor _merchant;
        private string _merchantPose;
        private float _merchantBowUntil;
        private static readonly Color PotionGlow = new Color(1f, 0.4f, 0.45f, 0.38f);
        private static readonly Color CrystalGlow = new Color(0.5f, 0.8f, 1f, 0.38f);
        private static readonly Color ShardGlow = new Color(0.75f, 0.5f, 1f, 0.42f);
        private static readonly Color LampGlow = new Color(1f, 0.78f, 0.42f, 0.2f);
        private readonly List<Plate> _plates = new List<Plate>();
        private GameObject _root;
        private StageLayout _layout;
        private PlayerController _player;
        private SpriteRenderer _door;
        /// <summary>출구 문. 지역마다 생김새가 다르고, 방을 깨면 창살이 걷히며 열린다.</summary>
        private Gate _gate;
        /// <summary>지금 방의 보스들. 쌍둥이 수문장은 둘이다.</summary>
        private readonly List<Enemy> _bosses = new List<Enemy>();
        /// <summary>보스 기믹의 힌트. 실패할수록 구체적으로 바뀐다.</summary>
        private ShopItem _nearItem;
        private DifficultyLevel _difficulty;
        private int _nearDifficultyDoor = -1;
        private int _pendingDifficulty = -1;
        /// <summary>테스트용 건너뛰기. 0은 다음 스테이지 거점, 3은 중간 보스방, 6은 보스방. -1이면 없음.</summary>
        private int _testJump = -1;
        private bool _nearEventDoor;
        private bool _nearAltar;
        private bool _altarUsed;
        private SpriteRenderer _altar;
        private List<Upgrade> _altarChoices;
        private string _lastRunSummary;
        private int _shards;
        private int _runShards;
        private float _resetArmedUntil;
        private Camera _camera;
        private CameraFollow _follow;
        private float _followSmoothing;
        private bool _introActive;
        private bool _introTitleShown;
        private bool _introReturned;
        private float _introAge;
        private int _introEndFrame = -1;
        private string _introTitle;
        private string _introSubtitle;
        private string _introEpithet;
        private Color _introColor;
        private int _introBeat;
        private bool _introPunched;
        private bool _introStingPlaying;
        /// <summary>이번 등장 연출의 확대 정도. 보스가 여럿이면 모두 화면에 들어오도록 덜 다가간다.</summary>
        private float _introZoom = IntroZoom;
        /// <summary>보스가 여럿일 때 카메라가 비추는 자리(보스들의 가운데).</summary>
        private Transform _introFocus;
        private bool _bossEnraged;
        private float _bossBarFill;
        private List<Upgrade> _choices;
        private int _stage;
        private int _room;
        private int _gold;
        private int _pincers;
        private int _kills;
        private bool _puzzleSolved;
        private bool _roomCleared;
        private bool _restartRequested;
        /// <summary>한 판을 클리어해서 클리어 화면을 보여 주는 중인지.</summary>
        private bool _runCleared;
        private float _runStartTime;
        private float _clearSeconds;
        private float _clearInputAt;
        private int _clearBonus;
        private bool _clearNewBest;
        /// <summary>이 판의 씨앗. 방을 만들 때마다 이 값으로 무작위 값을 맞춰서, 이어하면 같은 방이 나온다.</summary>
        private int _runSeed;
        /// <summary>이어하기로 다시 만드는 방에 되돌려 놓을 것(팔린 물건, 쓴 제단, 푼 퍼즐). 방을 만든 뒤 비운다.</summary>
        private RunSaveData _resume;

        /// <summary>이번 판의 수치. 강화를 고르면 바뀌고, 죽으면 처음으로 돌아간다.</summary>
        public RunStats Stats { get; private set; }

        /// <summary>타격감과 연출 담당.</summary>
        public GameFeel Feel { get; private set; }

        /// <summary>지금 방의 물건들이 달려 있는 곳. 방이 바뀌면 함께 사라진다.</summary>
        public Transform RoomRoot => _root != null ? _root.transform : null;

        /// <summary>지금 켜져 있는 게임. 유리 발판이나 봉인석처럼 게임을 직접 받지 못한 물건이 쓴다.</summary>
        public static PrototypeGame Current => _instance;

        /// <summary>지금 방의 플레이어. 바닥 가시처럼 게임을 직접 받지 못한 물건이 쓴다.</summary>
        public PlayerController Player => _player;

        /// <summary>지금 방의 가로 길이.</summary>
        public float RoomWidth => _layout != null ? _layout.Width : 0f;

        /// <summary>지금 방의 보스 기믹 자리. 1스테이지 보스방의 봉인석 자리 같은 것이다.</summary>
        public IList<Vector2> GimmickPoints => _layout != null ? _layout.GimmickPoints : null;

        /// <summary>
        /// 강화를 고르는 동안, 보스 등장 연출 동안, Esc 설정 화면이 열려 있는 동안에는 게임이 멈춘다.
        /// 연출을 건너뛰거나 메뉴를 닫은 키가 점프나 공격으로 이어지지 않도록, 끝난 프레임까지 멈춘 것으로 친다.
        /// </summary>
        public bool IsPaused => _choices != null || _introActive || Time.frameCount == _introEndFrame || _runCleared
            || _menu != MenuScreen.None || Time.frameCount == _menuClosedFrame
            || SceneRunning || Time.frameCount == _sceneEndFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            if (SceneManager.GetActiveScene().name != PrototypeSceneName) return;

            Time.timeScale = 1f;
            var go = new GameObject("PrototypeGame");
            _instance = go.AddComponent<PrototypeGame>();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            MetaProgress.Save();
        }

        private void Start()
        {
            Sfx.Attach(gameObject);
            MusicPlayer.Attach(gameObject);
            Feel = gameObject.AddComponent<GameFeel>();
            Feel.Init(this);
            // 메인 화면 뒤에는 첫 거점을 깔아 둔다. 저장된 판은 지우지 않는다.
            StartRun(false);
            ShowTitle();
        }

        private void Update()
        {
            // Esc 설정 화면이 열려 있으면 입력은 메뉴가 받는다.
            if (UpdateMenu()) return;

            if (KeyBindings.Pressed(GameAction.Mute))
            {
                Sfx.Muted = !Sfx.Muted;
            }

            // 컷신 동안에는 컷신이 입력을 받는다. 다시 시작 키도 받지 않는다.
            if (SceneRunning)
            {
                UpdateScene();
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (KeyBindings.Pressed(GameAction.Restart))
            {
                _restartRequested = true;
            }

            if (_restartRequested)
            {
                _restartRequested = false;
                bool fromDeath = _restartFromDeath;
                _restartFromDeath = false;
                // 쓰러졌는데 그림자 닻이 있으면 판의 처음이 아니라 닻에서 다시 한다. 다시 시작 키는 언제나 처음부터.
                RunSaveData checkpoint = fromDeath && !_runCleared ? RunSave.LoadCheckpoint() : null;
                if (checkpoint != null) ReturnToAnchor(checkpoint);
                else StartRun();
                return;
            }

            if (_runCleared)
            {
                // 클리어 화면. 잘못 눌러 바로 넘어가지 않도록 1초 뒤부터 받는다.
                if (Time.unscaledTime >= _clearInputAt && ContinuePressed()) _restartRequested = true;
                return;
            }

            if (_introActive)
            {
                UpdateBossIntro();
                return;
            }
            if (_bosses.Count > 0 && _bossBarFill < 1f)
            {
                _bossBarFill = Mathf.Min(1f, _bossBarFill + Time.unscaledDeltaTime / BossBarFillTime);
            }

            if (_pendingDifficulty >= 0)
            {
                int index = _pendingDifficulty;
                _pendingDifficulty = -1;
                EnterDifficultyDoor(index);
                return;
            }

            if (_testJump >= 0)
            {
                int target = _testJump;
                _testJump = -1;
                TestJump(target);
                return;
            }

            if (_choices != null)
            {
                int picked = ReadChoiceInput();
                if (picked >= 0 && picked < _choices.Count)
                {
                    Choose(picked);
                }
                else if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                {
                    // 고르지 않고 닫는다. 그림자 조각은 쓰지 않는다.
                    _choices = null;
                    Time.timeScale = 1f;
                }
                return;
            }

            if (UpdatePendingScene()) return;

            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                Popup popup = _popups[i];
                popup.Age += Time.deltaTime;
                if (popup.Age >= (popup.Life > 0f ? popup.Life : PopupLifetime)) _popups.RemoveAt(i);
                else _popups[i] = popup;
            }

            if (_player == null || _door == null || _roomCleared) return;

            UpdatePlates();
            UpdateShop();
            UpdateHub();

            bool doorOpen = IsDoorOpen();
            if (_gate != null) _gate.SetOpen(doorOpen);
            Feel.SetVignette(_bossEnraged ? RageVignetteColor : BossVignetteColor, _bosses.Count == 0 ? 0f : (_bossEnraged ? 0.75f : 0.55f));

            Vector2 toDoor = _player.Position - (_layout.ExitPosition + Vector2.up * 1.3f);
            if (doorOpen && Mathf.Abs(toDoor.x) < 1.1f && Mathf.Abs(toDoor.y) < 2f)
            {
                _roomCleared = true;
                LeaveRoom();
            }
        }

        // ---- 판, 스테이지, 방 ----

        /// <summary>
        /// 새 판을 거점에서 시작한다. 판 안의 강화, 골드, 진행은 처음으로 돌아가고
        /// 그림자 조각과 고른 난이도만 남는다. clearSave면 이어하기용 저장도 지운다(죽었거나 새 게임).
        /// </summary>
        private void StartRun(bool clearSave = true)
        {
            if (clearSave) RunSave.Delete();

            // 방 번호 0은 거점이다. 첫 거점을 떠난 뒤라면 판을 하던 중에 죽었거나 다시 시작한 것이다.
            if (_runCleared)
            {
                _lastRunSummary = "지난 판: 클리어! " + _difficulty.Title + " 난이도, " + FormatTime(_clearSeconds) + ", " + MetaProgress.CurrencyName + " " + _runShards + "개를 모았다";
            }
            else if (_stage > 1 || _room >= 1)
            {
                string reached = _room >= 1 ? _stage + "-" + _room : _stage + "스테이지 거점";
                _lastRunSummary = "지난 판: " + reached + "까지 갔고 " + MetaProgress.CurrencyName + " " + _runShards + "개를 모았다";
            }

            MetaProgress.Save();
            _shards = MetaProgress.Shards;
            _runShards = 0;

            // 난이도는 첫 거점에서 문으로 들어갈 때 정해진다. 그때까지는 지난번에 고른 것을 들고 있는다.
            Stats = new RunStats();
            _difficulty = Difficulty.Selected;
            _pendingDifficulty = -1;
            _runCleared = false;
            _runStartTime = Time.time;
            _runSeed = NewSeed();
            _resume = null;
            _stage = 1;
            _room = 0;
            _gold = 0;
            _pincers = 0;
            _kills = 0;
            BuildRoom(Stats.MaxHealth);
        }

        /// <summary>저장해 둔 판을 이어 한다. 저장한 방에 들어온 때부터 다시 시작한다.</summary>
        private void ResumeRun(RunSaveData data)
        {
            MetaProgress.Save();
            _shards = MetaProgress.Shards;
            _runShards = data.RunShards;
            Stats = data.Stats ?? new RunStats();
            Difficulty.SelectedIndex = data.Difficulty;
            _difficulty = Difficulty.Selected;
            _pendingDifficulty = -1;
            _runCleared = false;
            _runSeed = data.Seed != 0 ? data.Seed : NewSeed();
            _runStartTime = Time.time - Mathf.Max(0f, data.Elapsed);
            _stage = Mathf.Clamp(data.Stage, 1, FinalStage);
            _room = Mathf.Clamp(data.Room, 0, RoomsPerStage);
            _gold = Mathf.Max(0, data.Gold);
            _pincers = data.Pincers;
            _kills = data.Kills;
            _lastRunSummary = null;
            _resume = data;
            BuildRoom(Mathf.Clamp(data.Health, 1, Stats.MaxHealth));
        }

        /// <summary>
        /// 지금 판을 저장한다. 첫 거점에서 난이도 문으로 들어가기 전에는 저장할 판이 없다.
        /// 방에 들어갈 때와, 상점이나 제단에서 사거나 퍼즐을 풀었을 때 부른다.
        /// </summary>
        private void SaveRun()
        {
            RunSaveData data = BuildSaveData();
            if (data != null) RunSave.Write(data);
            // 그림자 닻이 있는 마을에서 제단 강화를 받으면 닻에도 적는다. 닻으로 돌아와도 강화가 남는다.
            WriteAnchorCheckpoint();
        }

        /// <summary>지금 판의 저장 내용. 저장할 판이 없으면(첫 거점, 클리어 화면) null. 그림자 닻도 같은 내용을 쓴다.</summary>
        private RunSaveData BuildSaveData()
        {
            if (_runCleared || _player == null || (_stage == 1 && _room == 0)) return null;

            int sold = 0;
            for (int i = 0; i < _shopItems.Count && i < 31; i++)
            {
                if (_shopItems[i].Sold) sold |= 1 << i;
            }
            return new RunSaveData
            {
                Seed = _runSeed,
                Stage = _stage,
                Room = _room,
                RoomKind = _layout != null ? (int)_layout.Type : 0,
                Health = _player.Health,
                Gold = _gold,
                Kills = _kills,
                Pincers = _pincers,
                RunShards = _runShards,
                Difficulty = Difficulty.SelectedIndex,
                Elapsed = Time.time - _runStartTime,
                AltarUsed = _altarUsed,
                PuzzleSolved = _puzzleSolved,
                SoldMask = sold,
                Stats = Stats,
            };
        }

        /// <summary>이어하기로 다시 만든 방에 저장해 둔 것(팔린 물건, 쓴 제단, 푼 퍼즐)을 되돌려 놓는다.</summary>
        private void ApplyResume(RunSaveData data)
        {
            for (int i = 0; i < _shopItems.Count && i < 31; i++)
            {
                if ((data.SoldMask & (1 << i)) == 0) continue;
                MarkSold(_shopItems[i]);
            }
            if (data.AltarUsed)
            {
                _altarUsed = true;
                if (_altar != null) _altar.color = new Color(0.25f, 0.25f, 0.3f, 1f);
            }
            if (data.PuzzleSolved) _puzzleSolved = true;
        }

        private static int NewSeed()
        {
            // 방을 만들 때마다 Random의 씨앗을 맞추므로, 판의 씨앗은 Random이 아니라 시계로 정한다.
            return (int)(System.DateTime.Now.Ticks & 0x7FFFFFFF) | 1;
        }

        /// <summary>지금 방의 씨앗. 같은 판의 같은 방은 늘 같은 값이다.</summary>
        private int RoomSeed()
        {
            unchecked
            {
                return _runSeed * 31 + _stage * 7919 + _room * 104729;
            }
        }

        /// <summary>방 번호에 따른 방 종류. 다섯 번째 방은 퍼즐방이거나 전투방이다.</summary>
        private static RoomType RoomTypeFor(int room)
        {
            switch (room)
            {
                case 0: return RoomType.Hub;
                case 3: return RoomType.MidBoss;
                case 4: return RoomType.Shop;
                case 5: return Random.value < 0.5f ? RoomType.Puzzle : RoomType.Mob;
                case 6: return RoomType.Boss;
                default: return RoomType.Mob;
            }
        }

        private static string RoomName(RoomType type)
        {
            switch (type)
            {
                case RoomType.MidBoss: return "중간 보스방";
                case RoomType.Shop: return "상점";
                case RoomType.Puzzle: return "퍼즐방";
                case RoomType.Boss: return "보스방";
                case RoomType.Hub: return "거점";
                default: return "전투방";
            }
        }

        private void BuildRoom(int playerHealth)
        {
            // 이어하기로 다시 만드는 방인지. 그림자 닻에 "닿았다"는 알림은 처음 들어올 때만 띄운다.
            bool resumed = _resume != null;
            if (_root != null) Destroy(_root);
            ResetStoryForRoom();
            _enemies.Clear();
            _popups.Clear();
            _shopItems.Clear();
            _merchant = null;
            _plates.Clear();
            _choices = null;
            _bosses.Clear();
            _nearItem = null;
            _nearDifficultyDoor = -1;
            _nearEventDoor = false;
            _nearAltar = false;
            _altarUsed = false;
            _altar = null;
            _altarChoices = null;
            _puzzleSolved = false;
            _roomCleared = false;
            _introActive = false;
            _bossEnraged = false;
            _bossBarFill = 0f;
            Time.timeScale = 1f;
            Feel.CancelFreeze();
            Feel.SetVignette(BossVignetteColor, 0f);
            Sfx.StopBossMusic();

            // 방의 모양, 적, 상점 물건을 판의 씨앗으로 정한다. 이어해도 같은 방이 나온다.
            Random.InitState(RoomSeed());
            _root = new GameObject("PrototypeRoom");
            Transform parent = _root.transform;
            bool withDummy = _stage == 1 && _room == 1;
            _layout = StageBuilder.Build(parent, RoomTypeFor(_room), _stage, withDummy);

            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(parent, false);
            playerGo.transform.position = FeetToCenter(_layout.PlayerSpawn, PlayerController.BodySize);
            _player = playerGo.AddComponent<PlayerController>();
            _player.Build(this, Stats, playerHealth);

            if (_layout.HasDummy)
            {
                // 협공을 연습할 수 있는 허수아비. 움직이지 않고 체력이 다시 찬다.
                Enemy dummy = CreateEnemy(EnemyKind.Dummy, _layout.DummyFeet);
                Physics2D.IgnoreCollision(dummy.Collider, _player.Collider);
            }

            for (int i = 0; i < _layout.Enemies.Count; i++)
            {
                EnemySpawn spawn = _layout.Enemies[i];
                AddEnemy(VaryKind(spawn.Kind), spawn.Feet);
            }
            AddFlyers();

            BuildShop(parent);
            BuildPlates(parent);

            _gate = Gate.Create("ExitDoor", parent, _layout.ExitPosition, StageBuilder.Look, StageBuilder.GateOpenColor, true, StageBuilder.LampColor);
            _door = _gate.Frame;

            SetUpCamera(playerGo.transform);
            BuildHub(parent);
            BuildHubFolk(parent);
            LinkTwinBosses();
            // 보스방은 등장 연출이 방 이름을 대신한다.
            ResetHudForRoom(_bosses.Count == 0);

            if (_resume != null)
            {
                ApplyResume(_resume);
                _resume = null;
            }
            // 싸움 중의 무작위 값은 다시 섞는다.
            Random.InitState(NewSeed() ^ RoomSeed());
            SaveRun();
            PlaceAnchor(parent, !resumed);

            if (_bosses.Count > 0) BeginBossIntro();
            else MusicPlayer.Play(AreaTrack());
            QueueRoomScene();
        }

        /// <summary>보스방이 아닌 방의 배경음악. 거점, 그리고 스테이지마다 다른 곡.</summary>
        private MusicTrack AreaTrack()
        {
            if (_layout != null && _layout.Type == RoomType.Hub) return MusicTrack.Hub;
            switch (_stage)
            {
                case 1: return MusicTrack.Citadel;
                case 2: return MusicTrack.Sanctum;
                case 3: return MusicTrack.Clocktower;
                case 4: return MusicTrack.Canyon;
                case 5: return MusicTrack.Forest;
                default: return MusicTrack.Cradle;
            }
        }

        // ---- 보스 등장 연출 ----

        /// <summary>
        /// 보스방에 들어왔다. 게임을 멈추고, 화면 위아래에 검은 띠를 치고, 카메라가 보스에게 갔다가 돌아온다.
        /// 끝나면 싸움과 보스전 음악이 시작된다. 점프, 공격, 상호작용 키로 건너뛸 수 있다.
        /// </summary>
        private void BeginBossIntro()
        {
            _introActive = true;
            _introTitleShown = false;
            _introReturned = false;
            _introPunched = false;
            _introBeat = 0;
            _introAge = 0f;
            Enemy boss = _bosses[0];
            bool twins = _bosses.Count > 1;
            _introTitle = twins ? "쌍둥이 수문장" : boss.BossName;
            _introEpithet = twins ? "해와 달, 함께 서는 두 문지기" : boss.BossEpithet;
            _introSubtitle = _stage + "-" + _room + (boss.IsFinalBoss ? (_stage >= FinalStage ? " 마지막 보스" : " 보스") : " 중간 보스");
            _introColor = boss.IsFinalBoss ? new Color(1f, 0.3f, 0.3f, 1f) : new Color(0.95f, 0.5f, 0.85f, 1f);
            if (boss.Kind == EnemyKind.LightLord) _introColor = new Color(1f, 0.9f, 0.55f, 1f);
            else if (boss.Kind == EnemyKind.ClockKnight) _introColor = new Color(0.6f, 0.85f, 1f, 1f);
            else if (boss.Kind == EnemyKind.ClockMaster) _introColor = new Color(1f, 0.7f, 0.35f, 1f);
            else if (boss.Kind == EnemyKind.DuskHunter) _introColor = new Color(1f, 0.55f, 0.35f, 1f);
            else if (boss.Kind == EnemyKind.SunGiant) _introColor = new Color(1f, 0.45f, 0.2f, 1f);
            else if (boss.Kind == EnemyKind.HungryShadow) _introColor = new Color(0.6f, 0.45f, 0.95f, 1f);
            else if (boss.Kind == EnemyKind.EndlessNight) _introColor = new Color(0.45f, 0.55f, 1f, 1f);
            else if (boss.Kind == EnemyKind.FirstChild) _introColor = new Color(1f, 0.92f, 0.65f, 1f);
            else if (boss.Kind == EnemyKind.LightSelf) _introColor = new Color(1f, 1f, 0.85f, 1f);
            Time.timeScale = 0f;

            _introZoom = IntroZoom;
            if (_follow != null)
            {
                _follow.Smoothing = IntroPanSmoothing;
                _follow.Target = IntroCameraTarget(boss);
                _follow.ZoomTo(_introZoom, 1.4f);
            }
            Feel.SetVignette(BossVignetteColor, 0.75f);
            // 배경음악을 끄고 등장 효과음을 튼다. 파일이 없으면 예전 효과음을 쓴다.
            _introStingPlaying = MusicPlayer.PlayBossSting();
            if (!_introStingPlaying)
            {
                MusicPlayer.Stop(0.4f);
                Sfx.Play(Sound.BossIntro);
            }
            SetBossIntroPose("idle", Color.clear);
        }

        private void UpdateBossIntro()
        {
            _introAge += Time.unscaledDeltaTime;
            float age = _introAge;

            if (age < IntroTitleAt && _follow != null)
            {
                // 다가가는 동안 땅이 점점 크게 울린다.
                _follow.Shake(Mathf.Lerp(0.015f, 0.08f, age / IntroTitleAt), 0.12f);
            }
            while (_introBeat < IntroHeartbeats.Length && age >= IntroHeartbeats[_introBeat])
            {
                // 심장 박동마다 화면이 한 번 둥 울린다.
                _introBeat++;
                Feel.Shake(0.1f + 0.04f * _introBeat, 0.14f);
                if (!_introStingPlaying) Sfx.Play(Sound.BossSlam, 0.25f);
            }

            // 보스가 힘을 모았다가(예고 자세), 타격과 함께 크게 휘두른다(공격 자세).
            if (age >= IntroTitleAt + 1.0f) SetBossIntroPose("idle", Color.clear);
            else if (age >= IntroTitleAt) SetBossIntroPose("attack", Ui.Alpha(_introColor, 0.75f * (1f - (age - IntroTitleAt) / 1.0f)));
            else if (age >= IntroRoarAt) SetBossIntroPose("windup", Ui.Alpha(_introColor, 0.65f * (age - IntroRoarAt) / (IntroTitleAt - IntroRoarAt)));

            if (!_introTitleShown && age >= IntroTitleAt)
            {
                // 이름이 뜨는 순간: 큰 타격, 강한 흔들림, 보스 색으로 번쩍임, 보스에게서 퍼지는 충격파.
                _introTitleShown = true;
                if (!_introStingPlaying) Sfx.Play(Sound.BossSlam);
                Feel.Shake(0.6f, 0.9f);
                Feel.Flash(_introColor, 0.45f, 0.5f);
                for (int i = 0; i < _bosses.Count; i++)
                {
                    if (_bosses[i] == null) continue;
                    ShowBlast(_bosses[i].transform.position, 4f, Ui.Alpha(_introColor, 0.55f), true);
                    ShowBlast(_bosses[i].transform.position, 7f, Ui.Alpha(_introColor, 0.25f), true);
                }
                // 화면이 확 다가갔다가 조금 물러난다.
                if (_follow != null) _follow.ZoomTo(_introZoom * IntroPunch, 18f);
            }
            if (_introTitleShown && !_introPunched && age >= IntroTitleAt + 0.12f)
            {
                _introPunched = true;
                if (_follow != null) _follow.ZoomTo(_introZoom, 3f);
            }

            if (!_introReturned && age >= IntroReturnAt)
            {
                _introReturned = true;
                if (_follow != null && _player != null)
                {
                    _follow.Target = _player.transform;
                    _follow.ZoomTo(1f, 2.4f);
                }
            }

            if (_introAge >= IntroDuration || (_introAge >= IntroSkipAfter && IntroSkipPressed()))
            {
                EndBossIntro();
            }
        }

        /// <summary>
        /// 등장 연출에서 카메라가 비출 곳. 보스가 하나면 그 보스, 여럿이면(쌍둥이 수문장) 모두의 가운데에 표시를 두고
        /// 그곳을 비춘다. 이때 모든 보스가 화면에 들어오도록, 이름이 뜰 때 확 다가가는 순간까지 따져 확대를 줄인다.
        /// </summary>
        private Transform IntroCameraTarget(Enemy first)
        {
            float left = float.MaxValue;
            float right = float.MinValue;
            Vector2 sum = Vector2.zero;
            int count = 0;
            for (int i = 0; i < _bosses.Count; i++)
            {
                Enemy boss = _bosses[i];
                if (boss == null) continue;
                Vector2 position = boss.transform.position;
                float half = Enemy.SizeOf(boss.Kind).x * 0.5f;
                left = Mathf.Min(left, position.x - half);
                right = Mathf.Max(right, position.x + half);
                sum += position;
                count++;
            }
            if (count < 2) return first.transform;

            Vector2 center = sum / count;
            _introFocus = new GameObject("IntroFocus").transform;
            _introFocus.SetParent(_root != null ? _root.transform : null, false);
            _introFocus.position = new Vector3(center.x, center.y, 0f);

            if (_follow != null)
            {
                // 이름이 뜰 때 확 다가가는 순간에도 둘 다 보이도록, 그만큼 덜 다가간다.
                float fit = _follow.ZoomToFit(left, right, center.x, IntroGroupMargin, 0f);
                _introZoom = Mathf.Clamp(fit / IntroPunch, IntroZoom, 1f);
            }
            return _introFocus;
        }

        private static bool IntroSkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                return true;
            }
            if (KeyBindings.Pressed(GameAction.Jump) || KeyBindings.Pressed(GameAction.Attack) || KeyBindings.Pressed(GameAction.Interact)) return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame);
        }

        private void EndBossIntro()
        {
            _introActive = false;
            _introEndFrame = Time.frameCount;
            Time.timeScale = 1f;

            if (_follow != null)
            {
                _follow.Smoothing = _followSmoothing;
                if (_player != null) _follow.Target = _player.transform;
                _follow.ZoomTo(1f, 6f);
            }
            SetBossIntroPose(null, Color.clear);
            if (_introFocus != null)
            {
                Destroy(_introFocus.gameObject);
                _introFocus = null;
            }
            Feel.SetVignette(BossVignetteColor, 0.55f);
            // 건너뛰었을 때 이름이 뜨는 "쿵"이 빠지지 않게 하고, 남은 등장 효과음은 빠르게 줄인다.
            if (!_introTitleShown) Sfx.Play(Sound.BossSlam);
            if (_introStingPlaying && _introAge < IntroDuration - 0.05f) MusicPlayer.FadeBossSting(0.25f);
            Sfx.StartBossMusic();
        }

        private void SetBossIntroPose(string clip, Color glow)
        {
            for (int i = 0; i < _bosses.Count; i++)
            {
                if (_bosses[i] != null) _bosses[i].SetIntroPose(clip, glow);
            }
        }

        /// <summary>보스가 다음 단계로 넘어가거나 기믹을 시작했다. 화면이 붉게 번쩍이고 음악이 빨라진다. 풀이는 알려 주지 않는다.</summary>
        public void OnBossPhase(Enemy boss, string text)
        {
            _bossEnraged = true;
            Vector2 position = boss.transform.position;
            ShowPopup(position + Vector2.up * (Enemy.SizeOf(boss.Kind).y * 0.5f + 1.5f), text, new Color(1f, 0.85f, 0.4f, 1f));
            Feel.BossEnraged(position);
        }

        /// <summary>보스의 기믹을 풀었다. 크게 알린다.</summary>
        public void OnGimmickSolved(Enemy boss, string text)
        {
            Vector2 position = boss.transform.position;
            ShowPopup(position + Vector2.up * (Enemy.SizeOf(boss.Kind).y * 0.5f + 1.5f), text, GoldColor);
            Sfx.Play(Sound.Solve);
            Feel.Flash(Color.white, 0.45f, 0.4f);
            Feel.Shake(0.35f, 0.3f);
            Feel.Sparks(position, GoldColor, 16, 8f);
        }

        /// <summary>플레이어가 분신과 자리를 바꿨다. 보스에게 알린다(백광의 군주의 표식이 옮겨 붙는다).</summary>
        public void OnPlayerSwapped()
        {
            for (int i = 0; i < _bosses.Count; i++)
            {
                if (_bosses[i] != null) _bosses[i].OnPlayerSwapped();
            }
        }

        /// <summary>쌍둥이 하나가 짝 덕분에 다시 일어났다.</summary>
        public void OnTwinRevived(Enemy twin)
        {
            ShowPopup((Vector2)twin.transform.position + Vector2.up * (Enemy.SizeOf(twin.Kind).y * 0.5f + 1.2f), "다시 일어났다!", new Color(1f, 0.4f, 0.35f, 1f));
            Sfx.Play(Sound.BossRage);
            Feel.Shake(0.3f, 0.3f);
        }

        /// <summary>쌍둥이 수문장 둘을 서로의 짝으로 묶는다.</summary>
        private void LinkTwinBosses()
        {
            Enemy sun = null;
            Enemy moon = null;
            for (int i = 0; i < _bosses.Count; i++)
            {
                if (_bosses[i].Kind == EnemyKind.TwinSun) sun = _bosses[i];
                else if (_bosses[i].Kind == EnemyKind.TwinMoon) moon = _bosses[i];
            }
            if (sun != null && moon != null) Enemy.LinkTwins(sun, moon);
        }

        /// <summary>적 하나를 만들어 방에 넣는다. 적은 플레이어나 다른 적과 몸으로 부딪히지 않는다.</summary>
        private void AddEnemy(EnemyKind kind, Vector2 feet)
        {
            Enemy enemy = CreateEnemy(kind, feet);
            Physics2D.IgnoreCollision(enemy.Collider, _player.Collider);
            for (int j = 0; j < _enemies.Count; j++)
            {
                Physics2D.IgnoreCollision(enemy.Collider, _enemies[j].Collider);
            }
            _enemies.Add(enemy);
            if (enemy.IsBoss) _bosses.Add(enemy);
        }

        /// <summary>전투방에서 기본 적의 일부를 방패병이나 폭탄병으로 바꾼다. 맨 첫 방은 기본 적만 나온다.</summary>
        private EnemyKind VaryKind(EnemyKind kind)
        {
            if (_layout.Type != RoomType.Mob || (_stage == 1 && _room == 1)) return kind;

            if (kind == EnemyKind.Brute && Random.value < 0.35f) return EnemyKind.Shield;
            if (kind == EnemyKind.Shooter && Random.value < 0.4f) return EnemyKind.Bomber;
            return kind;
        }

        /// <summary>전투방에 날아다니는 적을 몇 마리 더한다. 스테이지가 오를수록 늘어난다.</summary>
        private void AddFlyers()
        {
            if (_layout.Type != RoomType.Mob || (_stage == 1 && _room == 1)) return;

            int count = Mathf.Min(_stage, 3);
            Vector2 size = Enemy.SizeOf(EnemyKind.Flyer);
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(14f, Mathf.Max(15f, _layout.Width - 12f));
                AddEnemy(EnemyKind.Flyer, new Vector2(x, StageBuilder.GroundTop + 4.5f - size.y * 0.5f));
            }
        }

        /// <summary>
        /// 적의 체력(보통 난이도 기준). 스테이지가 오를수록 늘어난다.
        /// 플레이어는 한 번에 10, 분신은 5, 협공은 두 배를 준다.
        /// </summary>
        private float HealthFor(EnemyKind kind)
        {
            int extra = _stage - 1;
            switch (kind)
            {
                case EnemyKind.Dummy: return 100f;
                case EnemyKind.MidBoss: return 320f + 120f * extra;
                case EnemyKind.Boss: return 520f + 200f * extra;
                // 2스테이지부터 나오는 보스들. 3스테이지 이후에는 같은 보스가 더 단단해진다.
                case EnemyKind.TwinSun:
                case EnemyKind.TwinMoon: return 280f + 100f * Mathf.Max(0, extra - 1);
                case EnemyKind.LightLord: return 1000f + 300f * Mathf.Max(0, extra - 1);
                // 3스테이지부터는 스테이지마다 보스가 따로 있어 더 강해지지 않는다.
                case EnemyKind.ClockKnight: return 700f;
                case EnemyKind.ClockMaster: return 1500f;
                case EnemyKind.DuskHunter: return 900f;
                case EnemyKind.SunGiant: return 1700f;
                case EnemyKind.HungryShadow: return 1100f;
                case EnemyKind.EndlessNight: return 1700f;
                case EnemyKind.FirstChild: return 1200f;
                case EnemyKind.LightSelf: return 1900f;
                case EnemyKind.Shield: return 40f + 12f * extra;
                case EnemyKind.Flyer: return 20f + 6f * extra;
                default: return 30f + 10f * extra;
            }
        }

        private Enemy CreateEnemy(EnemyKind kind, Vector2 feet)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(_root.transform, false);
            go.transform.position = FeetToCenter(feet, Enemy.SizeOf(kind));
            var enemy = go.AddComponent<Enemy>();
            // 연습용 허수아비는 난이도와 상관없다.
            bool scaled = kind != EnemyKind.Dummy;
            enemy.MaxHealth = HealthFor(kind) * (scaled ? _difficulty.EnemyHealthScale : 1f);
            enemy.MoveSpeed = Random.Range(2.2f, 3.2f) * (scaled ? _difficulty.EnemySpeedScale : 1f);
            enemy.Build(this, _player, kind);
            return enemy;
        }

        private static Vector3 FeetToCenter(Vector2 feet, Vector2 size)
        {
            return new Vector3(feet.x, feet.y + size.y * 0.5f + 0.05f, 0f);
        }

        private void SetUpCamera(Transform target)
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                var cameraGo = new GameObject("Main Camera");
                cameraGo.tag = "MainCamera";
                cameraGo.transform.position = new Vector3(0f, 0f, -10f);
                _camera = cameraGo.AddComponent<Camera>();
                // 소리를 듣는 귀. 씬에 원래 있던 카메라에는 이미 달려 있다.
                cameraGo.AddComponent<AudioListener>();
            }

            _camera.orthographic = true;
            _camera.orthographicSize = 6.5f;
            _camera.backgroundColor = StageBuilder.BackgroundFor(_stage);

            var follow = _camera.GetComponent<CameraFollow>();
            if (follow == null) follow = _camera.gameObject.AddComponent<CameraFollow>();
            if (_follow != follow)
            {
                _follow = follow;
                _followSmoothing = follow.Smoothing;
            }
            // 보스 등장 연출 도중에 방이 바뀌었으면 느려져 있던 카메라를 되돌린다.
            follow.Smoothing = _followSmoothing;
            follow.ResetZoom(_camera.orthographicSize);
            Feel.SetCamera(follow);
            float halfViewWidth = _camera.orthographicSize * _camera.aspect;
            float minX = halfViewWidth - 1f;
            float maxX = _layout.Width + 1f - halfViewWidth;
            if (minX > maxX)
            {
                minX = _layout.Width * 0.5f;
                maxX = minX;
            }
            follow.MinX = minX;
            follow.MaxX = maxX;
            follow.Target = target;
            follow.SnapToTarget();
        }

        private bool IsDoorOpen()
        {
            // 첫 거점에는 닿아서 나가는 문이 없다.
            if (!_layout.HasExit) return false;
            // 보스가 쓰러진 뒤 컷신을 기다리는 동안에는 나가지 않는다.
            if (_pendingScene != null) return false;
            // 거점, 상점, 퍼즐방은 언제든 나갈 수 있다. 나머지는 적을 모두 잡아야 열린다.
            if (_layout.Type == RoomType.Hub || _layout.Type == RoomType.Shop || _layout.Type == RoomType.Puzzle) return true;
            return _enemies.Count == 0;
        }

        private void LeaveRoom()
        {
            MetaProgress.Save();
            if (_room < RoomsPerStage)
            {
                _room++;
                BuildRoom(_player.Health);
                return;
            }

            // 마지막 스테이지의 보스방까지 깼다: 한 판 클리어.
            if (_stage >= FinalStage)
            {
                ClearRun();
                return;
            }

            // 보스방까지 깼다: 스테이지 클리어. 체력을 조금 회복하고 다음 스테이지의 거점으로 간다.
            // 강화는 그 거점의 제단에서 하나 고른다.
            _player.Heal(HealOnStageClear);
            int health = _player.Health;
            _stage++;
            _room = 0;
            BuildRoom(health);
        }

        /// <summary>한 판을 클리어했다. 기록을 남기고 클리어 화면을 띄운다.</summary>
        private void ClearRun()
        {
            _clearSeconds = Time.time - _runStartTime;
            _clearBonus = Mathf.CeilToInt(ShardsPerClear * _difficulty.ShardScale);
            _shards += _clearBonus;
            _runShards += _clearBonus;
            MetaProgress.Shards = _shards;
            _clearNewBest = MetaProgress.RecordClear(_clearSeconds);
            MetaProgress.Save();

            _runCleared = true;
            // 판이 끝났으니 이어하기용 저장은 지운다.
            RunSave.Delete();
            _clearInputAt = Time.unscaledTime + 1f;
            Feel.CancelFreeze();
            Feel.SetVignette(BossVignetteColor, 0f);
            Time.timeScale = 0f;
            Sfx.StopBossMusic();
            Sfx.Play(Sound.Clear);
        }

        private static bool ContinuePressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) return true;
            if (KeyBindings.Pressed(GameAction.Interact)) return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame);
        }

        /// <summary>초를 "12분 05초"처럼 쓴다.</summary>
        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return total / 60 + "분 " + (total % 60).ToString("00") + "초";
        }

        // ---- 강화 선택 ----

        private static int ReadChoiceInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 0;
                if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 1;
                if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 2;
            }

            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                if (gamepad.dpad.left.wasPressedThisFrame) return 0;
                if (gamepad.dpad.up.wasPressedThisFrame) return 1;
                if (gamepad.dpad.right.wasPressedThisFrame) return 2;
            }
            return -1;
        }

        private void Choose(int index)
        {
            Upgrade upgrade = _choices[index];
            _choices = null;
            Time.timeScale = 1f;

            // 제단에서 고른 강화: 그림자 조각을 내고, 이 거점에서는 더 고를 수 없다.
            SpendShards(AltarPrice);
            _altarUsed = true;
            if (_altar != null) _altar.color = new Color(0.25f, 0.25f, 0.3f, 1f);
            if (_player != null)
            {
                upgrade.Apply(Stats, _player);
                ShowPopup(_player.Position + Vector2.up * 2.2f, upgrade.Title, new Color(0.6f, 1f, 0.7f, 1f));
            }
            Sfx.Play(Sound.Buy);
            SaveRun();
        }

        // ---- 상점 ----

        private void BuildShop(Transform parent)
        {
            if (_layout.Type != RoomType.Shop || _layout.ShopSlots.Count == 0) return;
            BuildShopStall(parent);

            // 첫 자리는 항상 체력 회복, 나머지는 무작위 강화. 마지막 강화는 그림자 조각으로 산다.
            List<Upgrade> upgrades = UpgradePool.Pick(Stats, _layout.ShopSlots.Count - 1);
            for (int i = 0; i < _layout.ShopSlots.Count; i++)
            {
                var item = new ShopItem();
                item.Position = _layout.ShopSlots[i];
                if (i == 0)
                {
                    item.Title = "회복 물약";
                    item.Description = "체력을 2 회복한다.";
                    item.Price = HealPrice;
                }
                else if (i - 1 < upgrades.Count)
                {
                    item.Upgrade = upgrades[i - 1];
                    item.Title = item.Upgrade.Title;
                    item.Description = item.Upgrade.Description;
                    item.PaysShards = i == _layout.ShopSlots.Count - 1;
                    item.Price = item.PaysShards ? ShopShardPrice : UpgradePrice;
                }
                else
                {
                    continue;
                }

                // 진열대 하나에 물건 하나. 물건은 진열대 위에 떠서 빛난다.
                var standSize = new Vector2(1.25f, 0.875f);
                SpriteRenderer stand = PrototypeArt.CreateBox("ShopStand", parent, FeetToCenter(item.Position, standSize), standSize, Color.white, 3);
                PixelSprites.Dress(stand, "ShopStand", standSize);

                Vector2 size = new Vector2(0.9f, 0.9f);
                Vector2 hover = item.Position + new Vector2(0f, standSize.y + 0.55f);
                Color glow = item.Upgrade == null ? PotionGlow : (item.PaysShards ? ShardGlow : CrystalGlow);
                item.Glow = HazardArt.Create("ShopGlow", parent, hover, new Vector2(1.9f, 1.9f), HazardArt.Soft, glow, 4);
                item.Glow.gameObject.AddComponent<LampFlicker>();
                Color color = item.Upgrade == null ? new Color(0.95f, 0.4f, 0.45f, 1f) : (item.PaysShards ? new Color(0.78f, 0.6f, 1f, 1f) : new Color(0.55f, 0.8f, 1f, 1f));
                item.Pedestal = PrototypeArt.CreateBox("ShopItem", parent, hover, size, color, 5);
                PixelSprites.Dress(item.Pedestal, item.Upgrade == null ? "Potion" : "Crystal", size);
                item.Pedestal.gameObject.AddComponent<HoverBob>();
                _shopItems.Add(item);
            }
        }

        /// <summary>상인의 천막: 줄무늬 차양, 선반, 등불, 깔개. 물건 셋 뒤에 걸친다. 상인은 천막 오른쪽, 출구 앞에 선다.</summary>
        private void BuildShopStall(Transform parent)
        {
            float left = _layout.ShopSlots[0].x;
            float right = _layout.ShopSlots[_layout.ShopSlots.Count - 1].x;
            float center = (left + right) * 0.5f;
            float ground = _layout.ShopSlots[0].y;

            var stallSize = new Vector2(15f, 6.25f);
            SpriteRenderer stall = PrototypeArt.CreateBox("ShopStall", parent, new Vector2(center, ground + stallSize.y * 0.5f), stallSize, Color.white, -8);
            PixelSprites.Dress(stall, "ShopStall", stallSize);
            var rugSize = new Vector2(14f, 0.3125f);
            SpriteRenderer rug = PrototypeArt.CreateBox("ShopRug", parent, new Vector2(center, ground + rugSize.y * 0.5f - 0.06f), rugSize, Color.white, 2);
            PixelSprites.Dress(rug, "ShopRug", rugSize);

            // 차양에 매단 등불 셋(그림의 96, 240, 384픽셀)이 둘레를 따뜻하게 비춘다.
            float stallLeft = center - stallSize.x * 0.5f;
            float lampY = ground + stallSize.y - 79f / ArtLibrary.PixelsPerUnit;
            float[] lamps = { 96f, 240f, 384f };
            for (int i = 0; i < lamps.Length; i++)
            {
                var at = new Vector2(stallLeft + lamps[i] / ArtLibrary.PixelsPerUnit, lampY);
                SpriteRenderer light = HazardArt.Create("ShopLamp", parent, at, new Vector2(3.6f, 3.6f), HazardArt.Glow, LampGlow, -7);
                light.gameObject.AddComponent<LampFlicker>();
            }

            // 상인은 천막 안 오른쪽 끝, 마지막 물건과 기둥 사이에 선다.
            _merchant = CutsceneActor.Create("Merchant", parent, "Merchant", new Vector2(right + 1.85f, ground), -1, 7);
            _merchantPose = null;
        }

        /// <summary>상인은 손님이 물건 앞에 서면 물건 이야기를 하고, 사 가면 고개 숙여 인사한다.</summary>
        private void UpdateMerchant()
        {
            if (_merchant == null) return;
            string pose = Time.time < _merchantBowUntil ? "bow" : (_nearItem != null ? "talk" : "idle");
            if (pose == _merchantPose) return;
            _merchantPose = pose;
            if (pose == "bow") _merchant.Restart(pose);
            else _merchant.Play(pose);
            if (_player != null) _merchant.FaceTowards(_player.Position.x);
        }

        private static void MarkSold(ShopItem item)
        {
            item.Sold = true;
            if (item.Pedestal != null) item.Pedestal.color = new Color(0.25f, 0.25f, 0.3f, 0.7f);
            if (item.Glow != null) item.Glow.enabled = false;
        }

        private void SpendShards(int amount)
        {
            _shards = Mathf.Max(0, _shards - amount);
            MetaProgress.Shards = _shards;
            MetaProgress.Save();
        }

        private void UpdateShop()
        {
            UpdateMerchant();
            _nearItem = null;
            for (int i = 0; i < _shopItems.Count; i++)
            {
                ShopItem item = _shopItems[i];
                if (!item.Sold && Mathf.Abs(_player.Position.x - item.Position.x) < 1.2f && Mathf.Abs(_player.Feet.y - item.Position.y) < 1.5f)
                {
                    _nearItem = item;
                }
            }
        }

        /// <summary>플레이어가 상호작용 키를 눌렀다. 상점 물건을 사거나 거점의 문을 쓴다.</summary>
        public void OnInteract()
        {
            if (_player == null) return;

            if (_nearDifficultyDoor >= 0)
            {
                // 플레이어의 Update 안에서 불리므로, 방을 다시 만드는 일은 다음 Update로 미룬다.
                _pendingDifficulty = _nearDifficultyDoor;
                return;
            }
            if (_nearEventDoor)
            {
                ShowPopup(_player.Position + Vector2.up * 1.6f, "아직 열리지 않았다", Color.white);
                Sfx.Play(Sound.Deny);
                return;
            }
            if (_nearAltar)
            {
                UseAltar();
                return;
            }
            if (_nearItem == null || _nearItem.Sold) return;

            Vector2 above = _player.Position + Vector2.up * 1.6f;
            if ((_nearItem.PaysShards ? _shards : _gold) < _nearItem.Price)
            {
                ShowPopup(above, (_nearItem.PaysShards ? MetaProgress.CurrencyName + "이" : "골드가") + " 부족하다", DenyColor);
                Sfx.Play(Sound.Deny);
                return;
            }

            if (_nearItem.PaysShards) SpendShards(_nearItem.Price);
            else _gold -= _nearItem.Price;
            MarkSold(_nearItem);
            _merchantBowUntil = Time.time + 1.2f;
            if (_nearItem.Upgrade == null) _player.Heal(2);
            else _nearItem.Upgrade.Apply(Stats, _player);
            // "판매 완료" 이름표와 겹치지 않게 그 위에 띄운다.
            ShowPopup(_nearItem.Position + Vector2.up * 3.4f, _nearItem.Title + " 구매", new Color(0.6f, 1f, 0.7f, 1f));
            Sfx.Play(Sound.Buy);
            _nearItem = null;
            SaveRun();
        }

        // ---- 거점 ----

        private void BuildHub(Transform parent)
        {
            if (_layout.Type != RoomType.Hub) return;

            // 첫 거점에는 닿아서 나가는 문이 없다. 난이도 문으로 들어가야 판이 시작된다.
            if (!_layout.HasExit && _gate != null) _gate.gameObject.SetActive(false);

            // 난이도 문은 늘 열려 있고, 소용돌이가 그 난이도의 색으로 빛난다.
            for (int i = 0; i < _layout.DifficultyDoors.Count && i < Difficulty.Levels.Length; i++)
            {
                Gate door = Gate.Create("DifficultyDoor", parent, _layout.DifficultyDoors[i], StageBuilder.Look, Difficulty.Levels[i].DoorColor, false, StageBuilder.LampColor);
                door.SetOpen(true);
            }

            if (_layout.HasEventDoor)
            {
                // 이벤트나 DLC가 생기면 여는 문. 지금은 창살로 잠겨 있다.
                Gate eventDoor = Gate.Create("EventDoor", parent, _layout.EventDoor, StageBuilder.Look, EventDoorLockedColor, true, StageBuilder.LampColor);
                eventDoor.SetOpen(false);
            }

            if (_layout.HasAltar)
            {
                // 고를 강화 셋은 거점에 들어올 때 정해 둔다. 닫았다 다시 열어도 바뀌지 않는다.
                _altarChoices = UpgradePool.Pick(Stats, 3);
                _altar = PrototypeArt.CreateBox("Altar", parent, FeetToCenter(_layout.Altar, AltarSize), AltarSize, ShardColor, 2);
                PixelSprites.Dress(_altar, "Altar", AltarSize);
            }
        }

        private bool IsNear(Vector2 feet)
        {
            return Mathf.Abs(_player.Position.x - feet.x) < 1.2f && Mathf.Abs(_player.Feet.y - feet.y) < 1.5f;
        }

        private void UpdateHub()
        {
            _nearDifficultyDoor = -1;
            _nearEventDoor = false;
            _nearAltar = false;
            if (_layout.Type != RoomType.Hub) return;

            for (int i = 0; i < _layout.DifficultyDoors.Count; i++)
            {
                if (IsNear(_layout.DifficultyDoors[i])) _nearDifficultyDoor = i;
            }
            _nearEventDoor = _layout.HasEventDoor && IsNear(_layout.EventDoor);
            _nearAltar = _layout.HasAltar && IsNear(_layout.Altar);

            // 테스트용 건너뛰기: 숫자 2는 다음 스테이지 거점, 3은 이 스테이지의 중간 보스방, 6은 보스방.
            // 키 설정에서 그 숫자를 게임 키로 쓰고 있으면 건너뛰지 않는다.
            Keyboard testKeys = Keyboard.current;
            if (testKeys != null)
            {
                if (testKeys.digit2Key.wasPressedThisFrame && !KeyBindings.IsBound(Key.Digit2)) _testJump = 0;
                else if (testKeys.digit3Key.wasPressedThisFrame && !KeyBindings.IsBound(Key.Digit3)) _testJump = 3;
                else if (testKeys.digit6Key.wasPressedThisFrame && !KeyBindings.IsBound(Key.Digit6)) _testJump = 6;
            }

            // 테스트용: 첫 거점에서 Delete(맥에서는 delete 키)를 두 번 누르면 저장을 지운다. 게임 키로 쓰고 있으면 무시한다.
            Keyboard keyboard = Keyboard.current;
            bool resetKey = keyboard != null
                && ((keyboard.deleteKey.wasPressedThisFrame && !KeyBindings.IsBound(Key.Delete))
                    || (keyboard.backspaceKey.wasPressedThisFrame && !KeyBindings.IsBound(Key.Backspace)));
            if (_layout.HasEventDoor && resetKey)
            {
                if (Time.unscaledTime <= _resetArmedUntil)
                {
                    _resetArmedUntil = 0f;
                    MetaProgress.ResetAll();
                    Story.ResetAll();
                    _lastRunSummary = "저장을 지웠다";
                    _restartRequested = true;
                }
                else
                {
                    _resetArmedUntil = Time.unscaledTime + ResetConfirmWindow;
                    ShowPopup(_player.Position + Vector2.up * 1.6f, "한 번 더 누르면 저장이 지워진다", new Color(1f, 0.4f, 0.4f, 1f));
                }
            }
        }

        /// <summary>난이도 문으로 들어갔다. 그 난이도로 1-1을 바로 시작한다.</summary>
        private void EnterDifficultyDoor(int index)
        {
            Difficulty.SelectedIndex = index;
            MetaProgress.Save();
            _difficulty = Difficulty.Selected;

            // 첫 거점에서는 아직 강화가 없으므로 최대 체력을 기본값에서 다시 계산한다.
            Stats.MaxHealth = new RunStats().MaxHealth + _difficulty.MaxHealthBonus;
            _room = 1;
            _runStartTime = Time.time;
            // 새 게임의 첫 판이면 한낮의 마을에서 도입 장면이 먼저 나온다. 장면이 끝나면 1-1을 만든다.
            if (!Story.Seen(Story.Intro) && StartScene(Story.Intro)) return;
            BuildRoom(Stats.MaxHealth);
        }

        /// <summary>테스트용으로 거점에서 바로 다른 방으로 간다. 보스 기믹을 여러 번 시험해 볼 때 쓴다.</summary>
        private void TestJump(int target)
        {
            if (target == 0 && _stage >= FinalStage)
            {
                ShowPopup(_player.Position + Vector2.up * 1.6f, "여기가 마지막 스테이지다", DenyColor);
                Sfx.Play(Sound.Deny);
                return;
            }

            // 첫 거점에서 건너뛰면 난이도 문으로 들어간 것처럼 최대 체력을 맞춘다.
            if (!_layout.HasExit)
            {
                Stats.MaxHealth = new RunStats().MaxHealth + _difficulty.MaxHealthBonus;
                _runStartTime = Time.time;
            }
            if (target == 0)
            {
                _stage++;
                _room = 0;
            }
            else
            {
                _room = target;
            }
            BuildRoom(Stats.MaxHealth);
        }

        /// <summary>강화의 제단 앞에서 상호작용했다. 그림자 조각이 충분하면 강화 셋 중 하나를 고르는 화면을 연다.</summary>
        private void UseAltar()
        {
            Vector2 above = _player.Position + Vector2.up * 1.6f;
            if (_altarUsed)
            {
                ShowPopup(above, "이 거점에서는 이미 강화를 골랐다", Color.white);
                Sfx.Play(Sound.Deny);
                return;
            }
            if (_altarChoices == null || _altarChoices.Count == 0)
            {
                ShowPopup(above, "더 고를 강화가 없다", Color.white);
                Sfx.Play(Sound.Deny);
                return;
            }
            if (_shards < AltarPrice)
            {
                ShowPopup(above, MetaProgress.CurrencyName + "이 부족하다", DenyColor);
                Sfx.Play(Sound.Deny);
                return;
            }

            _choices = _altarChoices;
            _choicesOpenedAt = Time.unscaledTime;
            Time.timeScale = 0f;
            Feel.CancelFreeze();
            Sfx.Play(Sound.Anchor);
        }

        // ---- 퍼즐 ----

        private void BuildPlates(Transform parent)
        {
            for (int i = 0; i < _layout.Plates.Count; i++)
            {
                var plate = new Plate();
                plate.Position = _layout.Plates[i];
                Vector2 size = new Vector2(PlateHalfWidth * 2f, 0.2f);
                plate.Renderer = PrototypeArt.CreateBox("Plate", parent, plate.Position + new Vector2(0f, 0.1f), size, PlateIdleColor, 2);
                _plates.Add(plate);
            }
        }

        /// <summary>발판은 플레이어나 분신이 올라서면 눌린다. 모든 발판이 동시에 눌리면 퍼즐이 풀린다.</summary>
        private void UpdatePlates()
        {
            if (_plates.Count == 0) return;

            bool allPressed = true;
            for (int i = 0; i < _plates.Count; i++)
            {
                Plate plate = _plates[i];
                Vector2 feet = _player.Feet;
                bool playerOn = Mathf.Abs(feet.x - plate.Position.x) <= PlateHalfWidth && Mathf.Abs(feet.y - plate.Position.y) <= 0.4f;
                bool shadowOn = _player.IsAnyShadowStandingAt(plate.Position, PlateHalfWidth, 0.4f);
                plate.Pressed = playerOn || shadowOn;
                plate.Renderer.color = plate.Pressed || _puzzleSolved ? PlatePressedColor : PlateIdleColor;
                if (!plate.Pressed) allPressed = false;
            }

            if (allPressed && !_puzzleSolved)
            {
                _puzzleSolved = true;
                _gold += PuzzleRewardGold;
                _player.Heal(1);
                ShowPopup(_player.Position + Vector2.up * 2.2f, "퍼즐 해결! 골드 +" + PuzzleRewardGold + ", 체력 +1", GoldColor);
                Sfx.Play(Sound.Solve);
                SaveRun();
            }
        }

        // ---- 적과 전투 ----

        public void OnEnemyDied(Enemy enemy)
        {
            if (!_enemies.Remove(enemy)) return;

            _kills++;
            _gold += enemy.GoldValue;
            ShowPopup((Vector2)enemy.transform.position + Vector2.up * 1.6f, "+" + enemy.GoldValue + " 골드", GoldColor);

            // 그림자 조각은 죽어도 남는다. 바로 저장 값에 더해 둔다.
            int baseShards = ShardsPerEnemy;
            if (enemy.IsFinalBoss) baseShards = ShardsPerBoss;
            else if (enemy.Kind == EnemyKind.TwinSun || enemy.Kind == EnemyKind.TwinMoon) baseShards = ShardsPerTwin;
            else if (enemy.IsBoss) baseShards = ShardsPerMidBoss;
            int shards = Mathf.CeilToInt(baseShards * _difficulty.ShardScale);
            _shards += shards;
            _runShards += shards;
            MetaProgress.Shards = _shards;
            ShowPopup((Vector2)enemy.transform.position + Vector2.up * 2.2f, "+" + shards + " " + MetaProgress.CurrencyName, ShardColor);
            // 이 방의 장면을 아직 안 봤으면 보스는 쓰러진 모습으로 남아 컷신에서 마지막 말을 한다.
            LayDownBoss(enemy);
            if (_bosses.Remove(enemy) && _bosses.Count == 0)
            {
                _bossEnraged = false;
                // 방의 보스를 모두 쓰러뜨렸다. 쓰러지는 연출 뒤에 컷신이 나온다.
                OnBossesDefeated();
            }

            if (enemy.IsBoss)
            {
                Feel.BossDied(enemy.transform.position, enemy.BaseColor);
                // 쓰러지는 보스 뒤에서 빛살이 터지며 천천히 돈다.
                if (_root != null)
                {
                    Color rays = Color.Lerp(enemy.BaseColor, Color.white, 0.55f);
                    rays.a = 0.5f;
                    Cinematics.Rays(_root.transform, enemy.transform.position, rays, enemy.IsFinalBoss ? 13f : 10f, 2.4f);
                }
            }
            else Feel.EnemyDied(enemy.transform.position, enemy.BaseColor);

            if (_enemies.Count == 0 && _player != null)
            {
                ShowPopup(_player.Position + Vector2.up * 2.2f, "문이 열렸다", DoorOpenColor);
                // 보스를 잡았을 때는 처치 소리가 그 자리를 맡는다.
                if (!enemy.IsBoss) Sfx.Play(Sound.DoorOpen);
            }
        }

        public void CountPincer()
        {
            _pincers++;
        }

        public void RequestRestart()
        {
            _restartRequested = true;
        }

        public void SpawnProjectile(Vector2 origin, Vector2 velocity, float size)
        {
            if (_root == null) return;
            SpriteRenderer renderer = PrototypeArt.CreateBox("Projectile", _root.transform, origin, new Vector2(size, size), new Color(1f, 0.8f, 0.2f, 1f), 15);
            PixelSprites.Dress(renderer, "Orb", new Vector2(size, size));
            renderer.gameObject.AddComponent<Projectile>().Launch(_player, velocity);
            Sfx.Play(Sound.Shoot, 0.7f);
        }

        /// <summary>
        /// 보스가 쏘는 구슬. 소리는 내지 않으니 부르는 쪽에서 한 번만 낸다.
        /// 돌려받은 탄에 되돌아오기(SetAcceleration)나 멈췄다 날아가기(HoldThenAim)를 정할 수 있다. 방이 없으면 null.
        /// </summary>
        public Projectile SpawnShot(Vector2 origin, Vector2 velocity, float size, Color color)
        {
            if (_root == null) return null;
            var shotSize = new Vector2(size, size);
            SpriteRenderer renderer = PrototypeArt.CreateBox("Shot", _root.transform, origin, shotSize, color, 15);
            PixelSprites.Dress(renderer, "Orb", shotSize);
            Projectile projectile = renderer.gameObject.AddComponent<Projectile>();
            projectile.Launch(_player, velocity);
            return projectile;
        }

        /// <summary>바닥을 따라 굴러오는 톱니바퀴. 탄처럼 벽에 닿으면 사라지고 대시로 지나갈 수 있다.</summary>
        public void SpawnGear(Vector2 origin, Vector2 velocity, float size)
        {
            if (_root == null) return;
            var gearSize = new Vector2(size, size);
            SpriteRenderer renderer = PrototypeArt.CreateBox("Gear", _root.transform, origin, gearSize, new Color(0.95f, 0.68f, 0.32f, 1f), 15);
            PixelSprites.Dress(renderer, "Gear", gearSize);
            renderer.gameObject.AddComponent<Projectile>().Launch(_player, velocity);
            renderer.gameObject.AddComponent<GearSpin>().Speed = velocity.x > 0f ? -540f : 540f;
            Sfx.Play(Sound.Shoot, 0.6f);
        }

        public void SpawnBomb(Vector2 origin, Vector2 target, float flightTime, float radius)
        {
            if (_root == null) return;
            // 떨어질 자리에 붉은 원을 그리고, 폭탄이 닿을 때까지 고리가 좁혀 온다.
            GameObject marker = LandingCircle.Spawn(_root.transform, target, radius, flightTime, new Color(1f, 0.32f, 0.24f, 1f));
            // 그림에 명암이 있으므로 사각형일 때보다 밝은 색을 입힌다.
            var bombSize = new Vector2(0.5f, 0.5f);
            SpriteRenderer renderer = PrototypeArt.CreateBox("Bomb", _root.transform, origin, bombSize, new Color(0.5f, 0.5f, 0.56f, 1f), 15);
            PixelSprites.Dress(renderer, "Bomb", bombSize);
            renderer.gameObject.AddComponent<Bomb>().Launch(this, _player, marker, origin, target, flightTime, radius);
            Sfx.Play(Sound.Shoot, 0.7f);
        }

        // ---- 화면 표시 ----

        public void ShowPopup(Vector2 position, string text, Color color)
        {
            // 같은 자리에 같은 글자가 방금 떴으면(나와 분신이 함께 쳐서 "보호막"이 두 번 뜨는 것처럼) 겹쳐 쌓지 않고 다시 띄운다.
            for (int i = 0; i < _popups.Count; i++)
            {
                Popup other = _popups[i];
                if (other.Callout || other.Text != text || other.Age > PopupMergeAge) continue;
                if (Mathf.Abs(other.Position.x - position.x) > 1.5f || Mathf.Abs(other.Position.y - position.y) > 1.5f) continue;
                other.Position = position;
                other.Color = color;
                other.Age = 0f;
                _popups[i] = other;
                return;
            }
            _popups.Add(new Popup { Position = FreePopupSpot(position, false), Text = text, Color = color, Age = 0f, Life = PopupLifetime });
        }

        /// <summary>
        /// 방금 뜬 다른 글자와 겹치지 않는 자리. 겹치면 그 글자 위로 한 줄씩 올린다.
        /// 공격 이름 판은 떠 있는 동안 내내 자리를 차지하고, 보통 글자는 막 떠서 아직 많이 오르지 않은 동안만 차지한다.
        /// </summary>
        private Vector2 FreePopupSpot(Vector2 position, bool callout)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                bool moved = false;
                for (int i = 0; i < _popups.Count; i++)
                {
                    Popup other = _popups[i];
                    if (!other.Callout && other.Age > PopupMergeAge) continue;
                    float life = other.Life > 0f ? other.Life : PopupLifetime;
                    float t = Mathf.Clamp01(other.Age / life);
                    float y = other.Position.y + (other.Callout ? t * 0.35f : (1f - (1f - t) * (1f - t)) * 0.9f);
                    float reach = other.Callout || callout ? 2.2f : 1.4f;
                    if (Mathf.Abs(other.Position.x - position.x) >= reach || Mathf.Abs(y - position.y) >= PopupLineHeight) continue;
                    position.y = y + PopupLineHeight;
                    moved = true;
                }
                if (!moved) break;
            }
            return position;
        }

        /// <summary>
        /// 충격파 같은 범위 공격을 잠깐 보여 준다. 번쩍인 원 위로 고리가 퍼져 나간다.
        /// unscaled면 게임이 멈춰 있어도(보스 등장 연출) 실제 시간으로 퍼진다.
        /// </summary>
        public void ShowBlast(Vector2 center, float radius, Color color, bool unscaled = false)
        {
            if (_root == null) return;
            BlastRing.Spawn(_root.transform, center, radius, color, unscaled);
        }
    }
}
