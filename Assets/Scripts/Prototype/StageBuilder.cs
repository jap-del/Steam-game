using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    public struct EnemySpawn
    {
        public EnemyKind Kind;
        /// <summary>적이 설 발 위치.</summary>
        public Vector2 Feet;

        public EnemySpawn(EnemyKind kind, Vector2 feet)
        {
            Kind = kind;
            Feet = feet;
        }
    }

    /// <summary>방의 종류. 한 스테이지는 방 여섯 개로 이루어진다.</summary>
    public enum RoomType
    {
        Mob = 0,
        MidBoss = 1,
        Shop = 2,
        Puzzle = 3,
        Boss = 4,
        /// <summary>스테이지 앞에 머무는 거점. 첫 거점에서는 난이도를 고르고, 그 뒤의 거점에서는 강화를 산다.</summary>
        Hub = 5,
    }

    /// <summary>만들어진 방의 정보.</summary>
    public sealed class StageLayout
    {
        public RoomType Type;
        public float Width;
        public Vector2 PlayerSpawn;
        public Vector2 ExitPosition;
        public bool HasDummy;
        public Vector2 DummyFeet;
        public readonly List<EnemySpawn> Enemies = new List<EnemySpawn>();
        /// <summary>상점 물건이 놓일 자리 (발 위치).</summary>
        public readonly List<Vector2> ShopSlots = new List<Vector2>();
        /// <summary>퍼즐방의 발판 자리 (윗면 가운데).</summary>
        public readonly List<Vector2> Plates = new List<Vector2>();
        /// <summary>false이면 닿아서 나가는 출구 문이 없다. 첫 거점은 난이도 문으로만 나간다.</summary>
        public bool HasExit = true;
        /// <summary>첫 거점의 난이도 문 자리 (발 위치). Difficulty.Levels와 같은 순서다.</summary>
        public readonly List<Vector2> DifficultyDoors = new List<Vector2>();
        /// <summary>첫 거점의 이벤트 문. 나중에 이벤트나 DLC에 쓴다.</summary>
        public bool HasEventDoor;
        public Vector2 EventDoor;
        /// <summary>2스테이지 거점부터 있는 강화의 제단.</summary>
        public bool HasAltar;
        public Vector2 Altar;
        /// <summary>보스 기믹에 쓰는 자리 (발 위치). 1스테이지 보스방에서는 봉인석이 놓인다.</summary>
        public readonly List<Vector2> GimmickPoints = new List<Vector2>();
    }

    /// <summary>
    /// 방을 만든다. 전투방은 미리 정해 둔 구간(평지, 계단, 구덩이, 언덕, 탑, 섬)을
    /// 무작위 순서로 이어 붙이고, 보스방과 상점, 퍼즐방은 정해진 모양으로 만든다.
    /// 스테이지마다 지역이 다르다. 1스테이지는 무너진 성채, 2스테이지는 빛의 성소, 3스테이지는 멈춘 시계탑,
    /// 4스테이지는 황혼의 협곡, 5스테이지는 첫 밤의 숲, 6스테이지는 해의 요람이다.
    /// 빛의 성소에는 밟으면 금이 가서 깨지는 유리 발판이, 멈춘 시계탑에는 박자에 맞춰 솟는 바닥 가시가,
    /// 황혼의 협곡에는 밟으면 무너지는 바위 발판이 있다. 첫 밤의 숲은 높은 나무 발판과 뿌리 다리,
    /// 해의 요람은 앞 지역들의 유리 발판과 가시가 섞여 나온다.
    /// </summary>
    public static class StageBuilder
    {
        /// <summary>지역의 색과 장식.</summary>
        private sealed class Theme
        {
            public string Name;
            public Color Solid;
            public Color Backdrop;
            public Color Cap;
            public Color FarWall;
            public Color Background;
            /// <summary>배경에 희미한 빛줄기를 내린다.</summary>
            public bool LightShafts;
            /// <summary>배경에 천천히 도는 큰 톱니바퀴를 건다.</summary>
            public bool Gears;
            /// <summary>배경의 빛줄기 색. 정하지 않으면(투명) 푸른빛(LightShaftColor)을 쓴다.</summary>
            public Color ShaftColor;
            /// <summary>방 뒤에 지는 해를 낮게 건다.</summary>
            public bool Sunset;
            /// <summary>배경 기둥 대신 나무를 세우고, 하늘에 별을 뿌린다.</summary>
            public bool Forest;
            /// <summary>방 뒤 높은 곳에 커다란 해의 고리를 건다.</summary>
            public bool SunHalo;
            /// <summary>이 지역 차림의 적 그림 판 이름 끝(Brute_Clock의 Clock). 비어 있으면 기본 그림(성채)을 쓴다.</summary>
            public string ArtSuffix;
            /// <summary>문(Gate_), 배경(Back_), 바닥 소품(Prop_) 그림 이름 끝.</summary>
            public string Look;
            /// <summary>열린 문의 소용돌이 색.</summary>
            public Color GateOpen;
            /// <summary>바깥 지역의 하늘 색(위에서 아래로). 있으면 먼 벽 대신 하늘을 칠한다.</summary>
            public Color[] SkyBands;
            /// <summary>방 안을 떠다니는 빛 알갱이(먼지, 빛, 불티, 반딧불)의 색과 흐름.</summary>
            public Color MoteColor;
            public Vector2 MoteDrift;
            public bool MoteBlink;
            /// <summary>바닥 이끼 띠 위에 풀포기를 듬성듬성 돋운다.</summary>
            public bool Grass;
            /// <summary>문과 소품의 불빛 색(횃불은 주황, 버섯은 청록 등).</summary>
            public Color LampColor;
            /// <summary>구덩이 아래로 이어 칠하는 배경 그림 맨 아래의 색.</summary>
            public Color PitColor;
        }

        private static readonly Theme Citadel = new Theme
        {
            LampColor = new Color(1f, 0.62f, 0.3f, 0.3f),
            PitColor = Hex("#11121c"),
            Look = "Citadel",
            GateOpen = new Color(0.45f, 1f, 0.75f, 1f),
            MoteColor = new Color(1f, 0.92f, 0.75f, 0.22f),
            MoteDrift = new Vector2(0.12f, -0.04f),
            Grass = true,
            Name = "무너진 성채",
            Solid = new Color(0.32f, 0.34f, 0.42f, 1f),
            Backdrop = new Color(0.13f, 0.14f, 0.2f, 1f),
            Cap = new Color(0.36f, 0.58f, 0.55f, 1f),
            FarWall = new Color(0.105f, 0.115f, 0.165f, 1f),
            Background = new Color(0.09f, 0.1f, 0.14f, 1f),
        };

        private static readonly Theme Sanctum = new Theme
        {
            LampColor = new Color(1f, 0.85f, 0.5f, 0.28f),
            PitColor = Hex("#1e1d28"),
            Look = "Sanctum",
            GateOpen = new Color(1f, 0.9f, 0.55f, 1f),
            MoteColor = new Color(1f, 0.95f, 0.7f, 0.32f),
            MoteDrift = new Vector2(0.04f, 0.12f),
            ArtSuffix = "Sanctum",
            Name = "빛의 성소",
            Solid = new Color(0.55f, 0.52f, 0.6f, 1f),
            Backdrop = new Color(0.24f, 0.22f, 0.3f, 1f),
            Cap = new Color(0.85f, 0.75f, 0.45f, 1f),
            FarWall = new Color(0.16f, 0.15f, 0.21f, 1f),
            Background = new Color(0.1f, 0.09f, 0.13f, 1f),
            LightShafts = true,
        };

        private static readonly Theme Clocktower = new Theme
        {
            LampColor = new Color(1f, 0.68f, 0.32f, 0.28f),
            PitColor = Hex("#100b09"),
            Look = "Clock",
            GateOpen = new Color(1f, 0.72f, 0.38f, 1f),
            MoteColor = new Color(1f, 0.72f, 0.42f, 0.24f),
            MoteDrift = new Vector2(0.1f, 0.06f),
            ArtSuffix = "Clock",
            Name = "멈춘 시계탑",
            Solid = new Color(0.46f, 0.38f, 0.3f, 1f),
            Backdrop = new Color(0.2f, 0.15f, 0.12f, 1f),
            Cap = new Color(0.8f, 0.55f, 0.28f, 1f),
            FarWall = new Color(0.12f, 0.095f, 0.085f, 1f),
            Background = new Color(0.075f, 0.06f, 0.055f, 1f),
            Gears = true,
        };

        private static readonly Theme Canyon = new Theme
        {
            LampColor = new Color(1f, 0.6f, 0.35f, 0.26f),
            PitColor = Hex("#130a0e"),
            Look = "Canyon",
            GateOpen = new Color(1f, 0.62f, 0.42f, 1f),
            SkyBands = Hexes("#1a0c1e", "#2a1226", "#3e1a2a", "#582430", "#7a3434", "#a04a38", "#c4683e"),
            MoteColor = new Color(1f, 0.62f, 0.42f, 0.2f),
            MoteDrift = new Vector2(0.7f, 0.04f),
            Grass = true,
            ArtSuffix = "Canyon",
            Name = "황혼의 협곡",
            Solid = new Color(0.5f, 0.33f, 0.27f, 1f),
            Backdrop = new Color(0.24f, 0.13f, 0.13f, 1f),
            Cap = new Color(0.88f, 0.52f, 0.3f, 1f),
            FarWall = new Color(0.17f, 0.085f, 0.09f, 1f),
            Background = new Color(0.13f, 0.06f, 0.07f, 1f),
            Sunset = true,
        };

        private static readonly Theme Forest = new Theme
        {
            LampColor = new Color(0.45f, 1f, 0.85f, 0.26f),
            PitColor = Hex("#060b0f"),
            Look = "Forest",
            GateOpen = new Color(0.55f, 1f, 0.8f, 1f),
            SkyBands = Hexes("#04050c", "#060912", "#080d18", "#0b121f", "#0f1826", "#131f2e"),
            MoteColor = new Color(0.78f, 1f, 0.5f, 0.65f),
            MoteDrift = new Vector2(0.05f, 0.05f),
            MoteBlink = true,
            Grass = true,
            ArtSuffix = "Forest",
            Name = "첫 밤의 숲",
            Solid = new Color(0.22f, 0.27f, 0.3f, 1f),
            Backdrop = new Color(0.07f, 0.11f, 0.12f, 1f),
            Cap = new Color(0.3f, 0.52f, 0.46f, 1f),
            FarWall = new Color(0.045f, 0.06f, 0.085f, 1f),
            Background = new Color(0.025f, 0.03f, 0.06f, 1f),
            Forest = true,
        };

        private static readonly Theme Cradle = new Theme
        {
            LampColor = new Color(1f, 0.78f, 0.35f, 0.3f),
            PitColor = Hex("#170f12"),
            Look = "Cradle",
            GateOpen = new Color(1f, 0.85f, 0.45f, 1f),
            SkyBands = Hexes("#141428", "#1e1c3a", "#2e2648", "#4a3452", "#6e4656", "#946052"),
            MoteColor = new Color(1f, 0.75f, 0.35f, 0.4f),
            MoteDrift = new Vector2(0.05f, 0.35f),
            ArtSuffix = "Cradle",
            Name = "해의 요람",
            Solid = new Color(0.68f, 0.6f, 0.46f, 1f),
            Backdrop = new Color(0.34f, 0.28f, 0.2f, 1f),
            Cap = new Color(1f, 0.84f, 0.5f, 1f),
            FarWall = new Color(0.23f, 0.19f, 0.14f, 1f),
            Background = new Color(0.17f, 0.13f, 0.09f, 1f),
            LightShafts = true,
            ShaftColor = new Color(1f, 0.92f, 0.7f, 0.05f),
            SunHalo = true,
        };

        private static readonly Color SunsetColor = new Color(1f, 0.5f, 0.28f, 0.28f);
        private static readonly Color SunsetHazeColor = new Color(1f, 0.45f, 0.3f, 0.08f);
        private static readonly Color StarColor = new Color(0.85f, 0.9f, 1f, 0.5f);
        private static readonly Color MoonColor = new Color(0.8f, 0.85f, 1f, 0.16f);
        private static readonly Color TreeLeafColor = new Color(0.05f, 0.1f, 0.1f, 1f);
        private static readonly Color HaloColor = new Color(1f, 0.9f, 0.6f, 0.12f);
        private static readonly Color CanopyColor = new Color(0.36f, 0.52f, 0.42f, 1f);

        private static readonly Color BackgroundGearColor = new Color(0.22f, 0.17f, 0.13f, 1f);

        private static readonly Color GlassColor = new Color(0.7f, 0.92f, 1f, 0.6f);
        private static readonly Color GlassCapColor = new Color(0.85f, 1f, 1f, 0.9f);
        // 보스의 빛기둥(노랗고 곧게 내리꽂힘)과 헷갈리지 않도록 푸른빛으로 비스듬히 비춘다.
        private static readonly Color LightShaftColor = new Color(0.8f, 0.9f, 1f, 0.05f);
        private const float LightShaftTilt = -24f;

        private static Theme _theme = Citadel;

        private static Theme ThemeFor(int stage)
        {
            switch (stage)
            {
                case 1: return Citadel;
                case 2: return Sanctum;
                case 3: return Clocktower;
                case 4: return Canyon;
                case 5: return Forest;
                default: return stage <= 0 ? Citadel : Cradle;
            }
        }

        /// <summary>그 스테이지의 지역 이름. 화면에 보여 준다.</summary>
        public static string AreaNameFor(int stage)
        {
            return ThemeFor(stage).Name;
        }

        /// <summary>
        /// 지금 지역 차림의 적 그림 판 이름. 같은 적이라도 지역마다 입은 것과 생김새가 다르다(성소는 빛의 하수인,
        /// 시계탑은 태엽 장치, 협곡은 황혼의 약탈자, 숲은 이끼와 버섯, 요람은 용암과 해의 수정). 움직임과 공격은 같다.
        /// 그 지역 그림이 없으면(보스, 허수아비) 기본 그림 이름을 돌려준다.
        /// </summary>
        public static string EnemySheet(string kind)
        {
            if (string.IsNullOrEmpty(_theme.ArtSuffix)) return kind;
            string name = kind + "_" + _theme.ArtSuffix;
            return ArtCatalog.Find(name) != null ? name : kind;
        }

        /// <summary>지금 지역의 문, 배경, 소품 그림 이름 끝(Citadel, Sanctum, Clock, Canyon, Forest, Cradle).</summary>
        public static string Look => _theme.Look;

        /// <summary>지금 지역에서 열린 문의 소용돌이 색.</summary>
        public static Color GateOpenColor => _theme.GateOpen;

        /// <summary>지금 지역의 문과 소품 불빛 색.</summary>
        public static Color LampColor => _theme.LampColor;

        private static Color Hex(string hex)
        {
            Color color;
            ColorUtility.TryParseHtmlString(hex, out color);
            return color;
        }

        private static Color[] Hexes(params string[] hexes)
        {
            var colors = new Color[hexes.Length];
            for (int i = 0; i < hexes.Length; i++)
            {
                ColorUtility.TryParseHtmlString(hexes[i], out colors[i]);
            }
            return colors;
        }

        /// <summary>그 스테이지에서 카메라 뒤에 칠할 색.</summary>
        public static Color BackgroundFor(int stage)
        {
            return ThemeFor(stage).Background;
        }

        public const float GroundTop = -2.5f;
        /// <summary>이 높이 아래로 떨어지면 구덩이에 빠진 것으로 본다.</summary>
        public const float KillY = GroundTop - 9f;

        private const float GroundDepth = 7f;
        private const float PlatformThickness = 0.5f;
        /// <summary>밟을 수 있는 윗면에 얹는 이끼 띠의 두께. 그림에서 4픽셀이다.</summary>
        private const float CapHeight = 0.25f;

        private delegate float ChunkBuilder(Transform parent, float x, int stage, StageLayout layout);

        // 바닥 조각. 맞닿은 조각은 하나의 충돌체로 합쳐서 이음매에 걸리지 않게 한다.
        private static readonly List<Vector2> GroundSpans = new List<Vector2>();
        // 바닥 위에 바로 선 블록(계단 단, 기둥)이 덮는 가로 구간. 그 아래로는 바닥의 이끼 띠를 깔지 않는다.
        private static readonly List<Vector2> GroundCovers = new List<Vector2>();

        /// <summary>블록이 땅과 만나는 곳에 드리우는 그늘.</summary>
        private static readonly Color ContactShade = new Color(0f, 0f, 0f, 0.38f);
        /// <summary>떠 있는 발판의 아랫면 그늘.</summary>
        private static readonly Color UndersideShade = new Color(0f, 0f, 0f, 0.3f);
        /// <summary>이끼가 블록 옆면으로 흘러내리는 길이(유닛). 그림은 0.5유닛이다.</summary>
        private const float DripScale = 1f;
        /// <summary>윗면 이끼가 블록 가장자리 밖으로 살짝 튀어나오는 정도.</summary>
        private const float CapOverhang = 0.0625f;
        /// <summary>지역 윗면 띠(TerraTop_)에서 걷는 선 위로 솟은 부분과 아래로 내려온 부분(유닛). 그림에서 8픽셀과 16픽셀이다.</summary>
        private const float TopAbove = 0.25f;
        private const float TopBelow = 0.5f;
        /// <summary>바닥 속 그늘: 윗면에서 이만큼 아래까지는 그림이 그대로 보이고, DepthDark부터는 구덩이 색에 잠긴다.</summary>
        private const float DepthClear = 0.6f;
        private const float DepthDark = 4.6f;
        /// <summary>드러난 옆면의 그늘이 번지는 너비(유닛).</summary>
        private const float EdgeShadeWidth = 0.6f;
        /// <summary>방 끝 벽은 바닥과 같은 그림이지만 조금 어둡게 해서 싸움 공간의 테두리로 보이게 한다.</summary>
        private static readonly Color WallTint = new Color(0.78f, 0.78f, 0.84f, 1f);

        public static StageLayout Build(Transform parent, RoomType type, int stage, bool withDummy)
        {
            var layout = new StageLayout();
            layout.Type = type;
            GroundSpans.Clear();
            GroundCovers.Clear();
            _theme = ThemeFor(stage);

            switch (type)
            {
                case RoomType.MidBoss:
                    if (stage >= 6) BuildFirstChildRoom(parent, layout);
                    else if (stage == 5) BuildHungryRoom(parent, layout);
                    else if (stage == 4) BuildHunterRoom(parent, layout);
                    else if (stage == 3) BuildKnightRoom(parent, layout);
                    else if (stage == 2) BuildTwinRoom(parent, layout);
                    else BuildGatekeeperRoom(parent, layout);
                    break;
                case RoomType.Boss:
                    if (stage >= 6) BuildLightSelfRoom(parent, layout);
                    else if (stage == 5) BuildNightRoom(parent, layout);
                    else if (stage == 4) BuildGiantRoom(parent, layout);
                    else if (stage == 3) BuildMasterRoom(parent, layout);
                    else if (stage == 2) BuildLightLordRoom(parent, layout);
                    else BuildGuardianRoom(parent, layout);
                    break;
                case RoomType.Shop:
                    BuildShopRoom(layout);
                    break;
                case RoomType.Puzzle:
                    BuildPuzzleRoom(parent, layout);
                    break;
                case RoomType.Hub:
                    BuildHubRoom(layout, stage);
                    break;
                default:
                    BuildMobRoom(parent, layout, stage, withDummy);
                    break;
            }

            // 풀과 소품은 꾸밈일 뿐이라, 방의 씨앗에서 이어지는 무작위 값(적과 상점 물건)을 바꾸지 않게 상태를 되돌린다.
            Random.State decorKeep = Random.state;
            for (int i = 0; i < GroundSpans.Count; i++)
            {
                float left = GroundSpans[i].x;
                float right = GroundSpans[i].y;
                Solid(parent, "Ground", new Vector2((left + right) * 0.5f, GroundTop - GroundDepth * 0.5f), new Vector2(right - left, GroundDepth));
                DepthShade(parent, left, right);
                const float wall = 0.01f;
                if (left > wall) EdgeShade(parent, left, GroundTop, GroundTop - GroundDepth, 1);
                if (right < layout.Width - wall) EdgeShade(parent, right, GroundTop, GroundTop - GroundDepth, -1);
                GroundCap(parent, left, right, layout.Width);
                if (_theme.Grass) Grass(parent, left, right);
            }
            if (type != RoomType.Shop && type != RoomType.Hub) Props(parent, layout);
            Random.state = decorKeep;
            GroundSpans.Clear();
            GroundCovers.Clear();

            Solid(parent, "WallLeft", new Vector2(-0.5f, GroundTop + 8f), new Vector2(1f, 34f));
            Solid(parent, "WallRight", new Vector2(layout.Width + 0.5f, GroundTop + 8f), new Vector2(1f, 34f));
            if (HasTerrain)
            {
                // 방 끝 벽의 안쪽 면: 방 쪽 배경에 벽 그늘이 드리운다.
                EdgeShade(parent, 0f, GroundTop + 25f, GroundTop - GroundDepth, -1, true);
                EdgeShade(parent, layout.Width, GroundTop + 25f, GroundTop - GroundDepth, 1, true);
            }

            if (_theme.SkyBands != null)
            {
                SkyBands(parent, layout.Width);
            }
            else
            {
                // 방 뒤쪽을 덮는 먼 벽. 타일을 두 배 크기로 깔아서 멀리 있는 것처럼 보이게 한다.
                PixelSprites.CreateTiled("FarWall", parent, new Vector2(layout.Width * 0.5f, GroundTop + 6f), new Vector2(layout.Width + 40f, 40f), "Stone", PixelSprites.PixelsPerUnit * 0.5f, _theme.FarWall, -20);
            }
            Sky(parent, layout.Width);
            BackStrip(parent, layout.Width);
            Motes(parent);
            return layout;
        }

        // ---- 방 종류 ----

        /// <summary>전투방: 안전한 시작 구간, 무작위 구간 몇 개, 출구 구간.</summary>
        private static void BuildMobRoom(Transform parent, StageLayout layout, int stage, bool withDummy)
        {
            float x = 0f;
            float startWidth = withDummy ? 13f : 8f;
            Ground(x, x + startWidth);
            layout.PlayerSpawn = new Vector2(x + 3f, GroundTop);
            if (withDummy)
            {
                layout.HasDummy = true;
                layout.DummyFeet = new Vector2(x + 9f, GroundTop);
            }
            x += startWidth;

            // 빛의 성소에서는 구덩이 구간 대신 유리 발판이 있는 구간이, 멈춘 시계탑에서는 가시 구간이 나온다.
            ChunkBuilder[] chunks;
            if (_theme == Sanctum) chunks = new ChunkBuilder[] { Flat, Steps, Terrace, Tower, GlassBridge, GlassClimb, Colonnade };
            else if (_theme == Clocktower) chunks = new ChunkBuilder[] { Flat, Steps, Terrace, Tower, Islands, SpikeHall, SpikeStairs };
            else if (_theme == Canyon) chunks = new ChunkBuilder[] { Flat, Steps, Pit, Islands, Mesa, CrumbleBridge, CrumbleLedges };
            else if (_theme == Forest) chunks = new ChunkBuilder[] { Flat, Steps, Terrace, Tower, RootBridge, Treetops };
            else if (_theme == Cradle) chunks = new ChunkBuilder[] { Flat, Tower, GlassBridge, GlassClimb, SpikeHall, SpikeStairs, Colonnade, Mesa };
            else chunks = new ChunkBuilder[] { Flat, Steps, Pit, Terrace, Tower, Islands };
            int count = stage >= 3 ? 3 : 2;
            int previous = -1;
            for (int i = 0; i < count; i++)
            {
                int pick = Random.Range(0, chunks.Length);
                if (pick == previous) pick = (pick + 1) % chunks.Length;
                previous = pick;

                float width = chunks[pick](parent, x, stage, layout);
                Decorate(parent, x, width);
                x += width;
            }

            Ground(x, x + 10f);
            layout.ExitPosition = new Vector2(x + 6.5f, GroundTop);
            layout.Width = x + 10f;
        }

        /// <summary>1스테이지 중간 보스방: 성채의 문지기. 돌진이 벽까지 닿는 넓은 평지와, 돌진을 피할 발판 두 개.</summary>
        private static void BuildGatekeeperRoom(Transform parent, StageLayout layout)
        {
            const float width = 40f;
            Ground(0f, width);
            Platform(parent, 10f, 2.2f, 4f);
            Platform(parent, 30f, 2.2f, 4f);
            Decorate(parent, 0f, width);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.MidBoss, new Vector2(27f, GroundTop)));
            layout.ExitPosition = new Vector2(37f, GroundTop);
            layout.Width = width;
        }

        /// <summary>1스테이지 보스방: 봉인의 수호자. 양쪽 발판과 가운데 바닥에 봉인석이 설 자리가 있다.</summary>
        private static void BuildGuardianRoom(Transform parent, StageLayout layout)
        {
            const float width = 40f;
            Ground(0f, width);
            Platform(parent, 9f, 2.4f, 4f);
            Platform(parent, 31f, 2.4f, 4f);
            Decorate(parent, 0f, width);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.Boss, new Vector2(27f, GroundTop)));
            layout.ExitPosition = new Vector2(37f, GroundTop);
            layout.Width = width;
            // 봉인석이 서는 자리: 왼쪽 발판 위, 가운데 바닥, 오른쪽 발판 위. 순서는 이 차례로 0, 1, 2번이다.
            layout.GimmickPoints.Add(new Vector2(9f, GroundTop + 2.4f));
            layout.GimmickPoints.Add(new Vector2(20f, GroundTop));
            layout.GimmickPoints.Add(new Vector2(31f, GroundTop + 2.4f));
        }

        /// <summary>2스테이지 중간 보스방: 쌍둥이 수문장. 해는 가까이, 달은 멀리서 싸운다.</summary>
        private static void BuildTwinRoom(Transform parent, StageLayout layout)
        {
            const float width = 40f;
            Ground(0f, width);
            Platform(parent, 11f, 2.2f, 4f);
            Platform(parent, 29f, 2.2f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.TwinSun, new Vector2(22f, GroundTop)));
            layout.Enemies.Add(new EnemySpawn(EnemyKind.TwinMoon, new Vector2(32f, GroundTop)));
            layout.ExitPosition = new Vector2(37f, GroundTop);
            layout.Width = width;
        }

        /// <summary>2스테이지 보스방: 백광의 군주. 양쪽 발판과, 거기서 대시로 건너가는 가운데의 높은 유리 발판.</summary>
        private static void BuildLightLordRoom(Transform parent, StageLayout layout)
        {
            const float width = 42f;
            Ground(0f, width);
            Platform(parent, 10f, 2.4f, 4f);
            Platform(parent, 32f, 2.4f, 4f);
            Glass(parent, 21f, 3.6f, 5f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.LightLord, new Vector2(30f, GroundTop)));
            layout.ExitPosition = new Vector2(39f, GroundTop);
            layout.Width = width;
        }

        /// <summary>3스테이지 중간 보스방: 태엽 기사. 평지와 양쪽 발판. 시계 감옥은 방 어디에나 서고, 진자는 방 끝에서 끝까지 지나간다.</summary>
        private static void BuildKnightRoom(Transform parent, StageLayout layout)
        {
            const float width = 40f;
            Ground(0f, width);
            Platform(parent, 11f, 2.2f, 4f);
            Platform(parent, 29f, 2.2f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.ClockKnight, new Vector2(26f, GroundTop)));
            layout.ExitPosition = new Vector2(37f, GroundTop);
            layout.Width = width;
        }

        /// <summary>3스테이지 보스방: 시계탑의 주인. 넓은 평지, 양쪽의 낮은 발판, 가운데의 높은 발판.</summary>
        private static void BuildMasterRoom(Transform parent, StageLayout layout)
        {
            const float width = 44f;
            Ground(0f, width);
            Platform(parent, 10f, 2.4f, 4f);
            Platform(parent, 34f, 2.4f, 4f);
            Platform(parent, 22f, 4.2f, 5f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.ClockMaster, new Vector2(32f, GroundTop)));
            layout.ExitPosition = new Vector2(41f, GroundTop);
            layout.Width = width;
        }

        /// <summary>
        /// 4스테이지 중간 보스방: 노을 사냥꾼. 넓은 평지(사냥꾼의 긴 그림자가 바닥에 누울 자리)와
        /// 양쪽의 높은 발판(화살비를 피해 올라가지만 그림자에서는 멀어진다).
        /// </summary>
        private static void BuildHunterRoom(Transform parent, StageLayout layout)
        {
            const float width = 42f;
            Ground(0f, width);
            Platform(parent, 9f, 2.6f, 4f);
            Platform(parent, 33f, 2.6f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.DuskHunter, new Vector2(28f, GroundTop)));
            layout.ExitPosition = new Vector2(39f, GroundTop);
            layout.Width = width;
        }

        /// <summary>4스테이지 보스방: 해를 붙드는 거인. 굴러오는 해가 끝까지 닿는 아주 넓은 평지와 양쪽 끝의 낮은 발판.</summary>
        private static void BuildGiantRoom(Transform parent, StageLayout layout)
        {
            const float width = 46f;
            Ground(0f, width);
            Platform(parent, 7f, 2.4f, 4f);
            Platform(parent, 39f, 2.4f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.SunGiant, new Vector2(31f, GroundTop)));
            layout.ExitPosition = new Vector2(43f, GroundTop);
            layout.Width = width;
        }

        /// <summary>5스테이지 중간 보스방: 굶주린 그림자. 웅덩이가 고이는 평지와 양쪽 발판.</summary>
        private static void BuildHungryRoom(Transform parent, StageLayout layout)
        {
            const float width = 40f;
            Ground(0f, width);
            Platform(parent, 11f, 2.4f, 4f);
            Platform(parent, 29f, 2.4f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.HungryShadow, new Vector2(27f, GroundTop)));
            layout.ExitPosition = new Vector2(37f, GroundTop);
            layout.Width = width;
        }

        /// <summary>5스테이지 보스방: 끝나지 않는 밤. 넓은 평지, 양쪽의 낮은 발판, 가운데의 높은 발판.</summary>
        private static void BuildNightRoom(Transform parent, StageLayout layout)
        {
            const float width = 46f;
            Ground(0f, width);
            Platform(parent, 10f, 2.4f, 4f);
            Platform(parent, 36f, 2.4f, 4f);
            Platform(parent, 23f, 4.4f, 5f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.EndlessNight, new Vector2(33f, GroundTop)));
            layout.ExitPosition = new Vector2(43f, GroundTop);
            layout.Width = width;
        }

        /// <summary>
        /// 6스테이지 중간 보스방: 첫 번째 해의 아이. 바닥 위로 넓은 차양 발판 둘이 그늘을 드리운다.
        /// 차양의 윗면 가운데가 기믹 자리(GimmickPoints)다.
        /// </summary>
        private static void BuildFirstChildRoom(Transform parent, StageLayout layout)
        {
            const float width = 44f;
            Ground(0f, width);
            Canopy(parent, 13f, 3.4f, 5f);
            Canopy(parent, 31f, 3.4f, 5f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.FirstChild, new Vector2(24f, GroundTop)));
            layout.ExitPosition = new Vector2(41f, GroundTop);
            layout.Width = width;
            layout.GimmickPoints.Add(new Vector2(13f, GroundTop + 3.4f));
            layout.GimmickPoints.Add(new Vector2(31f, GroundTop + 3.4f));
        }

        /// <summary>6스테이지 보스방: 빛의 나. 가운데가 비어 있는 넓은 평지와 양쪽 발판.</summary>
        private static void BuildLightSelfRoom(Transform parent, StageLayout layout)
        {
            const float width = 44f;
            Ground(0f, width);
            Platform(parent, 10f, 2.4f, 4f);
            Platform(parent, 34f, 2.4f, 4f);
            Decorate(parent, 0f, width, false);
            layout.PlayerSpawn = new Vector2(4f, GroundTop);
            layout.Enemies.Add(new EnemySpawn(EnemyKind.LightSelf, new Vector2(32f, GroundTop)));
            layout.ExitPosition = new Vector2(41f, GroundTop);
            layout.Width = width;
        }

        /// <summary>상점: 물건 자리 세 개가 있는 작은 방.</summary>
        private static void BuildShopRoom(StageLayout layout)
        {
            const float width = 30f;
            Ground(0f, width);
            layout.PlayerSpawn = new Vector2(3f, GroundTop);
            layout.ShopSlots.Add(new Vector2(9f, GroundTop));
            layout.ShopSlots.Add(new Vector2(14f, GroundTop));
            layout.ShopSlots.Add(new Vector2(19f, GroundTop));
            layout.ExitPosition = new Vector2(26f, GroundTop);
            layout.Width = width;
        }

        /// <summary>
        /// 거점: 적이 없는 방. 1스테이지 거점에는 난이도마다 문이 하나씩 있고 이벤트 문이 따로 있다.
        /// 2스테이지 거점부터는 강화의 제단과 다음 스테이지로 가는 문이 있다.
        /// </summary>
        private static void BuildHubRoom(StageLayout layout, int stage)
        {
            const float width = 34f;
            Ground(0f, width);
            layout.PlayerSpawn = new Vector2(3f, GroundTop);
            layout.ExitPosition = new Vector2(30f, GroundTop);
            if (stage <= 1)
            {
                for (int i = 0; i < Difficulty.Levels.Length; i++)
                {
                    layout.DifficultyDoors.Add(new Vector2(9f + i * 5f, GroundTop));
                }
                layout.HasEventDoor = true;
                layout.EventDoor = new Vector2(28f, GroundTop);
                layout.HasExit = false;
            }
            else
            {
                layout.HasAltar = true;
                layout.Altar = new Vector2(14f, GroundTop);
            }
            layout.Width = width;
        }

        /// <summary>퍼즐방: 떨어져 있는 발판 두 개를 동시에 밟아야 한다. 분신을 써야 풀 수 있다.</summary>
        private static void BuildPuzzleRoom(Transform parent, StageLayout layout)
        {
            const float width = 44f;
            Ground(0f, width);
            Decorate(parent, 0f, width);
            layout.PlayerSpawn = new Vector2(3f, GroundTop);
            layout.Plates.Add(new Vector2(12f, GroundTop));

            if (Random.value < 0.5f)
            {
                // 두 번째 발판이 높은 곳에 있는 변형.
                Platform(parent, 25f, 1.8f, 3f);
                Platform(parent, 31f, 3.4f, 4f);
                layout.Plates.Add(new Vector2(31f, GroundTop + 3.4f));
            }
            else
            {
                layout.Plates.Add(new Vector2(30f, GroundTop));
            }

            layout.ExitPosition = new Vector2(40f, GroundTop);
            layout.Width = width;
        }

        // ---- 구간들. 각 함수는 구간의 너비를 돌려준다. ----

        private static float Flat(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 26f);
            Spawn(layout, EnemyKind.Brute, x + 11f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 18f, 0f);
            if (stage >= 2) Spawn(layout, EnemyKind.Shooter, x + 23f, 0f);
            return 26f;
        }

        private static float Steps(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            Platform(parent, x + 7f, 1.8f, 4f);
            Platform(parent, x + 13.5f, 3.6f, 4f);
            Platform(parent, x + 21f, 1.8f, 5f);
            Spawn(layout, EnemyKind.Shooter, x + 13.5f, 3.6f);
            Spawn(layout, EnemyKind.Brute, x + 17f, 0f);
            if (stage >= 2) Spawn(layout, EnemyKind.Brute, x + 21f, 1.8f);
            return 30f;
        }

        private static float Pit(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 10f);
            Ground(x + 15f, x + 28f);
            Platform(parent, x + 12.5f, 1.6f, 2f);
            Spawn(layout, EnemyKind.Brute, x + 20f, 0f);
            Spawn(layout, EnemyKind.Shooter, x + 25f, 0f);
            return 28f;
        }

        private static float Terrace(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            GroundBlock(parent, "Terrace", x + 9f, x + 21f, 2f);
            Spawn(layout, EnemyKind.Brute, x + 12.5f, 2f);
            Spawn(layout, EnemyKind.Brute, x + 18f, 2f);
            Spawn(layout, EnemyKind.Shooter, x + 26f, 0f);
            return 30f;
        }

        private static float Tower(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 26f);
            Platform(parent, x + 6f, 2f, 4f);
            Platform(parent, x + 12f, 4f, 4f);
            Platform(parent, x + 18f, 6f, 4f);
            Spawn(layout, EnemyKind.Shooter, x + 18f, 6f);
            Spawn(layout, EnemyKind.Brute, x + 10f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 22f, 0f);
            if (stage >= 3) Spawn(layout, EnemyKind.Shooter, x + 6f, 2f);
            return 26f;
        }

        private static float Islands(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 8f);
            Ground(x + 12f, x + 20f);
            Ground(x + 24f, x + 32f);
            Spawn(layout, EnemyKind.Brute, x + 16f, 0f);
            Spawn(layout, EnemyKind.Shooter, x + 28.5f, 0f);
            return 32f;
        }

        /// <summary>빛의 성소: 넓은 구덩이 위에 유리 발판 세 개. 멈춰 서면 깨지므로 계속 건너가야 한다.</summary>
        private static float GlassBridge(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 8f);
            Glass(parent, x + 10.5f, 1f, 3f);
            Glass(parent, x + 15f, 1.6f, 3f);
            Glass(parent, x + 19.5f, 1f, 3f);
            Ground(x + 22f, x + 34f);
            Spawn(layout, EnemyKind.Brute, x + 27f, 0f);
            Spawn(layout, EnemyKind.Shooter, x + 31f, 0f);
            return 34f;
        }

        /// <summary>빛의 성소: 유리 발판을 밟고 올라가야 위쪽의 원거리 적에게 닿는다.</summary>
        private static float GlassClimb(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 28f);
            Platform(parent, x + 6f, 2f, 4f);
            Glass(parent, x + 11f, 4f, 3f);
            Glass(parent, x + 16f, 6f, 3f);
            Platform(parent, x + 22f, 4.4f, 4f);
            Spawn(layout, EnemyKind.Shooter, x + 22f, 4.4f);
            Spawn(layout, EnemyKind.Brute, x + 14f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 25f, 0f);
            return 28f;
        }

        /// <summary>빛의 성소: 낮은 기둥 세 개 사이에서 싸우고, 기둥 위로 높은 발판이 걸쳐 있다.</summary>
        private static float Colonnade(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            for (int i = 0; i < 3; i++)
            {
                float columnX = x + 8f + i * 8f;
                GroundBlock(parent, "Column", columnX - 0.75f, columnX + 0.75f, 2f);
            }
            Platform(parent, x + 16f, 4.4f, 8f);
            Spawn(layout, EnemyKind.Shooter, x + 16f, 4.4f);
            Spawn(layout, EnemyKind.Brute, x + 12f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 20f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 27f, 0f);
            return 30f;
        }

        /// <summary>멈춘 시계탑: 바닥 가시가 번갈아 솟는 복도. 가시 사이의 빈 바닥과 가운데 발판에서 싸운다.</summary>
        private static float SpikeHall(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 32f);
            Spikes(parent, x + 5f, x + 9f, 0f);
            Spikes(parent, x + 13f, x + 17f, SpikeTrap.Period * 0.5f);
            Spikes(parent, x + 21f, x + 25f, 0f);
            Platform(parent, x + 15f, 3.2f, 4f);
            Spawn(layout, EnemyKind.Brute, x + 11f, 0f);
            Spawn(layout, EnemyKind.Shooter, x + 15f, 3.2f);
            Spawn(layout, EnemyKind.Brute, x + 19f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 28f, 0f);
            return 32f;
        }

        /// <summary>멈춘 시계탑: 가시가 깔린 바닥 위로 발판을 밟고 건너간다. 가시가 들어간 틈에 바닥으로 내려와도 된다.</summary>
        private static float SpikeStairs(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            Spikes(parent, x + 6f, x + 24f, SpikeTrap.Period * 0.25f);
            Platform(parent, x + 8f, 1.8f, 3.5f);
            Platform(parent, x + 14f, 3.2f, 3.5f);
            Platform(parent, x + 20f, 1.8f, 3.5f);
            Spawn(layout, EnemyKind.Shooter, x + 14f, 3.2f);
            Spawn(layout, EnemyKind.Shooter, x + 20f, 1.8f);
            Spawn(layout, EnemyKind.Brute, x + 27f, 0f);
            return 30f;
        }

        /// <summary>황혼의 협곡: 땅에서 솟은 낮은 바위와 높은 바위 언덕. 낮은 바위를 딛고 언덕 위의 적에게 올라간다.</summary>
        private static float Mesa(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            GroundBlock(parent, "Mesa", x + 7f, x + 10.5f, 1.8f);
            GroundBlock(parent, "Mesa", x + 12.5f, x + 20f, 3.6f);
            Spawn(layout, EnemyKind.Shooter, x + 18f, 3.6f);
            Spawn(layout, EnemyKind.Brute, x + 14.5f, 3.6f);
            Spawn(layout, EnemyKind.Brute, x + 25f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 4f, 0f);
            return 30f;
        }

        /// <summary>황혼의 협곡: 넓은 낭떠러지 위의 바위 발판. 밟으면 무너지므로 멈추지 않고 건너가야 한다.</summary>
        private static float CrumbleBridge(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 7f);
            Crumble(parent, x + 9.5f, 0.8f, 3f);
            Crumble(parent, x + 14f, 1.8f, 3f);
            Crumble(parent, x + 18.5f, 0.8f, 3f);
            Ground(x + 21f, x + 33f);
            Spawn(layout, EnemyKind.Shooter, x + 30f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 25f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 28f, 0f);
            return 33f;
        }

        /// <summary>황혼의 협곡: 바닥 위의 무너지는 바위 턱을 밟고 높은 발판의 원거리 적에게 올라간다.</summary>
        private static float CrumbleLedges(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 28f);
            Crumble(parent, x + 7f, 2f, 3f);
            Crumble(parent, x + 12f, 4f, 3f);
            Platform(parent, x + 18f, 5.4f, 4f);
            Spawn(layout, EnemyKind.Shooter, x + 18f, 5.4f);
            Spawn(layout, EnemyKind.Brute, x + 15f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 24f, 0f);
            return 28f;
        }

        /// <summary>첫 밤의 숲: 낭떠러지를 잇는 뿌리 다리. 높낮이가 다른 발판을 건너며 싸운다.</summary>
        private static float RootBridge(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 7f);
            Platform(parent, x + 10f, 1f, 4f);
            Platform(parent, x + 16f, 2.6f, 5f);
            Platform(parent, x + 22f, 1f, 4f);
            Ground(x + 25f, x + 34f);
            Spawn(layout, EnemyKind.Shooter, x + 16f, 2.6f);
            Spawn(layout, EnemyKind.Brute, x + 29f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 32f, 0f);
            return 34f;
        }

        /// <summary>첫 밤의 숲: 나뭇가지 발판 둘을 밟고 큰 나무의 우듬지까지 올라간다.</summary>
        private static float Treetops(Transform parent, float x, int stage, StageLayout layout)
        {
            Ground(x, x + 30f);
            const float canopyHeight = 5.6f;
            // 우듬지를 받치는 줄기. 그림일 뿐 부딪히지 않는다.
            PixelSprites.CreateTiled("BigTrunk", parent, new Vector2(x + 19f, GroundTop + (canopyHeight - 0.5f) * 0.5f), new Vector2(1.4f, canopyHeight - 0.5f), "Stone", PixelSprites.PixelsPerUnit, Color.Lerp(_theme.Backdrop, _theme.Solid, 0.5f), -5);
            Platform(parent, x + 8f, 2f, 4f);
            Platform(parent, x + 13f, 3.8f, 3f);
            Canopy(parent, x + 19f, canopyHeight, 6f);
            Spawn(layout, EnemyKind.Shooter, x + 19f, canopyHeight);
            Spawn(layout, EnemyKind.Brute, x + 5f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 24f, 0f);
            Spawn(layout, EnemyKind.Brute, x + 27f, 0f);
            return 30f;
        }

        // ---- 재료 ----

        /// <summary>
        /// 무너지는 바위 발판. 유리 발판과 같이 올라서면 떨리다가 무너지고 잠시 뒤 다시 생긴다(GlassPlatform).
        /// 생김새만 지역의 돌이다.
        /// </summary>
        private static void Crumble(Transform parent, float centerX, float height, float width)
        {
            Vector2 center = new Vector2(centerX, GroundTop + height - PlatformThickness * 0.5f);
            Vector2 size = new Vector2(width, PlatformThickness);
            Color rock = Color.Lerp(_theme.Solid, _theme.Backdrop, 0.25f);
            SpriteRenderer body = PixelSprites.CreateTiled("CrumbleRock", parent, center, size, "Stone", PixelSprites.PixelsPerUnit, rock, 0);
            var collider = body.gameObject.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.offset = Vector2.zero;
            var effector = collider.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 170f;
            collider.usedByEffector = true;

            float top = GroundTop + height;
            SpriteRenderer cap = PixelSprites.CreateTiled("CrumbleCap", parent, new Vector2(centerX, top - CapHeight * 0.5f), new Vector2(width, CapHeight), "Cap", PixelSprites.PixelsPerUnit, _theme.Cap, 1);
            // 금이 간 바위처럼 보이도록 가운데에 어두운 틈을 하나 긋는다.
            SpriteRenderer crack = PrototypeArt.CreateBox("CrumbleCrack", parent, new Vector2(centerX + width * 0.12f, center.y), new Vector2(0.0625f, PlatformThickness * 0.8f), UndersideShade, 1);
            body.gameObject.AddComponent<GlassPlatform>().Build(collider, new[] { body, cap, crack });
        }

        /// <summary>넓은 잎을 얹은 발판. 보통 발판과 같지만 위에 잎이 덮여 그늘을 드리우는 차양처럼 보인다.</summary>
        private static void Canopy(Transform parent, float centerX, float height, float width)
        {
            Platform(parent, centerX, height, width);
            Color leaf = _theme == Forest ? CanopyColor : Color.Lerp(_theme.Cap, _theme.Solid, 0.35f);
            float top = GroundTop + height;
            for (int i = 0; i < 3; i++)
            {
                float u = (i - 1) / 1f;
                var position = new Vector2(centerX + u * width * 0.32f, top + 0.15f + (i == 1 ? 0.2f : 0f));
                float diameter = width * (i == 1 ? 0.5f : 0.38f);
                SpriteRenderer puff = GroundArt.Place("CanopyLeaf", parent, GroundArt.Disc, position, leaf, 1);
                puff.transform.localScale = new Vector3(diameter * 2f, diameter * 0.9f, 1f);
            }
        }

        /// <summary>방 하나에 한 번, 하늘의 해와 달과 별을 건다. 먼 벽 바로 앞에 그린다.</summary>
        private static void Sky(Transform parent, float width)
        {
            if (_theme.Sunset)
            {
                // 지는 해: 방 가운데 뒤로 낮게 걸리고, 지평선을 따라 노을빛이 번진다.
                GroundArt.Orb("SettingSun", parent, new Vector2(width * 0.5f, GroundTop + 3.5f), 10f, SunsetColor, -19, 0.7f);
                HazardArt.Create("SunsetHaze", parent, new Vector2(width * 0.5f, GroundTop + 2.5f), new Vector2(width + 40f, 6f), HazardArt.Soft, SunsetHazeColor, -18);
            }
            if (_theme.Forest)
            {
                // 첫 밤의 하늘: 흐린 달과 별.
                GroundArt.Orb("Moon", parent, new Vector2(width * 0.7f, GroundTop + 12f), 3f, MoonColor, -19, 0.8f);
                int stars = Mathf.RoundToInt(width * 0.9f);
                for (int i = 0; i < stars; i++)
                {
                    var position = new Vector2(Random.Range(-6f, width + 6f), GroundTop + Random.Range(7f, 17f));
                    float size = Random.value < 0.15f ? 0.125f : 0.0625f;
                    Color color = HazardArt.WithAlpha(StarColor, StarColor.a * Random.Range(0.4f, 1f));
                    PrototypeArt.CreateBox("Star", parent, position, new Vector2(size, size), color, -19);
                }
            }
            if (_theme.SunHalo)
            {
                // 해의 요람: 방 뒤의 커다란 해와 그 둘레의 가는 고리. 화면 위의 글자 뒤를 덮지 않게 조금 낮게 건다.
                var sunCenter = new Vector2(width * 0.5f, GroundTop + 7.5f);
                GroundArt.Orb("CradleSun", parent, sunCenter, 8f, HazardArt.WithAlpha(HaloColor, 0.2f), -19, 0.6f);
                GroundArt.Orb("CradleHalo", parent, sunCenter, 14f, HaloColor, -19, 1f, 0.25f);
            }
        }

        /// <summary>바닥에 박자 맞춰 솟는 가시를 깐다. offset만큼 박자를 늦춰서 옆의 가시와 엇갈리게 한다.</summary>
        private static void Spikes(Transform parent, float left, float right, float offset)
        {
            SpikeTrap.Create(parent, left, right, GroundTop, offset);
        }

        private static void Ground(float left, float right)
        {
            int last = GroundSpans.Count - 1;
            if (last >= 0 && Mathf.Abs(GroundSpans[last].y - left) < 0.001f)
            {
                GroundSpans[last] = new Vector2(GroundSpans[last].x, right);
            }
            else
            {
                GroundSpans.Add(new Vector2(left, right));
            }
        }

        /// <summary>
        /// 바닥에서 height만큼 높은 곳에 윗면이 오는 발판.
        /// 아래에서는 뚫고 올라갈 수 있고 위에서는 밟고 설 수 있다. 적도 마찬가지다.
        /// </summary>
        private static void Platform(Transform parent, float centerX, float height, float width)
        {
            bool art = HasTerrain && SceneryArt.Has("Plat_" + _theme.Look);
            BoxCollider2D collider = Solid(parent, "Platform", new Vector2(centerX, GroundTop + height - PlatformThickness * 0.5f), new Vector2(width, PlatformThickness),
                art ? "Plat_" + _theme.Look : null);
            var effector = collider.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 170f;
            collider.usedByEffector = true;
            float top = GroundTop + height;
            if (art)
            {
                // 지역 발판(널빤지, 대리석 판, 들보, 바위 턱, 이끼 낀 통나무, 금 테두리 판)은 윗면까지 그려져 있다. 양 끝에 마구리를 단다.
                float middle = top - PlatformThickness * 0.5f;
                SpriteRenderer rightEnd = SceneryArt.Place("PlatEnd_" + _theme.Look, parent, new Vector2(centerX + width * 0.5f, middle), Color.white, 0);
                SpriteRenderer leftEnd = SceneryArt.Place("PlatEnd_" + _theme.Look, parent, new Vector2(centerX - width * 0.5f, middle), Color.white, 0);
                if (leftEnd != null) leftEnd.flipX = true;
                PrototypeArt.CreateBox("PlatformUnderside", parent, new Vector2(centerX, top - PlatformThickness - 0.06f), new Vector2(width * 0.9f, 0.12f), new Color(0f, 0f, 0f, 0.18f), -1);
                return;
            }
            Cap(parent, centerX - width * 0.5f, centerX + width * 0.5f, top);
            // 아랫면에 옅은 그늘을 두어 판이 두께를 갖고 떠 있는 것처럼 보이게 한다.
            PrototypeArt.CreateBox("PlatformUnderside", parent, new Vector2(centerX, top - PlatformThickness + 0.0625f), new Vector2(width, 0.125f), UndersideShade, 1);
            Drips(parent, centerX - width * 0.5f, centerX + width * 0.5f, top, 0.4f);
        }

        /// <summary>
        /// 유리 발판. 보통 발판처럼 아래에서 뚫고 올라갈 수 있지만, 플레이어가 올라서면 금이 가다가 깨진다.
        /// 깨진 발판은 잠시 뒤 다시 생긴다.
        /// </summary>
        private static void Glass(Transform parent, float centerX, float height, float width)
        {
            Vector2 center = new Vector2(centerX, GroundTop + height - PlatformThickness * 0.5f);
            Vector2 size = new Vector2(width, PlatformThickness);
            SpriteRenderer body = PixelSprites.CreateTiled("GlassPlatform", parent, center, size, "Glass", PixelSprites.PixelsPerUnit, GlassColor, 0);
            var collider = body.gameObject.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.offset = Vector2.zero;
            var effector = collider.gameObject.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 170f;
            collider.usedByEffector = true;

            float top = GroundTop + height;
            SpriteRenderer cap = PixelSprites.CreateTiled("GlassCap", parent, new Vector2(centerX, top - CapHeight * 0.25f), new Vector2(width, CapHeight * 0.5f), "Cap", PixelSprites.PixelsPerUnit, GlassCapColor, 1);
            body.gameObject.AddComponent<GlassPlatform>().Build(collider, new[] { body, cap });
        }

        /// <summary>
        /// 이 지역의 지형 그림(Tools/ArtGen/terrain.py)이 있는지. 있으면 바닥, 벽, 블록, 발판을 지역 그림으로 그리고
        /// 회색 벽돌 타일에 지역 색을 입히던 예전 방식은 쓰지 않는다.
        /// </summary>
        private static bool HasTerrain => _theme != null && !string.IsNullOrEmpty(_theme.Look) && SceneryArt.Has("Terra_" + _theme.Look);

        private static BoxCollider2D Solid(Transform parent, string name, Vector2 center, Vector2 size, string tile = null)
        {
            SpriteRenderer renderer;
            if (HasTerrain)
            {
                // 지역 그림은 색이 정해져 있다. 방 끝 벽은 바닥보다 조금 어둡게 둔다.
                string art = tile ?? "Terra_" + _theme.Look;
                Color tint = name.StartsWith("Wall") ? WallTint : Color.white;
                renderer = PixelSprites.CreateTiled(name, parent, center, size, art, PixelSprites.PixelsPerUnit, tint, 0);
            }
            else
            {
                renderer = PixelSprites.CreateTiled(name, parent, center, size, "Stone", PixelSprites.PixelsPerUnit, _theme.Solid, 0);
            }
            var collider = renderer.gameObject.AddComponent<BoxCollider2D>();
            // 타일로 그린 스프라이트는 크기를 늘리지 않으므로 충돌체 크기를 직접 정한다.
            collider.size = size;
            collider.offset = Vector2.zero;
            return collider;
        }

        /// <summary>밟을 수 있는 윗면에 이끼 띠를 얹는다. 충돌하지 않는다.</summary>
        private static void Cap(Transform parent, float left, float right, float top)
        {
            if (HasTerrain)
            {
                // 지역 윗면 띠: 위쪽 TopAbove는 풀, 이끼, 장식 테두리(발이 살짝 묻힌다), 아래는 윗단과 흘러내린 이끼나 모래.
                float height = TopAbove + TopBelow;
                PixelSprites.CreateTiled("Top", parent, new Vector2((left + right) * 0.5f, top + TopAbove - height * 0.5f), new Vector2(right - left, height),
                    "TerraTop_" + _theme.Look, PixelSprites.PixelsPerUnit, Color.white, 2);
                return;
            }
            PixelSprites.CreateTiled("Cap", parent, new Vector2((left + right) * 0.5f, top - CapHeight * 0.5f), new Vector2(right - left, CapHeight), "Cap", PixelSprites.PixelsPerUnit, _theme.Cap, 1);
        }

        /// <summary>
        /// 바닥 속으로 내려갈수록 어두워진다. 윗면 바로 아래는 그림이 그대로 보이고, 4유닛쯤 아래부터는 구덩이 색에 잠긴다.
        /// </summary>
        private static void DepthShade(Transform parent, float left, float right)
        {
            if (!HasTerrain) return;
            float width = right - left;
            float fadeTop = GroundTop - DepthClear;
            float fadeBottom = GroundTop - DepthDark;
            Color dark = _theme.PitColor;
            // GroundArt.Fade는 아래가 불투명한 0.5유닛 높이 그림이다.
            SpriteRenderer fade = GroundArt.Place("DepthShade", parent, GroundArt.Fade, new Vector2((left + right) * 0.5f, fadeBottom), Ui.Alpha(dark, 0.94f), 1);
            fade.transform.localScale = new Vector3(width * GroundArt.PixelsPerUnit, (fadeTop - fadeBottom) / 0.5f, 1f);
            float deep = fadeBottom - (GroundTop - GroundDepth);
            if (deep > 0f)
            {
                PrototypeArt.CreateBox("DepthDark", parent, new Vector2((left + right) * 0.5f, fadeBottom - deep * 0.5f), new Vector2(width, deep), Ui.Alpha(dark, 0.94f), 1);
            }
        }

        /// <summary>
        /// 드러난 옆면(구덩이 쪽 절벽, 블록의 옆, 방 끝 벽)에 그늘과 테두리 줄을 세워 덩어리가 두께를 갖게 한다.
        /// solidSide는 x에서 어느 쪽이 단단한 덩어리인지(-1 왼쪽, 1 오른쪽).
        /// cast가 아니면 그늘이 덩어리 안쪽으로 번지고(옆면 가장자리가 가장 어둡다), cast면 덩어리 밖, 방 쪽 배경으로 드리운다(방 끝 벽).
        /// 빛이 왼쪽 위에서 오므로 왼쪽을 보는 면(덩어리가 오른쪽)에는 가장자리 안쪽에 밝은 줄을 한 줄 세운다.
        /// </summary>
        private static void EdgeShade(Transform parent, float x, float top, float bottom, int solidSide, bool cast = false)
        {
            if (!HasTerrain || top <= bottom) return;
            float height = top - bottom;
            float middle = (top + bottom) * 0.5f;
            const float px = 1f / 32f;
            int fadeDir = cast ? -solidSide : solidSide;
            // GroundArt.Fade는 아래(기준점)가 진하고 위(+y)로 옅어진다. 옅어지는 쪽이 fadeDir을 향하게 돌린다.
            SpriteRenderer fade = GroundArt.Place("EdgeShade", parent, GroundArt.Fade, new Vector2(x, middle), new Color(0f, 0f, 0f, cast ? 0.4f : 0.55f), cast ? -1 : 1);
            fade.transform.localScale = new Vector3(height * GroundArt.PixelsPerUnit, EdgeShadeWidth / 0.5f, 1f);
            fade.transform.localRotation = Quaternion.Euler(0f, 0f, fadeDir > 0 ? -90f : 90f);
            // 가장자리 한 줄은 어둡게, 왼쪽을 보는 면은 그 안쪽 한 줄을 밝게.
            PrototypeArt.CreateBox("EdgeLine", parent, new Vector2(x + solidSide * px * 0.5f, middle), new Vector2(px, height), new Color(0f, 0f, 0f, 0.7f), 1);
            // 방 끝 벽에는 밝은 줄을 두지 않는다(이음매처럼 보인다).
            if (solidSide > 0 && !cast)
            {
                PrototypeArt.CreateBox("EdgeLit", parent, new Vector2(x + px * 1.5f, middle), new Vector2(px, height), new Color(1f, 1f, 1f, 0.12f), 1);
            }
        }

        /// <summary>
        /// 바닥에 바로 선 블록. 위는 밟을 수 있고 옆은 벽이다.
        /// 땅에서 솟아 나온 것처럼 보이도록 이렇게 꾸민다: 블록 아래로는 바닥의 이끼 띠를 깔지 않고(GroundCovers),
        /// 밑동에는 그늘과 벽을 타고 오르는 풀포기를, 윗면 모서리에는 옆으로 흘러내린 이끼를 둔다.
        /// </summary>
        private static void GroundBlock(Transform parent, string name, float left, float right, float height)
        {
            float top = GroundTop + height;
            Solid(parent, name, new Vector2((left + right) * 0.5f, GroundTop + height * 0.5f), new Vector2(right - left, height));
            GroundCovers.Add(new Vector2(left, right));
            Cap(parent, left - CapOverhang, right + CapOverhang, top);
            Drips(parent, left, right, top, Mathf.Min(height * 0.5f, 1f));

            // 밑동의 그늘: 땅에 묻힌 것처럼 아래가 어둡다.
            float shadeHeight = Mathf.Min(0.6f, height * 0.4f);
            SpriteRenderer shade = GroundArt.Place(name + "Shade", parent, GroundArt.Fade, new Vector2((left + right) * 0.5f, GroundTop), ContactShade, 1);
            shade.transform.localScale = new Vector3((right - left) * GroundArt.PixelsPerUnit, shadeHeight / 0.5f, 1f);

            // 옆면의 그늘과 테두리.
            EdgeShade(parent, left, top, GroundTop, 1);
            EdgeShade(parent, right, top, GroundTop, -1);

            // 벽 밑동에 풀이 돋아 벽을 조금 타고 오른다(풀이 있는 지역만).
            if (HasTerrain && !_theme.Grass) return;
            GroundArt.Place("Tuft", parent, GroundArt.Tuft, new Vector2(left, GroundTop - 0.03f), _theme.Cap, 2);
            GroundArt.Place("Tuft", parent, GroundArt.Tuft, new Vector2(right, GroundTop - 0.03f), _theme.Cap, 2, true);
        }

        /// <summary>윗면 양쪽 모서리에서 이끼가 옆면으로 흘러내린다. length는 흘러내리는 길이의 최대.</summary>
        private static void Drips(Transform parent, float left, float right, float top, float length)
        {
            // 지역 윗면 띠에는 흘러내린 이끼나 모래가 그려져 있다. 금 테두리나 놋쇠 난간에는 이끼를 흘리지 않는다.
            if (HasTerrain && !_theme.Grass) return;
            float scaleY = Mathf.Clamp(length / 0.5f, 0.3f, 2f) * DripScale;
            var scale = new Vector2(1f, scaleY);
            GroundArt.Place("MossDrip", parent, GroundArt.MossDrip, new Vector2(right, top - CapHeight * 0.4f), _theme.Cap, 1, false, scale);
            GroundArt.Place("MossDrip", parent, GroundArt.MossDrip, new Vector2(left, top - CapHeight * 0.4f), _theme.Cap, 1, true, scale);
        }

        /// <summary>
        /// 바닥 한 조각의 이끼 띠. 그 위에 선 블록이 덮는 곳은 비워 둔다. 방 끝 벽이 아닌 낭떠러지 쪽 끝에서는
        /// 이끼가 절벽으로 흘러내린다.
        /// </summary>
        private static void GroundCap(Transform parent, float left, float right, float roomWidth)
        {
            float from = left;
            // 덮인 구간을 왼쪽부터 차례로 건너뛴다.
            GroundCovers.Sort((a, b) => a.x.CompareTo(b.x));
            for (int i = 0; i < GroundCovers.Count; i++)
            {
                Vector2 cover = GroundCovers[i];
                if (cover.y <= from || cover.x >= right) continue;
                if (cover.x > from) Cap(parent, from, cover.x, GroundTop);
                from = Mathf.Max(from, cover.y);
            }
            if (from < right) Cap(parent, from, right, GroundTop);

            const float wall = 0.01f;
            if (HasTerrain && !_theme.Grass) return;
            if (left > wall) GroundArt.Place("MossDrip", parent, GroundArt.MossDrip, new Vector2(left, GroundTop - CapHeight * 0.4f), _theme.Cap, 2, true, new Vector2(1f, 1.6f));
            if (roomWidth <= 0f || right < roomWidth - wall) GroundArt.Place("MossDrip", parent, GroundArt.MossDrip, new Vector2(right, GroundTop - CapHeight * 0.4f), _theme.Cap, 2, false, new Vector2(1f, 1.6f));
        }

        private static void Spawn(StageLayout layout, EnemyKind kind, float x, float heightAboveGround)
        {
            layout.Enemies.Add(new EnemySpawn(kind, new Vector2(x, GroundTop + heightAboveGround)));
        }

        // ---- 지역 풍경 ----

        /// <summary>배경 그림 한 장의 크기(유닛). Tools/ArtGen/scenery.py의 BACK_W, BACK_H와 같다.</summary>
        private const float BackTileWidth = 16f;
        /// <summary>배경 그림의 아래쪽 반 유닛은 바닥에 가려진다.</summary>
        private const float BackSink = 0.5f;
        /// <summary>배경이 카메라를 따라오는 정도. 1에 가까울수록 멀리 있는 것처럼 느리게 지나간다.</summary>
        private const float BackParallax = 0.45f;
        /// <summary>바닥 소품은 싸움 뒤에 있어서 조금 어둡게 둔다.</summary>
        private static readonly Color PropTint = new Color(0.8f, 0.8f, 0.86f, 1f);

        /// <summary>바깥 지역(협곡, 숲, 요람)의 하늘. 위에서 아래로 색이 바뀌는 띠를 촘촘히 깐다.</summary>
        private static void SkyBands(Transform parent, float width)
        {
            Color[] stops = _theme.SkyBands;
            const int bands = 24;
            const float bottom = GroundTop - 3f;
            const float top = GroundTop + 26f;
            float height = (top - bottom) / bands;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)(bands - 1);
                float k = (1f - t) * (stops.Length - 1);
                int a = Mathf.Min(stops.Length - 2, Mathf.FloorToInt(k));
                Color color = Color.Lerp(stops[a], stops[a + 1], k - a);
                float y = bottom + (i + 0.5f) * height;
                PrototypeArt.CreateBox("Sky", parent, new Vector2(width * 0.5f, y), new Vector2(width + 80f, height + 0.02f), color, -20);
            }
        }

        /// <summary>
        /// 방 뒤의 지역 그림(창과 깃발, 스테인드글라스, 큰 시계, 메사, 밤 숲, 황금 열주)을 옆으로 이어 붙인다.
        /// 카메라보다 느리게 지나가서 멀리 있는 것처럼 보인다.
        /// </summary>
        private static void BackStrip(Transform parent, float width)
        {
            string name = "Back_" + _theme.Look;
            if (!SceneryArt.Has(name)) return;
            var strip = new GameObject("BackStrip");
            strip.transform.SetParent(parent, false);
            strip.AddComponent<ParallaxLayer>().Factor = BackParallax;
            // 카메라가 방 끝에서 끝까지 움직여도 그림이 모자라지 않도록 양옆을 넉넉히 깐다.
            float from = -40f;
            float to = width * (1f - BackParallax) + 40f;
            for (float x = from; x < to; x += BackTileWidth)
            {
                SceneryArt.Place(name, strip.transform, new Vector2(x, GroundTop - BackSink), Color.white, -17);
            }
            // 구덩이로 내려다보면 배경 그림 아래가 끊겨 보이지 않도록 그림 맨 아래 색으로 이어 칠한다.
            const float pitDepth = 16f;
            PrototypeArt.CreateBox("BackPit", strip.transform, new Vector2((from + to) * 0.5f, GroundTop - BackSink - pitDepth * 0.5f + 0.02f), new Vector2(to - from, pitDepth), _theme.PitColor, -17);
        }

        private static void Motes(Transform parent)
        {
            if (_theme.MoteColor.a <= 0f) return;
            var go = new GameObject("AmbientMotes");
            go.transform.SetParent(parent, false);
            var motes = go.AddComponent<AmbientMotes>();
            motes.Color = _theme.MoteColor;
            motes.Drift = _theme.MoteDrift;
            motes.Blink = _theme.MoteBlink;
            motes.Count = _theme.MoteBlink ? 14 : 20;
            motes.Size = _theme.MoteBlink ? 0.14f : 0.09f;
            motes.Wander = _theme.MoteBlink ? 0.5f : 0.2f;
        }

        /// <summary>바닥 이끼 띠 위에 풀포기를 듬성듬성 돋운다. 바닥에 선 블록 밑은 건너뛴다.</summary>
        private static void Grass(Transform parent, float left, float right)
        {
            for (float x = left + Random.Range(0.5f, 2f); x < right - 0.5f; x += Random.Range(1.5f, 4f))
            {
                if (Covered(x)) continue;
                GroundArt.Place("Tuft", parent, GroundArt.Tuft, new Vector2(x, GroundTop - 0.03f), _theme.Cap, 3, Random.value < 0.5f);
            }
        }

        private static bool Covered(float x)
        {
            for (int i = 0; i < GroundCovers.Count; i++)
            {
                if (x > GroundCovers[i].x - 0.6f && x < GroundCovers[i].y + 0.6f) return true;
            }
            return false;
        }

        /// <summary>
        /// 바닥 곳곳에 지역 소품(화로, 조각상, 촛대, 톱니 더미, 마른 나무, 빛나는 버섯, 해 수정 등)을 세운다.
        /// 싸움 뒤에 그리고 충돌하지 않는다. 출구, 발판, 시작 자리 둘레는 비워 둔다.
        /// </summary>
        private static void Props(Transform parent, StageLayout layout)
        {
            string first = "Prop_" + _theme.Look + "_0";
            if (!SceneryArt.Has(first)) return;
            for (int i = 0; i < GroundSpans.Count; i++)
            {
                float left = GroundSpans[i].x;
                float right = GroundSpans[i].y;
                for (float x = left + Random.Range(2f, 6f); x < right - 1.5f; x += Random.Range(7f, 13f))
                {
                    if (Covered(x) || NearKeySpot(layout, x)) continue;
                    string name = "Prop_" + _theme.Look + "_" + Random.Range(0, 3);
                    SpriteRenderer prop = SceneryArt.Place(name, parent, new Vector2(x, GroundTop - 0.06f), PropTint, -6);
                    if (prop == null) continue;
                    prop.flipX = Random.value < 0.5f;
                    SceneryArt.Light(prop.transform, name, _theme.LampColor, 1.6f, -5, prop.flipX);
                }
            }
        }

        private static bool NearKeySpot(StageLayout layout, float x)
        {
            if (layout.HasExit && Mathf.Abs(x - layout.ExitPosition.x) < 3f) return true;
            if (Mathf.Abs(x - layout.PlayerSpawn.x) < 2f) return true;
            for (int i = 0; i < layout.Plates.Count; i++)
            {
                if (Mathf.Abs(x - layout.Plates[i].x) < 2.5f) return true;
            }
            // 보스방에서는 보스가 서는 자리를 비워 둔다(보스 앞을 가리지 않게).
            if (layout.Type == RoomType.Boss || layout.Type == RoomType.MidBoss)
            {
                for (int i = 0; i < layout.Enemies.Count; i++)
                {
                    if (Mathf.Abs(x - layout.Enemies[i].Feet.x) < 5f) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 움직임이 눈에 보이도록 배경에 어두운 기둥을 세운다. 충돌하지 않는다.
        /// 보스방에서는 빛줄기를 넣지 않는다(빛기둥 공격과 헷갈리지 않게).
        /// </summary>
        private static void Decorate(Transform parent, float x, float width, bool lightShafts = true)
        {
            // 지역 배경 그림이 있으면 예전의 벽돌 기둥과 나무줄기는 세우지 않는다(그림이 깊이를 맡는다).
            int pillars = SceneryArt.Has("Back_" + _theme.Look) ? 0 : 3;
            for (int i = 0; i < pillars; i++)
            {
                if (_theme.Forest)
                {
                    // 첫 밤의 숲: 배경 기둥 대신 가느다란 나무줄기와 어두운 잎 뭉치.
                    float trunkX = x + Random.Range(1f, width - 1f);
                    float trunkHeight = Random.Range(6f, 11f);
                    float trunkWidth = Random.Range(0.6f, 1.2f);
                    PixelSprites.CreateTiled("Trunk", parent, new Vector2(trunkX, GroundTop + trunkHeight * 0.5f), new Vector2(trunkWidth, trunkHeight), "Stone", PixelSprites.PixelsPerUnit, _theme.Backdrop, -10);
                    for (int k = 0; k < 3; k++)
                    {
                        var leafPosition = new Vector2(trunkX + Random.Range(-1.6f, 1.6f), GroundTop + trunkHeight + Random.Range(-1.2f, 0.6f));
                        SpriteRenderer leaf = GroundArt.Place("TreeLeaf", parent, GroundArt.Disc, leafPosition, TreeLeafColor, -9);
                        float d = Random.Range(2.5f, 4.5f);
                        leaf.transform.localScale = new Vector3(d * 2f, d * 1.4f, 1f);
                    }
                    continue;
                }

                float pillarWidth = Random.Range(1f, 3f);
                float pillarHeight = Random.Range(3f, 10f);
                float centerX = x + Random.Range(1f, width - 1f);
                PixelSprites.CreateTiled("Backdrop", parent, new Vector2(centerX, GroundTop + pillarHeight * 0.5f), new Vector2(pillarWidth, pillarHeight), "Stone", PixelSprites.PixelsPerUnit, _theme.Backdrop, -10);
                // 기둥 밑에 조금 넓은 받침돌, 꼭대기에 머릿돌을 얹어 바닥에 그냥 꽂힌 판처럼 보이지 않게 한다.
                Color trim = Color.Lerp(_theme.Backdrop, _theme.FarWall, 0.45f);
                PixelSprites.CreateTiled("BackdropBase", parent, new Vector2(centerX, GroundTop + 0.25f), new Vector2(pillarWidth + 0.5f, 0.5f), "Stone", PixelSprites.PixelsPerUnit, trim, -9);
                PixelSprites.CreateTiled("BackdropHead", parent, new Vector2(centerX, GroundTop + pillarHeight - 0.125f), new Vector2(pillarWidth + 0.25f, 0.25f), "Stone", PixelSprites.PixelsPerUnit, trim, -9);
            }

            if (_theme.Gears)
            {
                // 멈춘 시계탑: 벽 너머에서 천천히 도는 큰 톱니바퀴.
                for (int i = 0; i < 2; i++)
                {
                    float centerX = x + Random.Range(2f, width - 2f);
                    var position = new Vector2(centerX, GroundTop + Random.Range(4f, 9f));
                    float spin = Random.Range(8f, 18f) * (Random.value < 0.5f ? -1f : 1f);
                    ClockArt.CreateBackgroundGear(parent, position, Random.Range(3f, 6f), BackgroundGearColor, spin);
                }
            }

            if (!_theme.LightShafts || !lightShafts) return;
            // 빛의 성소와 해의 요람: 높은 창에서 비스듬히 들어오는 희미한 빛줄기. 바닥까지 닿지 않는다.
            for (int i = 0; i < 2; i++)
            {
                float centerX = x + Random.Range(2f, width - 2f);
                SpriteRenderer shaft = PrototypeArt.CreateBox("LightShaft", parent, new Vector2(centerX, GroundTop + 12f), new Vector2(Random.Range(1.2f, 2.4f), 16f), _theme.ShaftColor.a > 0f ? _theme.ShaftColor : LightShaftColor, -15);
                shaft.transform.localRotation = Quaternion.Euler(0f, 0f, LightShaftTilt);
            }
        }
    }
}
