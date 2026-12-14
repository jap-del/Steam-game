using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 이야기 컷신의 연출과 대사. 대본 원본은 스토리 설정 문서의 "컷신 대화 대본"이고, 대사를 고칠 때는 여기를 바꾼다.
    ///
    /// 도입: 한낮의 마을(따로 지은 무대)에서 아이 뒤에 검은 얼룩이 생긴다. 아이가 걸으면 얼룩이 2초 늦게 따라오고,
    ///       손을 흔들면 2초 뒤에 얼룩이 일어서서 손을 흔든다. 노인이 다가와 말하고, 성채의 종이 울리고 빛의 병사들이 내려온다.
    ///       아이는 병사들을 뛰어넘어 성채로 달려가고, 그림자도 2초 늦게 같은 자리에서 뛰어넘는다. 끝나면 1-1이 시작된다.
    /// 보스 처치: 쓰러진 보스가 마지막 말을 하고 빛이 되어 사라진다. 아이 곁의 땅에서 그림자가 일어서고,
    ///       아이가 손바닥을 들면 2초 늦게 그림자가 손바닥을 맞댄다("늦은 손바닥"). 장면마다 그 보스만의 일이 하나씩 더 있다.
    /// 첫 거점: 그림자를 되찾은 사람(발밑에 그림자가 있다)이 다가와 고개를 숙이고, 그림자도 2초 늦게 고개를 숙인다.
    /// </summary>
    public sealed partial class PrototypeGame
    {
        private const string ChildName = "아이";
        private const string ElderName = "마을 노인";

        /// <summary>손바닥을 맞댈 때 아이와 그림자 사이의 거리. 손바닥을 든 그림에서 잰 값이다.</summary>
        private const float PalmDistance = 1.07f;
        /// <summary>맞댄 손바닥의 높이(발에서).</summary>
        private const float PalmHeight = 0.95f;

        /// <summary>보스가 쓰러진 장면에서 화면 끝과 가장 바깥 인물 사이에 남길 여백(쓰러진 몸의 절반 너비 포함).</summary>
        private const float FallenFrameMargin = 2f;
        /// <summary>쓰러진 보스를 데려가는 빛기둥의 굵기(유닛).</summary>
        private const float PillarWidth = 2.6f;
        /// <summary>도입 장면의 마을 무대가 놓이는 곳. 방과 겹치지 않게 아주 아래쪽이다.</summary>
        private static readonly Vector2 VillageOrigin = new Vector2(0f, -400f);
        /// <summary>꺼지지 않는 한낮의 하늘.</summary>
        private static readonly Color NoonSky = new Color(0.68f, 0.82f, 0.94f, 1f);
        private static readonly Color ShadowBlotColor = new Color(0.12f, 0.05f, 0.22f, 1f);
        private static readonly Color FolkBlotColor = new Color(0.1f, 0.06f, 0.14f, 1f);
        private static readonly Color ShadowGlow = new Color(0.72f, 0.5f, 1f, 0.85f);
        /// <summary>빛의 병사가 두르는 빛.</summary>
        private static readonly Color SoldierGlow = new Color(1f, 0.92f, 0.6f, 0.38f);

        /// <summary>마을 사람 그림. 옷과 머리(두건, 밀짚모자, 올림머리, 후드)가 다르다.</summary>
        private static readonly string[] FolkSheets = { "Villager", "Villager2", "Villager3", "Villager4" };

        /// <summary>컷신의 아이와 그림자. 컷신 동안만 있다.</summary>
        private CutsceneActor _child;
        private CutsceneActor _shadow;
        /// <summary>2스테이지부터 거점에 모여 있는 사람들. 그림자를 되찾아 발밑에 그림자가 있다.</summary>
        private readonly List<CutsceneActor> _hubFolk = new List<CutsceneActor>();

        /// <summary>장면 이름에 맞는 대본. 없는 장면이면 null.</summary>
        private IEnumerator SceneScript(string id)
        {
            // 방 안의 장면은 플레이어가 서 있던 자리에서 시작한다.
            if (id != Story.Intro && _player == null) return null;
            switch (id)
            {
                case Story.Intro: return IntroScene();
                case Story.FirstHub: return FirstHubScene();
                case Story.AnchorHub: return AnchorHubScene();
                case "1-3": return GatekeeperScene();
                case "1-6": return GuardianScene();
                case "2-3": return TwinsScene();
                case "2-6": return LightLordScene();
                case Story.ClockKnight: return ClockKnightScene();
                case "3-6": return ClockMasterScene();
                case "4-3": return HunterScene();
                case "4-6": return GiantScene();
                case "5-3": return HungryScene();
                case "5-6": return NightScene();
                case "6-3": return FirstChildScene();
                case "6-6": return LightSelfScene();
                default: return null;
            }
        }

        /// <summary>그림자가 짙은 정도. 그림자 조각을 되찾을수록 짙어진다.</summary>
        private float ShadowAlphaNow()
        {
            if (_stage <= 1) return 0.72f;
            return _stage == 2 ? 0.86f : 0.95f;
        }

        // ---- 도입: 한낮의 마을 ----

        private IEnumerator IntroScene()
        {
            // 건너뛰어도 1-1은 만들어진다. 마을에서 보낸 시간은 판의 시간에 넣지 않는다.
            _sceneOnEnd = () =>
            {
                _runStartTime = Time.time;
                BuildRoom(Stats.MaxHealth);
            };

            Transform set = _sceneRoot.transform;
            Vector2 o = VillageOrigin;
            BuildVillage(set, o);
            if (_camera != null) _camera.backgroundColor = NoonSky;
            if (_follow != null)
            {
                _follow.MinX = -100000f;
                _follow.MaxX = 100000f;
            }

            _child = CutsceneActor.Create("Child", set, "Player", o + new Vector2(13f, 0f), 1, 10);
            _shadow = MakeShadow(set, o + new Vector2(11.8f, 0f), 1, 0.72f);
            CutsceneActor elder = CutsceneActor.Create("Elder", set, "Elder", o + new Vector2(8.2f, 0f), 1, 8);
            CutsceneActor neighbor = CutsceneActor.Create("Villager", set, "Villager3", o + new Vector2(4.6f, 0f), 1, 7);
            CutsceneActor passerby = CutsceneActor.Create("Villager", set, "Villager2", o + new Vector2(18.4f, 0f), -1, 7);

            _sceneFade = 1f;
            SnapFocus(o + new Vector2(12f, 0f), 0.82f);
            MusicPlayer.Play(MusicTrack.Hub);
            yield return FadeTo(0f, 1.4f);
            yield return Narrate("한낮의 마을. 해는 늘 머리 위에 떠 있고, 이 마을의 누구에게도 그림자가 없다.");

            // 아이 뒤에 검은 얼룩이 번진다.
            Focus(o + new Vector2(12.6f, 0f), 0.6f);
            Sfx.Play(Sound.Rise, 0.5f);
            yield return Tween(1.2f, t => _shadow.SetBlotAlpha(t * 0.85f));
            yield return Wait(0.5f);
            _child.Face(-1);
            _child.Play("look");
            yield return Wait(0.9f);
            yield return Say(ChildName, "...이게 뭐야?");

            // 아이가 몇 걸음 떨어지면, 얼룩이 2초 늦게 따라온다.
            _shadow.Echo(_child, EchoMode.Follow, EchoDelay);
            _child.WalkTo(o.x + 15f, 1.3f);
            yield return WaitWhile(() => _child.Moving);
            _child.Face(-1);
            _child.Play("look");
            yield return Wait(2.4f);

            // 손을 흔들면, 2초 뒤에 얼룩이 일어서서 손을 흔든다.
            _child.Play("idle");
            yield return Wait(0.4f);
            _shadow.Echo(_child, EchoMode.Mirror, EchoDelay);
            _child.Play("wave");
            yield return Wait(EchoDelay);
            yield return RiseUp(_shadow, 0.55f);
            yield return Wait(0.9f);
            _child.Play("idle");
            yield return Wait(1.6f);

            // 노인이 다가온다.
            Focus(o + new Vector2(13.2f, 0f), 0.62f);
            elder.WalkTo(_shadow.Feet.x - 1.5f, 1.1f);
            yield return WaitWhile(() => elder.Moving);
            yield return SayBy(elder, ElderName, "그림자... 십 년이 넘도록 못 본 것이로구나.");

            // 성채의 종이 울리고, 빛의 병사들이 내려온다. 마을 사람들은 집으로 숨는다.
            _child.Face(1);
            Focus(o + new Vector2(23.5f, 0.5f), 0.92f, 2f);
            RingBell(o + new Vector2(28.8f, 4.25f));
            CutsceneActor first = MakeSoldier(set, o + new Vector2(33.5f, 0f));
            CutsceneActor second = MakeSoldier(set, o + new Vector2(35.2f, 0f));
            first.WalkTo(o.x + 22.4f, 2.2f);
            second.WalkTo(o.x + 23.9f, 2.2f);
            neighbor.WalkTo(o.x + 2.6f, 1.8f);
            passerby.WalkTo(o.x + 2.6f, 2.2f);
            Alongside(FadeOutAtDoor(neighbor, o.x + 2.6f));
            Alongside(FadeOutAtDoor(passerby, o.x + 2.6f));
            yield return Wait(1.3f);
            RingBell(o + new Vector2(28.8f, 4.25f));
            yield return Narrate("성채의 종이 울린다. 빛의 병사들이 마을로 내려온다.");
            yield return WaitWhile(() => first.Moving || second.Moving);

            Focus(o + new Vector2(14.5f, 0f), 0.66f);
            elder.Face(1);
            elder.Play("point");
            yield return Say(ElderName, "놈들이 그걸 가지러 오는 게다. 빼앗긴 그림자는 모두 저 성채에 갇혀 있지.");
            yield return Say(ElderName, "뛰어라!");
            elder.Play("idle");

            // 아이는 병사들을 뛰어넘어 성채로 달린다. 그림자도 2초 늦게, 같은 자리에서 뛰어넘는다.
            _shadow.Echo(_child, EchoMode.Follow, EchoDelay, 1.2f);
            Focus(o + new Vector2(21.5f, 0f), 0.84f, 2.5f);
            _child.WalkTo(o.x + 20.4f, 5.2f, "run", "run");
            yield return WaitWhile(() => _child.Moving);
            Sfx.Play(Sound.Jump);
            _child.HopTo(o + new Vector2(25f, 0f), 1.8f, 0.62f, "run");
            yield return WaitWhile(() => _child.Moving);
            first.Face(1);
            second.Face(1);
            _child.WalkTo(o.x + 38f, 5.2f, "run", "run");
            yield return Wait(2.6f);
            yield return FadeTo(1f, 0.9f);
            yield return Narrate("아이는 그림자와 함께, 병사들이 내려온 길을 거슬러 무너진 성채로 향한다.");
        }

        /// <summary>한낮의 마을 무대: 하늘, 해, 먼 성채, 흙집들, 땅.</summary>
        private static void BuildVillage(Transform parent, Vector2 o)
        {
            // 지평선 가까이 희뿌연 한낮의 빛
            PrototypeArt.CreateBox("Haze", parent, o + new Vector2(20f, 3.5f), new Vector2(90f, 7f), new Color(0.95f, 0.97f, 1f, 0.45f), -30);
            PrototypeArt.CreateBox("Ridge", parent, o + new Vector2(20f, 0.6f), new Vector2(90f, 1.2f), new Color(0.8f, 0.83f, 0.72f, 1f), -24);
            Prop(parent, "Sun", o + new Vector2(13.6f, 3f), 1f, Color.white, -28, false);
            Prop(parent, "Castle", o + new Vector2(29f, 0f), 1f, new Color(0.98f, 0.99f, 1f, 1f), -22, false);
            Prop(parent, "House", o + new Vector2(3.5f, 0f), 2f, Color.white, -6, false);
            Prop(parent, "HouseTall", o + new Vector2(9f, 0f), 2f, Color.white, -7, false);
            Prop(parent, "House", o + new Vector2(18.5f, 0f), 2f, new Color(0.97f, 0.94f, 0.9f, 1f), -6, true);

            PixelSprites.CreateTiled("Ground", parent, o + new Vector2(20f, -4f), new Vector2(90f, 8f), "Stone", PixelSprites.PixelsPerUnit, new Color(0.86f, 0.74f, 0.56f, 1f), 0);
            PixelSprites.CreateTiled("Cap", parent, o + new Vector2(20f, -0.125f), new Vector2(90f, 0.25f), "Cap", PixelSprites.PixelsPerUnit, new Color(0.8f, 0.76f, 0.44f, 1f), 1);
        }

        /// <summary>정지 그림 하나를 발이 feet에 오게 세운다. scale배로 키운다.</summary>
        private static SpriteRenderer Prop(Transform parent, string name, Vector2 feet, float scale, Color color, int sortingOrder, bool flip)
        {
            ArtSheet art = ArtLibrary.Get(name);
            Vector2 size = art != null
                ? new Vector2(art.Info.Width / ArtLibrary.PixelsPerUnit * scale, art.Info.Height / ArtLibrary.PixelsPerUnit * scale)
                : new Vector2(2f * scale, 2f * scale);
            SpriteRenderer renderer = PrototypeArt.CreateBox(name, parent, feet + new Vector2(0f, size.y * 0.5f), size, color, sortingOrder);
            PixelSprites.Dress(renderer, name, size);
            if (flip) PixelSprites.Face(renderer, -1);
            return renderer;
        }

        private static CutsceneActor MakeSoldier(Transform parent, Vector2 feet)
        {
            CutsceneActor soldier = CutsceneActor.Create("LightSoldier", parent, "Shield", feet, -1, 8);
            soldier.SetFlash(SoldierGlow);
            return soldier;
        }

        /// <summary>성채의 종이 한 번 울린다. 화면이 울리고 종에서 빛의 고리가 퍼진다.</summary>
        private void RingBell(Vector2 bell)
        {
            Sfx.Play(Sound.Bell);
            Feel.Shake(0.22f, 0.9f);
            if (_sceneRoot == null) return;
            BlastRing.Spawn(_sceneRoot.transform, bell, 1.6f, new Color(1f, 0.95f, 0.7f, 0.5f), true);
            BlastRing.Spawn(_sceneRoot.transform, bell, 3.2f, new Color(1f, 0.95f, 0.7f, 0.25f), true);
        }

        /// <summary>문 앞에 다다르면 집 안으로 들어가듯 흐려진다.</summary>
        private static IEnumerator FadeOutAtDoor(CutsceneActor who, float doorX)
        {
            yield return WaitWhile(() => who != null && who.Moving);
            if (who == null) yield break;
            yield return Tween(0.4f, t => who.SetAlpha(1f - t));
        }

        // ---- 첫 거점: 그림자를 되찾은 사람들 ----

        /// <summary>2스테이지부터 거점에 사람들을 세운다. 그림자를 되찾아 발밑에 그림자가 있다.</summary>
        private void BuildHubFolk(Transform parent)
        {
            if (_layout == null || _layout.Type != RoomType.Hub || _stage < 2) return;

            float ground = _layout.PlayerSpawn.y;
            float[] xs = { 7.2f, 9.1f, 21.5f };
            int[] facings = { -1, -1, 1 };
            for (int i = 0; i < xs.Length; i++)
            {
                // 사람마다 옷과 머리가 다르다. 스테이지마다 서 있는 사람도 조금씩 바뀐다.
                string sheet = FolkSheets[(i + _stage) % FolkSheets.Length];
                CutsceneActor person = CutsceneActor.Create("Villager", parent, sheet, new Vector2(xs[i], ground), facings[i], 7);
                person.AddBlot(new Vector2(1.2f, 0.28f), FolkBlotColor);
                person.SetBlotAlpha(0.6f);
                _hubFolk.Add(person);
            }
        }

        private IEnumerator FirstHubScene()
        {
            if (_player == null) yield break;
            SetUpChildInRoom();
            CutsceneActor person = _hubFolk.Count > 0 ? _hubFolk[0] : null;
            if (person == null) yield break;

            int toward = person.Feet.x >= _child.Feet.x ? 1 : -1;
            _child.Face(toward);
            Focus(new Vector2(_child.Feet.x + toward * 1.6f, _child.Feet.y), 0.66f);
            yield return Wait(0.5f);
            yield return RaiseShadow(-toward, false);

            float home = person.Feet.x;
            person.WalkTo(_child.Feet.x + toward * 1.5f, 1.4f);
            yield return WaitWhile(() => person.Moving);
            _child.Face(toward);
            yield return SayBy(person, "되찾은 사람", "내 그림자가 돌아왔어. 고맙다, 꼬마야. 그리고 너도.");

            // 사람이 그림자에게 고개를 숙이면, 그림자도 2초 늦게 고개를 숙인다.
            person.Restart("bow");
            yield return Wait(1.2f);
            person.Play("idle");
            yield return Wait(EchoDelay - 1.2f);
            _shadow.StopEcho();
            _shadow.Restart("bow");
            yield return Wait(1.3f);
            _shadow.Play("idle");
            yield return Wait(0.4f);

            person.WalkTo(home, 1.4f);
            yield return SinkShadow();
        }

        // ---- 보스 처치 ----

        /// <summary>1-3 성채의 문지기.</summary>
        private IEnumerator GatekeeperScene()
        {
            yield return OpenBossScene();
            yield return Say("성채의 문지기", "...내 그림자는... 어디에...");
            yield return DissolveFallen(new Color(1f, 0.85f, 0.95f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch("...늦었어.");
            yield return SinkShadow();
        }

        /// <summary>1-6 봉인의 수호자. 봉인이 깨지고 갇혀 있던 그림자 조각들이 흩어진다. 몇 조각은 아이의 그림자에 스며든다.</summary>
        private IEnumerator GuardianScene()
        {
            yield return OpenBossScene();
            yield return Say("봉인의 수호자", "또 해의 아이가 왔구나.");
            yield return Say(ChildName, "해의 아이? 그게 무슨...");
            yield return Say("봉인의 수호자", "이번엔... 내려놓거라.");
            yield return RaiseShadow(-_child.Facing, true);

            // 봉인이 깨진다.
            Vector2 seal = FallenCenter() + Vector2.up * 1.2f;
            Sfx.Play(Sound.Shatter);
            Sfx.Play(Sound.BossSlam, 0.5f);
            Feel.Shake(0.4f, 0.8f);
            Feel.Flash(new Color(0.8f, 0.7f, 1f, 1f), 0.4f, 0.7f);
            BlastRing.Spawn(_sceneRoot.transform, seal, 3f, new Color(0.6f, 0.4f, 1f, 0.5f), true);
            Focus(Vector2.Lerp(_child.Feet, seal, 0.5f) + Vector2.up * 1.6f, 0.86f);
            for (int i = 0; i < 46; i++)
            {
                Vector2 velocity = new Vector2(Random.Range(-3f, 3f), Random.Range(4f, 9f));
                CutsceneMote.Spawn(_sceneRoot.transform, seal + Random.insideUnitCircle * 0.6f, velocity, Random.Range(0.08f, 0.18f),
                    new Color(0.3f, 0.12f, 0.5f, 1f), Random.Range(1.2f, 2.2f), 12);
            }
            for (int i = 0; i < 8; i++)
            {
                Vector2 velocity = new Vector2(Random.Range(-2f, 2f), Random.Range(3f, 6f));
                CutsceneMote.Spawn(_sceneRoot.transform, seal + Random.insideUnitCircle * 0.5f, velocity, 0.16f,
                    new Color(0.55f, 0.3f, 0.9f, 1f), 2.4f, 12, 0f, _shadow.transform, Vector2.up * 0.8f);
            }
            Alongside(DissolveFallen(new Color(0.6f, 0.4f, 1f, 1f)));
            yield return Wait(1.6f);

            // 스며든 조각만큼 그림자가 조금 짙어진다.
            float from = _shadow.Alpha;
            _shadow.SetFlash(ShadowGlow);
            Sfx.Play(Sound.Swap, 0.6f);
            yield return Tween(0.8f, t =>
            {
                _shadow.SetAlpha(Mathf.Lerp(from, 0.86f, t));
                _shadow.SetFlash(Ui.Alpha(ShadowGlow, 0.85f * (1f - t)));
            });
            Focus(Vector2.Lerp(_child.Feet, _shadow.Feet, 0.5f), 0.66f);
            yield return Wait(0.4f);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>2-3 쌍둥이 수문장.</summary>
        private IEnumerator TwinsScene()
        {
            yield return OpenBossScene();
            yield return Say("달의 수문장", "드디어... 그림자를 봤구나.");
            yield return Say("해의 수문장", "누이를 묶은 건 내가 아니다. 군주다.");
            yield return Say("달의 수문장", "가거라. 해가 지는 걸, 나도 다시 보고 싶구나.");
            yield return DissolveFallen(new Color(1f, 0.85f, 0.5f, 1f), new Color(0.7f, 0.72f, 1f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>2-6 백광의 군주. 군주가 쓰러져도 해는 지지 않는다. 그림자가 멈춘 시계탑 쪽을 가리킨다.</summary>
        private IEnumerator LightLordScene()
        {
            yield return OpenBossScene();
            yield return Say("백광의 군주", "해는 지지 않는다. 내가 아니라, 네가 빛나는 한.");
            Feel.Flash(new Color(1f, 0.95f, 0.8f, 1f), 0.5f, 1f);
            yield return DissolveFallen(new Color(1f, 0.95f, 0.75f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);

            // 아이가 하늘을 올려다본다. 해는 그대로다.
            _child.Play("lookup");
            Focus(_child.Feet + Vector2.up * 2.2f, 0.8f, 2f);
            yield return Wait(1f);
            yield return Say(ChildName, "왜... 왜 안 져?");
            yield return Wait(1.2f);

            // 그림자가 문 쪽, 멀리 멈춘 시계탑을 가리킨다.
            int way = _door != null && _door.transform.position.x < _shadow.Feet.x ? -1 : 1;
            _shadow.StopEcho();
            _shadow.Face(way);
            _shadow.Play("point");
            Focus(_shadow.Feet + new Vector2(way * 2.5f, 1.2f), 0.74f, 2f);
            yield return Wait(0.8f);
            yield return Narrate("그림자가 가리킨 쪽, 멀리 멈춘 시계탑이 서 있다.");
            _child.Face(way);
            _child.Play("idle");
            yield return Wait(0.5f);
            yield return SinkShadow();
        }

        /// <summary>3-3 태엽 기사. 가슴의 태엽 열쇠가 튕겨 나와 바닥에 꽂히고, 그림자에 닿아 검게 물든다. 아이가 열쇠를 품에 넣는다(4스테이지 마을에서 닻이 된다).</summary>
        private IEnumerator ClockKnightScene()
        {
            yield return OpenBossScene();
            yield return Say("태엽 기사", "태엽이... 풀린다... 드디어 쉬는군.");

            // 열쇠가 기사의 가슴에서 튕겨 나와 아이 뒤의 바닥에 꽂힌다.
            int side = -_child.Facing;
            Vector2 spot = ShadowSpot(side);
            Vector2 keyFeet = spot + new Vector2((spot.x >= _child.Feet.x ? 1f : -1f) * 0.42f, 0f);
            Vector2 chest = FallenCenter() + Vector2.up * 1.2f;
            SpriteRenderer key = Prop(_sceneRoot.transform, "WindKey", chest, 1f, Color.white, 9, false);
            Alongside(DissolveFallen(new Color(0.65f, 0.85f, 1f, 1f)));
            Sfx.Play(Sound.Cage, 0.5f);
            Vector2 keySize = new Vector2(0.75f, 1.125f);
            yield return Tween(0.9f, t =>
            {
                Vector2 p = Vector2.Lerp(chest, keyFeet, t);
                p.y += 2.6f * 4f * t * (1f - t);
                key.transform.position = new Vector3(p.x, p.y + keySize.y * 0.5f, 0f);
                key.transform.rotation = Quaternion.Euler(0f, 0f, (1f - t) * 720f);
            });
            key.transform.rotation = Quaternion.identity;
            Sfx.Play(Sound.Block);
            Feel.Shake(0.15f, 0.25f);
            for (int i = 0; i < 6; i++)
            {
                CutsceneMote.Spawn(_sceneRoot.transform, keyFeet, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(0.6f, 1.8f)), 0.08f,
                    new Color(0.85f, 0.8f, 0.7f, 1f), 0.5f, 12, -6f);
            }
            yield return Wait(0.5f);

            // 그림자가 열쇠 곁에서 일어서고, 열쇠가 검게 물든다.
            yield return RaiseShadowAt(spot, true);
            Sfx.Play(Sound.Anchor);
            BlastRing.Spawn(_sceneRoot.transform, keyFeet + Vector2.up * 0.5f, 0.9f, ShadowGlow, true);
            yield return Tween(0.8f, t => key.color = Color.Lerp(Color.white, AnchorColor, t));
            yield return Say(ChildName, "이 열쇠... 너한테 닿으니까 까매졌어. 가져가도 돼?");

            // 2초 뒤, 그림자가 고개를 끄덕인다.
            yield return Wait(EchoDelay - 0.6f);
            _shadow.StopEcho();
            _shadow.Restart("nod");
            yield return Wait(1f);
            _shadow.Echo(_child, EchoMode.Mirror, EchoDelay);
            // 아이가 열쇠를 뽑아 품에 넣는다.
            _child.FaceTowards(keyFeet.x);
            _child.Restart("bow");
            yield return Wait(0.5f);
            Sfx.Play(Sound.Chime, 0.6f);
            Vector2 keyFrom = key.transform.position;
            Vector2 keyTo = _child.Feet + Vector2.up * 0.8f;
            yield return Tween(0.45f, t =>
            {
                key.transform.position = Vector3.Lerp(keyFrom, keyTo, t * t);
                key.transform.localScale = Vector3.one * (1f - t * 0.7f);
                key.color = Ui.Alpha(AnchorColor, 1f - t * t);
            });
            key.enabled = false;
            _child.Play("idle");
            yield return PalmTouch(null);
            yield return Narrate("검게 물든 태엽 열쇠를 얻었다. 시계탑 너머의 마을에 꽂으면 그림자 닻이 될 것이다.");
            yield return SinkShadow();
        }

        /// <summary>
        /// 4스테이지 마을. 3-3에서 얻은 검게 물든 태엽 열쇠를 아이가 마을 입구에 꽂는다. 그림자 닻이 된다.
        /// 마을 사람들이 지켜보고, 그림자가 일어나 2초 늦게 고개를 끄덕인다.
        /// </summary>
        private IEnumerator AnchorHubScene()
        {
            if (_player == null || _anchor == null) yield break;
            SetUpChildInRoom();
            if (_spotlight == null) _spotlight = CinematicSpotlight.Begin(_camera, SpotlightColor, SpotlightStrength * 0.75f);
            _sceneTitle = StageBuilder.AreaNameFor(_stage) + "|그림자 닻";
            Vector2 keyFeet = _anchorFeet;
            SpriteRenderer anchor = _anchor;
            Color anchorColor = anchor.color;
            anchor.color = Ui.Alpha(anchorColor, 0f);
            _child.FaceTowards(keyFeet.x);
            Focus(Vector2.Lerp(_child.Feet, keyFeet, 0.5f) + Vector2.up * 0.6f, 0.62f);
            yield return Wait(0.6f);

            // 아이가 몸을 숙여 열쇠를 땅에 꽂는다.
            _child.WalkTo(keyFeet.x - Mathf.Sign(keyFeet.x - _child.Feet.x) * 0.75f, 1.6f);
            yield return WaitWhile(() => _child.Moving);
            _child.FaceTowards(keyFeet.x);
            _child.Restart("bow");
            yield return Wait(0.35f);
            Vector3 low = new Vector3(keyFeet.x, keyFeet.y + AnchorSize.y * 0.5f, 0f);
            Vector3 high = low + Vector3.up * 0.6f;
            yield return Tween(0.35f, t =>
            {
                anchor.transform.position = Vector3.Lerp(high, low, t * t);
                anchor.color = Ui.Alpha(anchorColor, Mathf.Clamp01(t * 2f));
            });
            Sfx.Play(Sound.Block);
            Feel.Shake(0.12f, 0.2f);
            for (int i = 0; i < 8; i++)
            {
                CutsceneMote.Spawn(_sceneRoot.transform, keyFeet, new Vector2(Random.Range(-1.4f, 1.4f), Random.Range(0.5f, 1.6f)), 0.07f,
                    StageBuilder.LampColor, 0.5f, 12, -6f);
            }
            yield return Wait(0.4f);

            // 열쇠에서 보랏빛이 퍼진다. 그림자 닻이 내려졌다.
            Sfx.Play(Sound.Anchor);
            Feel.Flash(new Color(0.6f, 0.4f, 1f, 1f), 0.3f, 0.5f);
            BlastRing.Spawn(_sceneRoot.transform, keyFeet + Vector2.up * 0.5f, 2.2f, ShadowGlow, true);
            for (int i = 0; i < 18; i++)
            {
                float angle = i / 18f * Mathf.PI * 2f;
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle)) + 0.4f) * Random.Range(1f, 2.2f);
                CutsceneMote.Spawn(_sceneRoot.transform, keyFeet + Vector2.up * 0.5f, velocity, 0.08f, new Color(0.75f, 0.55f, 1f, 1f), Random.Range(0.8f, 1.4f), 12);
            }
            _child.Play("idle");
            yield return Wait(0.6f);
            for (int i = 0; i < _hubFolk.Count; i++)
            {
                if (_hubFolk[i] != null) _hubFolk[i].FaceTowards(keyFeet.x);
            }

            yield return RaiseShadow(-Mathf.RoundToInt(Mathf.Sign(keyFeet.x - _child.Feet.x)), true);
            yield return Say(ChildName, "여기라면... 쓰러져도 다시 일어날 수 있어.");
            yield return Wait(EchoDelay - 1f);
            _shadow.StopEcho();
            _shadow.Restart("nod");
            yield return Wait(1f);
            _shadow.Echo(_child, EchoMode.Mirror, EchoDelay);
            yield return Narrate("그림자 닻을 내렸다. 이제 어디에서 쓰러져도 처음이 아니라 이 마을에서 다시 시작한다.");
            yield return SinkShadow();
            anchor.color = anchorColor;
        }

        /// <summary>3-6 시계탑의 주인. 십여 년 만에 종이 울리고, 해가 아주 조금 움직이고, 그림자가 아주 조금 길어진다.</summary>
        private IEnumerator ClockMasterScene()
        {
            yield return OpenBossScene();
            yield return Say("시계탑의 주인", "시계가 돌면 너도 자란다. 네 안의 해도 꺼져 간다. 그래도 가겠느냐.");
            _child.Restart("nod");
            yield return Wait(0.6f);
            yield return Say(ChildName, "...응.");
            yield return DissolveFallen(new Color(1f, 0.75f, 0.4f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);

            // 덜컥. 종이 울린다.
            Focus(Vector2.Lerp(_child.Feet, _shadow.Feet, 0.5f) + Vector2.up * 1.5f, 0.8f, 2f);
            for (int i = 0; i < 3; i++)
            {
                RingBell(_child.Feet + Vector2.up * 6f);
                if (i == 0) Feel.Flash(new Color(1f, 0.72f, 0.38f, 1f), 0.35f, 1.4f);
                yield return Wait(1.1f);
            }
            yield return Narrate("덜컥. 십여 년 만에 시계탑의 종이 울린다.");

            // 그림자가 아주 조금 길어진다.
            Alongside(Tween(2f, t => _shadow.SetRise(1f + 0.12f * t)));
            yield return Narrate("해가 아주 조금 움직이고, 아이의 그림자가 아주 조금 길어진다.");
            yield return Wait(0.6f);
            yield return SinkShadow();
        }

        // ---- 4~6스테이지 보스 처치 ----

        /// <summary>4-3 노을 사냥꾼. 대본이 따로 없는 보스라 한마디와 늦은 손바닥만 있다.</summary>
        private IEnumerator HunterScene()
        {
            yield return OpenBossScene();
            yield return Say("노을 사냥꾼", "해가... 진다...");
            yield return DissolveFallen(new Color(1f, 0.6f, 0.4f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>4-6 해를 붙드는 거인. 해가 지평선으로 미끄러지고, 아이의 그림자가 처음으로 길게 늘어진다.</summary>
        private IEnumerator GiantScene()
        {
            yield return OpenBossScene();
            yield return Say("해를 붙드는 거인", "무겁구나... 해라는 건.");
            Alongside(DissolveFallen(new Color(1f, 0.55f, 0.25f, 1f)));

            // 방 뒤의 지는 해가 지평선 아래로 미끄러지고, 하늘이 처음으로 붉어진다.
            GameObject sunObject = GameObject.Find("SettingSun");
            Transform sun = sunObject != null ? sunObject.transform : null;
            SpriteRenderer sunRenderer = sunObject != null ? sunObject.GetComponent<SpriteRenderer>() : null;
            Vector3 sunFrom = sun != null ? sun.position : Vector3.zero;
            Color sunColor = sunRenderer != null ? sunRenderer.color : Color.clear;
            Focus(_child.Feet + Vector2.up * 2.5f, 0.85f, 2f);
            Sfx.Play(Sound.Rise, 0.5f);
            Feel.Flash(new Color(1f, 0.4f, 0.2f, 1f), 0.3f, 2.4f);
            yield return Tween(2.4f, t =>
            {
                if (sun != null) sun.position = sunFrom + Vector3.down * 5f * t * t;
                if (sunRenderer != null) sunRenderer.color = Color.Lerp(sunColor, new Color(1f, 0.3f, 0.15f, 0.45f), t);
            });
            if (_camera != null) _camera.backgroundColor = new Color(0.22f, 0.07f, 0.06f, 1f);
            _child.Play("lookup");
            yield return Say(ChildName, "하늘이... 불타는 것 같아.");

            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();

            // 누운 그림자가 해 반대쪽으로 협곡 끝까지 길게 늘어진다.
            float sunX = sun != null ? sunFrom.x : _child.Feet.x + 10f;
            int away = _child.Feet.x >= sunX ? 1 : -1;
            Vector2 root = _child.Feet;
            SpriteRenderer stretch = PrototypeArt.CreateBox("LongShadow", _sceneRoot.transform, root, new Vector2(0.6f, 0.28f), ShadowBlotColor, 9);
            PixelSprites.Dress(stretch, "Blot", new Vector2(0.6f, 0.28f));
            const float stretchLength = 9f;
            Focus(root + new Vector2(away * stretchLength * 0.5f, 1.2f), 0.95f, 2f);
            yield return Tween(1.6f, t =>
            {
                float length = Mathf.Lerp(0.6f, stretchLength, 1f - (1f - t) * (1f - t));
                stretch.transform.position = new Vector3(root.x + away * length * 0.5f, root.y + 0.04f, 0f);
                stretch.transform.localScale = new Vector3(length, 0.28f, 1f);
                stretch.color = Ui.Alpha(ShadowBlotColor, 0.85f);
            });
            yield return Narrate("아이의 그림자가 협곡 끝까지 길게 늘어진다.");

            // 아이가 웃으며 그림자 끝을 밟으려 뛰어간다.
            _child.Play("joy");
            yield return Wait(0.6f);
            _child.WalkTo(root.x + away * (stretchLength - 1f), 6f, "run");
            yield return Wait(1.4f);
            yield return Tween(0.6f, t => stretch.color = Ui.Alpha(ShadowBlotColor, 0.85f * (1f - t)));
        }

        /// <summary>5-3 굶주린 그림자. 빼앗겼던 그림자가 아이 발밑으로 돌아오고, 아이가 그 그림자에 손을 얹는다.</summary>
        private IEnumerator HungryScene()
        {
            yield return OpenBossScene();
            yield return Say("굶주린 그림자", "나에게도... 주인이 있었는데...");
            Vector2 from = FallenCenter() + Vector2.up * 0.8f;
            yield return DissolveFallen(new Color(0.45f, 0.3f, 0.7f, 1f));

            // 흩어진 어둠 가운데 아이의 그림자 몫이 아이 발밑으로 돌아온다.
            for (int i = 0; i < 10; i++)
            {
                Vector2 velocity = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(1.5f, 3.5f));
                CutsceneMote.Spawn(_sceneRoot.transform, from + Random.insideUnitCircle * 0.5f, velocity, 0.14f,
                    new Color(0.55f, 0.3f, 0.9f, 1f), 1.6f, 12, 0f, _child.transform, Vector2.zero);
            }
            Sfx.Play(Sound.Swap, 0.6f);
            yield return Wait(1.6f);

            // 아이가 몸을 숙여 바닥의 그림자에 손을 얹는다.
            Focus(_child.Feet + Vector2.up * 0.8f, 0.6f, 2.5f);
            _child.Restart("bow");
            yield return Wait(0.8f);
            yield return Say(ChildName, "어디 가지 마.");
            _child.Play("idle");
            yield return Wait(0.3f);
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>5-6 끝나지 않는 밤. 아이의 몸에서 빛이 새어 나오고, 밤이 걷히지만 해는 뜨지 않는다.</summary>
        private IEnumerator NightScene()
        {
            // 쓰러진 밤이 남긴 어둠. 장면 끝에 걷힌다.
            SpriteRenderer dark = PrototypeArt.CreateBox("NightVeil", _sceneRoot.transform,
                _player != null ? _player.Position : Vector2.zero, new Vector2(120f, 60f), new Color(0.01f, 0.01f, 0.05f, 0.7f), 3);
            yield return OpenBossScene();
            yield return Say("끝나지 않는 밤", "너는 왜... 빛나는 거지...");

            // 아이의 몸에서 희미한 빛이 새어 나온다. 아이가 자기 손을 내려다본다.
            Focus(_child.Feet + Vector2.up * 1f, 0.62f, 2.5f);
            _child.Play("look");
            Sfx.Play(Sound.Chime, 0.5f);
            yield return Tween(1.2f, t => _child.SetFlash(new Color(1f, 0.9f, 0.6f, 0.5f * t)));
            for (int i = 0; i < 10; i++)
            {
                Vector2 velocity = new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(0.6f, 1.4f));
                CutsceneMote.Spawn(_sceneRoot.transform, _child.Feet + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(0.3f, 1.5f)),
                    velocity, 0.06f, new Color(1f, 0.92f, 0.65f, 1f), Random.Range(0.8f, 1.4f), 12);
            }
            yield return Wait(1f);

            // 밤이 걷힌다.
            Alongside(DissolveFallen(new Color(0.4f, 0.5f, 1f, 1f)));
            Color veil = dark.color;
            yield return Tween(2f, t =>
            {
                dark.color = Ui.Alpha(veil, veil.a * (1f - t));
                _child.SetFlash(new Color(1f, 0.9f, 0.6f, 0.5f * (1f - t)));
            });
            yield return Narrate("밤이 걷힌다. 그러나 해는 뜨지 않는다. 먼 곳에서 무언가가 아이를 부른다.");
            _child.Play("idle");
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>6-3 첫 번째 해의 아이. 천 년 전 빛을 내려놓지 못한 아이와, 그 아이를 기다린 그림자의 이야기.</summary>
        private IEnumerator FirstChildScene()
        {
            yield return OpenBossScene();
            yield return Say("첫 번째 해의 아이", "나에게도 그림자가 있었어. 끝까지 같이 가 줬지.");
            yield return Say("첫 번째 해의 아이", "근데 난 빛을 놓지 못했어. 그래서 내 그림자는 천 년 동안 봉인 앞에서 날 기다렸어. 쉬지도, 잠들지도 못하고.");
            yield return Narrate("아이는 성채에서 쓰러뜨린 봉인의 수호자를 떠올린다.");
            yield return Say("첫 번째 해의 아이", "너는... 내려놓을 수 있겠니?");
            yield return DissolveFallen(new Color(1f, 0.92f, 0.65f, 1f));
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        /// <summary>
        /// 6-6 빛의 나. 쓰러진 자리에서 빛이 아이 모습으로 다시 서서, 말없이 손을 내민다.
        /// 아이가 그 손을 잡고 해의 조각을 요람에 돌려놓는다. 그 뒤의 엔딩 연출은 아직 없다.
        /// </summary>
        private IEnumerator LightSelfScene()
        {
            yield return OpenBossScene();
            Vector2 spot = FallenCenter();
            yield return DissolveFallen(new Color(1f, 1f, 0.85f, 1f));

            // 빛이 다시 아이 모습으로 선다. 아이 쪽으로 한 걸음 거리까지 다가와 말없이 손을 내민다.
            int toward = _child.Feet.x >= spot.x ? 1 : -1;
            var standAt = new Vector2(_child.Feet.x - toward * PalmDistance * 1.4f, _child.Feet.y);
            if (Mathf.Abs(spot.x - _child.Feet.x) < PalmDistance * 1.4f) standAt = spot;
            CutsceneActor light = CutsceneActor.Create("LightSelf", _sceneRoot.transform, "Player", spot, toward, 9);
            light.SetTint(new Color(1f, 0.97f, 0.85f, 1f));
            light.SetFlash(new Color(1f, 1f, 0.9f, 0.75f));
            light.SetAlpha(0f);
            Sfx.Play(Sound.Chime, 0.6f);
            yield return Tween(1f, t => light.SetAlpha(t));
            light.WalkTo(standAt.x, 1.4f);
            Focus(Vector2.Lerp(_child.Feet, standAt, 0.5f) + Vector2.up * 0.8f, 0.6f, 2f);
            yield return Wait(Mathf.Abs(standAt.x - spot.x) / 1.4f + 0.3f);
            light.FaceTowards(_child.Feet.x);
            _child.FaceTowards(light.Feet.x);
            light.Restart("palm");
            yield return Wait(1.2f);
            yield return Narrate("빛의 나가 말없이 손을 내민다.");

            // 아이가 그 손을 잡는다. 해의 조각이 요람으로 돌아간다.
            _child.Restart("palm");
            yield return Wait(0.5f);
            var hands = new Vector2((_child.Feet.x + light.Feet.x) * 0.5f, _child.Feet.y + PalmHeight);
            Sfx.Play(Sound.Palm);
            Feel.Flash(new Color(1f, 0.95f, 0.8f, 1f), 0.6f, 1.6f);
            BlastRing.Spawn(_sceneRoot.transform, hands, 2.5f, new Color(1f, 0.95f, 0.75f, 0.6f), true);
            for (int i = 0; i < 24; i++)
            {
                var velocity = new Vector2(Random.Range(-1f, 1f), Random.Range(2f, 5f));
                CutsceneMote.Spawn(_sceneRoot.transform, hands, velocity, Random.Range(0.06f, 0.12f), new Color(1f, 0.92f, 0.65f, 1f), Random.Range(1.2f, 2f), 12);
            }
            yield return Tween(1.6f, t => light.SetAlpha(1f - t));
            Destroy(light.gameObject);
            yield return Narrate("아이는 해의 조각을 요람에 돌려놓는다. 해가 제 길로 기울고, 십여 년 만에 진짜 저녁이 온다.");
            if (_camera != null) _camera.backgroundColor = new Color(0.2f, 0.08f, 0.08f, 1f);
            yield return RaiseShadow(-_child.Facing, true);
            yield return PalmTouch(null);
            yield return SinkShadow();
        }

        // ---- 보스 처치 장면의 걸음들 ----

        /// <summary>방 안의 장면을 시작한다. 플레이어와 분신을 숨기고 그 자리에 컷신의 아이를 세운다.</summary>
        private void SetUpChildInRoom()
        {
            Vector2 feet = GroundBelow(_player.Feet, 1.5f);
            int facing = _player.Facing;
            _player.SetHidden(true);
            _child = CutsceneActor.Create("Child", _sceneRoot.transform, "Player", feet, facing, 10);
            _child.AddBlot(new Vector2(1.2f, 0.3f), new Color(0f, 0f, 0f, 0.45f));
            _child.SetBlotAlpha(1f);
        }

        /// <summary>아이를 세우고, 쓰러진 보스를 바라보게 하고, 카메라가 둘을 담는다.</summary>
        private IEnumerator OpenBossScene()
        {
            if (_player == null) yield break;
            SetUpChildInRoom();
            // 영화처럼: 화면 가장자리가 어둠에 잠기고 위쪽 띠에 지역과 보스 이름이 뜬다.
            if (_spotlight == null) _spotlight = CinematicSpotlight.Begin(_camera, SpotlightColor, SpotlightStrength);
            if (!string.IsNullOrEmpty(_fallenTitle)) _sceneTitle = StageBuilder.AreaNameFor(_stage) + "|" + _fallenTitle;
            Vector2 boss = FallenCenter();
            _child.FaceTowards(boss.x);
            // 아이와 쓰러진 보스가 모두 화면에 들어오게 한다. 쌍둥이 수문장처럼 둘이 떨어져 쓰러져도 둘 다 보인다.
            float left = _child.Feet.x;
            float right = _child.Feet.x;
            for (int i = 0; i < _fallen.Count; i++)
            {
                if (_fallen[i] == null) continue;
                left = Mathf.Min(left, _fallen[i].Feet.x);
                right = Mathf.Max(right, _fallen[i].Feet.x);
            }
            if (_fallen.Count == 0)
            {
                left = Mathf.Min(left, boss.x);
                right = Mathf.Max(right, boss.x);
            }
            Vector2 center = new Vector2((left + right) * 0.5f, Mathf.Lerp(_child.Feet.y, boss.y, 0.5f));
            float zoom = _follow != null ? _follow.ZoomToFit(left, right, center.x, FallenFrameMargin, 0.72f) : 0.72f;
            Focus(center, zoom);
            yield return Wait(0.7f);
        }

        /// <summary>쓰러진 보스들의 가운데 발밑. 없으면 아이 앞.</summary>
        private Vector2 FallenCenter()
        {
            if (_fallen.Count == 0) return _child != null ? _child.Feet + Vector2.right * _child.Facing * 3f : Vector2.zero;
            Vector2 sum = Vector2.zero;
            int count = 0;
            for (int i = 0; i < _fallen.Count; i++)
            {
                if (_fallen[i] == null) continue;
                sum += _fallen[i].Feet;
                count++;
            }
            return count > 0 ? sum / count : _child.Feet;
        }

        /// <summary>쓰러진 보스들이 빛 알갱이가 되어 흩어지며 사라진다. 색을 여럿 주면 보스마다 돌아가며 쓴다.</summary>
        private IEnumerator DissolveFallen(params Color[] colors)
        {
            if (_fallen.Count == 0) yield break;
            Sfx.Play(Sound.Chime, 0.7f);
            var list = new List<CutsceneActor>(_fallen);
            // 하늘에서 빛기둥이 내려와 쓰러진 보스를 데려간다.
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == null || _sceneRoot == null) continue;
                Color color = colors.Length > 0 ? colors[i % colors.Length] : Color.white;
                Cinematics.Pillar(_sceneRoot.transform, list[i].Feet, color, PillarWidth, 2.4f);
            }
            yield return Tween(1.5f, t =>
            {
                for (int i = 0; i < list.Count; i++)
                {
                    CutsceneActor fallen = list[i];
                    if (fallen == null) continue;
                    fallen.SetAlpha(1f - t);
                    if (t < 1f && Random.value < 0.7f && _sceneRoot != null)
                    {
                        Color color = colors.Length > 0 ? colors[i % colors.Length] : Color.white;
                        Vector2 at = fallen.Feet + new Vector2(Random.Range(-0.9f, 0.9f), Random.Range(0.1f, 2.2f));
                        CutsceneMote.Spawn(_sceneRoot.transform, at, new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(1f, 2.6f)),
                            Random.Range(0.06f, 0.13f), color, Random.Range(0.8f, 1.4f), 12);
                    }
                }
            });
            yield return Wait(0.3f);
        }

        /// <summary>그림자가 솟아오를 자리. side 쪽, 손바닥이 닿는 거리. 그쪽에 땅이 없으면 반대쪽.</summary>
        private Vector2 ShadowSpot(int side)
        {
            Vector2 child = _child.Feet;
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? side : -side;
                var spot = new Vector2(child.x + s * PalmDistance, child.y);
                if (HasFloorAt(spot)) return spot;
            }
            return new Vector2(child.x + side * PalmDistance, child.y);
        }

        private static bool HasFloorAt(Vector2 feet)
        {
            return Combat.IsSolidAt(feet + Vector2.down * 0.15f) && !Combat.IsSolidAt(feet + Vector2.up * 0.6f);
        }

        private CutsceneActor MakeShadow(Transform parent, Vector2 feet, int facing, float alpha)
        {
            CutsceneActor shadow = CutsceneActor.Create("Shadow", parent, "PlayerShadow", feet, facing, 9);
            shadow.AddBlot(new Vector2(1.3f, 0.32f), ShadowBlotColor);
            shadow.SetAlpha(alpha);
            shadow.SetRise(0f);
            return shadow;
        }

        /// <summary>아이 곁(side 쪽)의 땅에서 그림자가 일어선다. 일어서면 아이를 마주 보고 2초 늦게 따라 한다.</summary>
        private IEnumerator RaiseShadow(int side, bool childTurns)
        {
            return RaiseShadowAt(ShadowSpot(side), childTurns);
        }

        private IEnumerator RaiseShadowAt(Vector2 spot, bool childTurns)
        {
            _shadow = MakeShadow(_sceneRoot.transform, spot, spot.x >= _child.Feet.x ? -1 : 1, ShadowAlphaNow());
            Focus(Vector2.Lerp(_child.Feet, spot, 0.5f), 0.66f);
            Sfx.Play(Sound.Rise, 0.6f);
            yield return Tween(0.6f, t => _shadow.SetBlotAlpha(t * 0.85f));
            if (childTurns)
            {
                _child.FaceTowards(spot.x);
                _child.Play("idle");
            }
            yield return RiseUp(_shadow, 0.7f);
            _shadow.Echo(_child, EchoMode.Mirror, EchoDelay);
            yield return Wait(0.5f);
        }

        /// <summary>땅에 누워 있던 그림자가 일어선다.</summary>
        private static IEnumerator RiseUp(CutsceneActor shadow, float duration)
        {
            Sfx.Play(Sound.Rise);
            float blot = shadow.BlotAlpha;
            return Tween(duration, t =>
            {
                float eased = 1f - (1f - t) * (1f - t);
                shadow.SetRise(eased);
                shadow.SetBlotAlpha(Mathf.Lerp(blot, 0.2f, t));
            });
        }

        /// <summary>
        /// 늦은 손바닥: 아이가 그림자 쪽으로 손바닥을 들면, 2초 늦게 그림자가 손바닥을 맞댄다.
        /// line이 있으면 손바닥을 댄 채로 아이가 웃으며 말한다.
        /// </summary>
        private IEnumerator PalmTouch(string line)
        {
            _child.FaceTowards(_shadow.Feet.x);
            _child.Play("idle");
            yield return Wait(0.5f);
            _child.Restart("palm");
            // 그림자는 아이의 2초 전 동작을 따라 하므로, 2초 뒤에 손바닥을 든다. 다 드는 데 0.2초 걸린다.
            yield return Wait(EchoDelay + 0.22f);

            var touch = new Vector2((_child.Feet.x + _shadow.Feet.x) * 0.5f, _child.Feet.y + PalmHeight);
            Sfx.Play(Sound.Palm);
            BlastRing.Spawn(_sceneRoot.transform, touch, 0.75f, ShadowGlow, true);
            for (int i = 0; i < 12; i++)
            {
                float angle = i / 12f * Mathf.PI * 2f;
                var velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(0.8f, 1.6f);
                CutsceneMote.Spawn(_sceneRoot.transform, touch, velocity, 0.07f, new Color(0.85f, 0.75f, 1f, 1f), Random.Range(0.6f, 1f), 12);
            }
            yield return Wait(0.6f);

            if (line != null)
            {
                _child.Play("joy");
                yield return Say(ChildName, line);
            }
            else
            {
                yield return Wait(0.9f);
            }
        }

        /// <summary>그림자가 다시 땅으로 눕고 흐려진다. 장면이 끝나면 분신으로 돌아온다.</summary>
        private IEnumerator SinkShadow()
        {
            if (_shadow == null) yield break;
            CutsceneActor shadow = _shadow;
            shadow.StopEcho();
            shadow.Play("idle");
            float rise = shadow.Rise;
            yield return Tween(0.6f, t =>
            {
                shadow.SetRise(Mathf.Lerp(rise, 0f, t * t));
                shadow.SetBlotAlpha(Mathf.Lerp(0.2f, 0.8f, t));
            });
            yield return Tween(0.5f, t => shadow.SetBlotAlpha(0.8f * (1f - t)));
            yield return Wait(0.2f);
        }
    }
}
