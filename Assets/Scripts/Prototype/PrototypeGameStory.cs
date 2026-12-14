using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 이야기 연출: 화면에서 인물이 움직이는 컷신과 그림자 닻(체크포인트).
    ///
    /// 컷신은 보스를 쓰러뜨렸을 때와 큰 사건(새 게임의 도입, 첫 거점)에만 나온다. 장면의 연출과 대사는 PrototypeGameScenes.cs에 있다.
    /// 나오는 동안 게임이 멈추고 화면 위아래에 검은 띠가 친다. 플레이어와 분신은 잠깐 숨고, 그 자리에 컷신 인물(아이, 그림자)이 서서
    /// 실제 시간으로 움직인다(CutsceneActor). 그림자는 말을 하지 않고, 아이가 한 동작을 언제나 2초 늦게 따라 한다.
    /// 대사는 화면 아래 판에 한 글자씩 써지고, 점프, 공격, 상호작용, Space, Enter, 클릭으로 넘긴다(써지는 중이면 한 번에 다 보인다).
    /// Esc는 장면 전체를 건너뛴다. 장면마다 끝까지 보거나 건너뛰면 본 것으로 치고, 다음부터는 나오지 않는다.
    ///
    /// 장면의 대본은 코루틴(IEnumerator)이다. Unity의 코루틴 대신 여기서 프레임마다 한 걸음씩 돌려서(SceneTask),
    /// 건너뛸 때 바로 멈추고 정리할 수 있게 했다.
    ///
    /// 그림자 닻: 3-3의 태엽 기사를 쓰러뜨리면 기사의 태엽 열쇠가 그림자에 닿아 검게 물든다.
    /// 3-6을 깨고 4스테이지 마을(거점)에 들어가면 아이가 그 열쇠를 마을에 꽂는다. 이것이 그림자 닻이고, 판에 하나뿐이다.
    /// 그 뒤로는 4스테이지, 5스테이지, 6스테이지 어디에서 쓰러져도 판의 처음이 아니라 4스테이지 마을에서 다시 시작한다.
    /// 마을에 들어온 때의 체력, 골드, 강화로 돌아간다(마을의 제단에서 강화를 받았으면 그것도 남는다). 걸린 시간과 그림자 조각은 이어진다.
    /// 1-1에서 3-6 사이에 쓰러지면 예전처럼 첫 거점에서 처음부터 한다.
    /// 닻은 판과 함께 저장되므로, 게임을 껐다가 이어해도 남는다(RunSave.cs). 판이 끝나면 지워진다.
    /// </summary>
    public sealed partial class PrototypeGame
    {
        /// <summary>보스를 쓰러뜨린 뒤 컷신이 시작되기까지(초, 실제 시간). 쓰러지는 연출을 먼저 보여 준다.</summary>
        private const float SceneDelayAfterBoss = 1.6f;
        /// <summary>그 뒤로 플레이어가 땅에 내려서기를 더 기다리는 시간(초). 넘으면 공중에 있어도 시작한다.</summary>
        private const float SceneGroundWait = 2.5f;
        /// <summary>방에 들어와서 컷신이 시작되기까지(초, 실제 시간).</summary>
        private const float SceneDelayOnEnter = 0.5f;
        private const float DialogueCharsPerSecond = 26f;
        /// <summary>컷신이 뜬 직후에 누른 키는 받지 않는다. 공격하다가 그대로 넘겨 버리지 않게.</summary>
        private const float DialogueInputDelay = 0.35f;
        private const float SceneBarSlide = 0.4f;
        /// <summary>대사가 써지는 동안 글자 몇 개마다 똑똑 소리를 낼지, 그 크기.</summary>
        private const int LineBlipEvery = 3;
        private const float LineBlipVolume = 0.12f;
        /// <summary>보스 컷신에서 화면 가장자리를 덮는 어둠의 색과 짙기.</summary>
        private static readonly Color SpotlightColor = new Color(0.02f, 0.012f, 0.05f, 1f);
        private const float SpotlightStrength = 0.8f;
        /// <summary>그림자는 언제나 2초 늦다.</summary>
        private const float EchoDelay = 2f;
        /// <summary>그림자 닻이 내려지는 마을의 스테이지. 3-6 다음의 4스테이지 거점이다.</summary>
        private const int AnchorStage = 4;
        /// <summary>닻은 마을 입구, 아이가 들어선 자리 조금 앞에 꽂힌다(마을 사람들이 그쪽을 보고 서 있다).</summary>
        private const float AnchorOffset = 2.1f;
        private const float NoticeLifetime = 2.6f;

        private static readonly Vector2 AnchorSize = new Vector2(0.75f, 1.125f);
        /// <summary>그림자에 닿아 검게 물든 태엽 열쇠의 색. 그림자 닻이다.</summary>
        private static readonly Color AnchorColor = new Color(0.34f, 0.22f, 0.55f, 1f);
        private static readonly Color DialogueChildColor = new Color(0.78f, 0.66f, 1f, 1f);

        /// <summary>장면의 대본을 한 프레임씩 돌린다. 대본 안에서 다른 대본을 yield return 하면 그것을 먼저 끝까지 돌린다.</summary>
        private sealed class SceneTask
        {
            private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();

            public SceneTask(IEnumerator routine)
            {
                if (routine != null) _stack.Push(routine);
            }

            /// <summary>다음 yield까지 돌린다. 끝났으면 false.</summary>
            public bool Step()
            {
                int guard = 0;
                while (_stack.Count > 0 && guard++ < 1000)
                {
                    IEnumerator top = _stack.Peek();
                    if (!top.MoveNext())
                    {
                        _stack.Pop();
                        continue;
                    }
                    if (top.Current is IEnumerator nested)
                    {
                        _stack.Push(nested);
                        continue;
                    }
                    return true;
                }
                return _stack.Count > 0;
            }
        }

        /// <summary>지금 나오는 컷신의 이름. 없으면 null.</summary>
        private string _sceneId;
        private SceneTask _sceneMain;
        private readonly List<SceneTask> _sceneSide = new List<SceneTask>();
        /// <summary>컷신에서만 쓰는 인물과 무대. 컷신이 끝나면 통째로 사라진다.</summary>
        private GameObject _sceneRoot;
        /// <summary>카메라가 바라보는 점.</summary>
        private Transform _sceneFocus;
        /// <summary>컷신이 끝나거나 건너뛰었을 때 할 일. 도입 장면은 1-1을 만든다.</summary>
        private System.Action _sceneOnEnd;
        private float _sceneOpenedAt;
        private int _sceneEndFrame = -1;
        /// <summary>화면을 덮는 검은색(0~1). 장면이 밝아지고 어두워질 때 쓴다.</summary>
        private float _sceneFade;
        private bool _lineActive;
        private string _lineSpeaker;
        private string _lineText = "";
        private float _lineAt;
        /// <summary>지금 대사의 초상화 그림 이름(Portrait_...). 없으면 null.</summary>
        private string _linePortrait;
        private int _lineBlipAt;
        /// <summary>컷신 위 검은 띠에 쓰는 제목(지역 · 보스). 없으면 null.</summary>
        private string _sceneTitle;
        /// <summary>이 방에서 쓰러진 보스의 이름(쌍둥이면 둘을 묶은 이름). 컷신 제목에 쓴다.</summary>
        private string _fallenTitle;
        /// <summary>보스 컷신 동안 화면 가장자리를 어둡게 덮는 조명.</summary>
        private CinematicSpotlight _spotlight;

        /// <summary>곧 시작할 컷신. 보스가 쓰러지는 연출이 끝나기를 기다리는 중이다. 기다리는 동안에는 문이 열리지 않는다.</summary>
        private string _pendingScene;
        private float _pendingSceneAt;
        private float _pendingSceneDeadline;
        /// <summary>이 방에서 쓰러진 보스들. 컷신에서 마지막 말을 하고 사라진다.</summary>
        private readonly List<CutsceneActor> _fallen = new List<CutsceneActor>();

        /// <summary>지금 방의 그림자 닻. 닻이 없는 방이면 null.</summary>
        private SpriteRenderer _anchor;
        private Vector2 _anchorFeet;
        /// <summary>다시 시작하는 까닭이 플레이어가 쓰러진 것인지(다시 시작 키가 아니라).</summary>
        private bool _restartFromDeath;

        /// <summary>컷신이 나오고 있는지.</summary>
        private bool SceneRunning => _sceneId != null;

        /// <summary>플레이어가 쓰러졌다. 그림자 닻이 있으면 닻에서, 없으면 판의 처음부터 다시 한다.</summary>
        public void OnPlayerDied()
        {
            _restartRequested = true;
            _restartFromDeath = true;
        }

        // ---- 컷신 진행 ----

        /// <summary>
        /// 아직 보지 않은 장면이면 delay초 뒤에 띄운다. 그 뒤로 groundWait초까지는 플레이어가 땅에 서기를 기다린다.
        /// 띄울 장면이 없거나 이미 본 장면이면 false.
        /// </summary>
        private bool QueueScene(string id, float delay, float groundWait)
        {
            if (!Story.Has(id) || Story.Seen(id)) return false;
            _pendingScene = id;
            _pendingSceneAt = Time.unscaledTime + delay;
            _pendingSceneDeadline = _pendingSceneAt + groundWait;
            return true;
        }

        /// <summary>기다리던 컷신을 띄울 때가 됐으면 띄운다. 띄웠으면 true.</summary>
        private bool UpdatePendingScene()
        {
            if (_pendingScene == null) return false;
            float now = Time.unscaledTime;
            if (now < _pendingSceneAt) return false;
            // 아이가 공중에 뜬 채로 장면이 시작되지 않게, 땅에 내려설 때까지 조금 기다린다.
            if (now < _pendingSceneDeadline && _player != null && !_player.IsGroundedNow) return false;

            string id = _pendingScene;
            _pendingScene = null;
            return StartScene(id);
        }

        private bool StartScene(string id)
        {
            if (SceneRunning) return false;
            _sceneId = id;
            _sceneOpenedAt = Time.unscaledTime;
            _sceneFade = 0f;
            _sceneOnEnd = null;
            _lineActive = false;
            _sceneTitle = null;
            _sceneSide.Clear();
            _sceneRoot = new GameObject("Cutscene");
            _sceneFocus = new GameObject("Focus").transform;
            _sceneFocus.SetParent(_sceneRoot.transform, false);
            Feel.CancelFreeze();
            Time.timeScale = 0f;

            IEnumerator script = SceneScript(id);
            if (script == null)
            {
                EndScene(false);
                return false;
            }
            _sceneMain = new SceneTask(script);
            // 첫 걸음은 바로 돌린다. 인물이 서기 전의 빈 화면이 한 프레임 보이지 않게.
            if (!_sceneMain.Step()) EndScene(true);
            return true;
        }

        private void UpdateScene()
        {
            if (Time.unscaledTime - _sceneOpenedAt >= DialogueInputDelay && DialogueSkipPressed())
            {
                EndScene(true);
                return;
            }

            for (int i = _sceneSide.Count - 1; i >= 0; i--)
            {
                if (!_sceneSide[i].Step()) _sceneSide.RemoveAt(i);
            }
            if (_sceneMain != null && !_sceneMain.Step()) EndScene(true);
        }

        /// <summary>
        /// 컷신을 끝낸다. finished면 본 것으로 적고 끝난 뒤의 일(_sceneOnEnd)을 한다.
        /// 방이 바뀌는 바람에 끊긴 것이면 아무것도 하지 않고 치우기만 한다.
        /// </summary>
        private void EndScene(bool finished)
        {
            if (_sceneId == null) return;

            string id = _sceneId;
            System.Action onEnd = _sceneOnEnd;
            _sceneId = null;
            _sceneMain = null;
            _sceneSide.Clear();
            _sceneOnEnd = null;
            _lineActive = false;
            _sceneEndFrame = Time.frameCount;
            _sceneFade = 0f;
            _child = null;
            _shadow = null;
            _sceneTitle = null;
            if (_spotlight != null) _spotlight.Release();
            _spotlight = null;

            if (_sceneRoot != null) Destroy(_sceneRoot);
            _sceneRoot = null;
            _sceneFocus = null;
            for (int i = 0; i < _fallen.Count; i++)
            {
                if (_fallen[i] != null) Destroy(_fallen[i].gameObject);
            }
            _fallen.Clear();

            if (_player != null) _player.SetHidden(false);
            if (_follow != null)
            {
                _follow.Smoothing = _followSmoothing;
                if (_player != null) _follow.Target = _player.transform;
                _follow.ZoomTo(1f, 3f);
            }
            if (_camera != null) _camera.backgroundColor = StageBuilder.BackgroundFor(_stage);
            Time.timeScale = 1f;

            if (!finished) return;
            Story.MarkSeen(id);
            if (onEnd != null) onEnd();
        }

        /// <summary>방을 새로 만들 때 컷신과 닻을 비운다. 쓰러진 보스는 방과 함께 사라진다.</summary>
        private void ResetStoryForRoom()
        {
            if (SceneRunning) EndScene(false);
            _pendingScene = null;
            _fallen.Clear();
            _fallenTitle = null;
            _anchor = null;
            _hubFolk.Clear();
        }

        /// <summary>대본과 함께 따로 돌아가는 일(동시에 일어나는 연출).</summary>
        private void Alongside(IEnumerator routine)
        {
            if (routine != null) _sceneSide.Add(new SceneTask(routine));
        }

        // ---- 대본에서 쓰는 걸음들 ----

        /// <summary>
        /// 대사 한 줄. 다 읽고 넘길 때까지 기다린다. speaker가 null이면 장면 설명.
        /// sheet는 말하는 인물의 그림 판 이름이다. 이름만으로 초상화를 못 찾을 때(마을 사람) 쓴다.
        /// </summary>
        private IEnumerator Say(string speaker, string text, string sheet = null)
        {
            _lineSpeaker = speaker;
            _lineText = text ?? "";
            _lineAt = Time.unscaledTime;
            _lineActive = true;
            _linePortrait = string.IsNullOrEmpty(speaker) ? null : PortraitFor(speaker, sheet);
            _lineBlipAt = 0;
            Sfx.Play(Sound.Tick, 0.4f);
            yield return null;

            while (true)
            {
                // 인물의 말이 써지는 동안 글자 몇 개마다 작게 똑똑 소리를 낸다.
                if (!string.IsNullOrEmpty(speaker))
                {
                    int shown = LineVisibleChars();
                    if (shown < _lineText.Length && shown - _lineBlipAt >= LineBlipEvery)
                    {
                        _lineBlipAt = shown;
                        if (_lineText[shown - 1] != ' ') Sfx.Play(Sound.Tick, LineBlipVolume);
                    }
                }

                bool canPress = Time.unscaledTime - _sceneOpenedAt >= DialogueInputDelay && Time.unscaledTime - _lineAt >= 0.12f;
                if (canPress && DialogueAdvancePressed())
                {
                    if (LineVisibleChars() < _lineText.Length)
                    {
                        // 아직 써지는 중이면 한 번에 다 보여 준다.
                        _lineAt = Time.unscaledTime - 1000f;
                    }
                    else
                    {
                        break;
                    }
                }
                yield return null;
            }
            _lineActive = false;
        }

        private IEnumerator Narrate(string text)
        {
            return Say(null, text);
        }

        /// <summary>인물이 말하는 동안 말하는 동작을 하고, 다 말하면 서 있는다.</summary>
        private IEnumerator SayBy(CutsceneActor who, string speaker, string text)
        {
            if (who != null) who.Play("talk");
            yield return Say(speaker, text, who != null ? who.Sheet : null);
            if (who != null) who.Play("idle");
        }

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.unscaledTime + seconds;
            while (Time.unscaledTime < end) yield return null;
        }

        private static IEnumerator WaitWhile(System.Func<bool> condition)
        {
            while (condition()) yield return null;
        }

        /// <summary>duration초 동안 0에서 1로 가는 값을 apply에 넘긴다.</summary>
        private static IEnumerator Tween(float duration, System.Action<float> apply)
        {
            float start = Time.unscaledTime;
            while (true)
            {
                float t = duration <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - start) / duration);
                apply(t);
                if (t >= 1f) yield break;
                yield return null;
            }
        }

        private IEnumerator FadeTo(float target, float duration)
        {
            float from = _sceneFade;
            return Tween(duration, t => _sceneFade = Mathf.Lerp(from, target, t));
        }

        /// <summary>카메라가 point를 보며 zoom배로 다가간다(1보다 작으면 가까이). 부드럽게 옮겨 간다.</summary>
        private void Focus(Vector2 point, float zoom, float smoothing = 3f)
        {
            if (_follow == null || _sceneFocus == null) return;
            _sceneFocus.position = new Vector3(point.x, point.y, 0f);
            _follow.Target = _sceneFocus;
            _follow.Smoothing = smoothing;
            _follow.ZoomTo(zoom, 2.5f);
        }

        /// <summary>카메라를 point로 바로 옮긴다. 장면이 시작할 때 쓴다.</summary>
        private void SnapFocus(Vector2 point, float zoom)
        {
            Focus(point, zoom);
            if (_follow == null) return;
            _follow.ZoomTo(zoom, 1000f);
            _follow.SnapToTarget();
        }

        private static bool DialogueAdvancePressed()
        {
            // 자동 테스트에서는 누르지 않아도 넘어간다.
            if (SmokeHooks.AutoDialogue) return !SmokeHooks.HoldDialogue;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                return true;
            }
            if (KeyBindings.Pressed(GameAction.Jump) || KeyBindings.Pressed(GameAction.Attack) || KeyBindings.Pressed(GameAction.Interact)) return true;

            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.buttonSouth.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame);
        }

        private static bool DialogueSkipPressed()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) return true;
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && (gamepad.startButton.wasPressedThisFrame || gamepad.buttonEast.wasPressedThisFrame);
        }

        /// <summary>
        /// 지금 줄의 보이는 앞부분. 다 쓴 줄을 띄어쓰기에서 먼저 나눠 두고 앞부분을 잘라서, 써지는 동안 낱말이 다음 줄로 튀지 않는다.
        /// 줄을 나눠도 글자 수는 같다(나누는 띄어쓰기 하나가 줄바꿈 하나가 된다).
        /// </summary>
        private string VisibleLine(GUIStyle style, float width, int shown)
        {
            string full = Ui.WrapWords(_lineText, style, width);
            return full.Substring(0, Mathf.Clamp(shown, 0, full.Length));
        }

        /// <summary>지금 줄에서 보이는 글자 수.</summary>
        private int LineVisibleChars()
        {
            int length = _lineText.Length;
            float since = Time.unscaledTime - _lineAt;
            return Mathf.Clamp(Mathf.FloorToInt(since * DialogueCharsPerSecond) + 1, 0, length);
        }

        /// <summary>
        /// 말하는 사람의 초상화 그림 이름. 아이, 마을 노인, 보스는 이름으로 찾고,
        /// 그 밖의 사람은 그 인물의 그림 판으로 찾는다. 초상화가 없으면 null.
        /// </summary>
        private static string PortraitFor(string speaker, string sheet)
        {
            string name = null;
            if (speaker == ChildName) name = "Player";
            else if (speaker == ElderName) name = "Elder";
            else
            {
                foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
                {
                    if (Enemy.NameOf(kind) == speaker)
                    {
                        name = kind.ToString();
                        break;
                    }
                }
            }
            if (name == null) name = sheet;
            if (string.IsNullOrEmpty(name)) return null;
            string portrait = "Portrait_" + name;
            return ArtLibrary.Get(portrait) != null ? portrait : null;
        }

        // ---- 이야기 사건 ----

        /// <summary>
        /// 보스가 쓰러졌다. 그 방의 장면을 아직 안 봤으면 보스를 바로 지우지 않고 쓰러진 모습으로 남긴다.
        /// 컷신에서 마지막 말을 하고 빛이 되어 사라진다.
        /// </summary>
        private void LayDownBoss(Enemy enemy)
        {
            if (_root == null || enemy == null || !enemy.IsBoss) return;
            string id = Story.BossScene(_stage, _room);
            if (!Story.Has(id) || Story.Seen(id)) return;

            Vector2 size = Enemy.SizeOf(enemy.Kind);
            Vector2 feet = GroundBelow((Vector2)enemy.transform.position - new Vector2(0f, size.y * 0.5f), 8f);
            string sheet = enemy.Kind.ToString();
            CutsceneActor fallen = CutsceneActor.Create("Fallen" + sheet, _root.transform, sheet, feet, enemy.Facing, 8);
            ArtSheet art = ArtLibrary.Get(sheet);
            ArtClip clip;
            fallen.Play(art != null && art.TryGetClip("down", out clip) ? "down" : "recover");
            fallen.SetTint(new Color(0.72f, 0.72f, 0.8f, 1f));
            _fallen.Add(fallen);
            bool twin = enemy.Kind == EnemyKind.TwinSun || enemy.Kind == EnemyKind.TwinMoon;
            _fallenTitle = twin ? "쌍둥이 수문장" : enemy.BossName;
        }

        /// <summary>방의 보스를 모두 쓰러뜨렸다. 그 방의 장면이 있으면 쓰러지는 연출 뒤에 띄운다.</summary>
        private void OnBossesDefeated()
        {
            // 굴러오던 해나 내려치던 주먹처럼 보스가 남긴 공격은 보스와 함께 사라진다.
            Hazard.ClearAll();
            string id = Story.BossScene(_stage, _room);
            bool queued = QueueScene(id, SceneDelayAfterBoss, SceneGroundWait);
            // 이미 본 장면이라 컷신이 없으면, 열쇠를 얻었다는 것만 알려 준다.
            if (!queued && id == Story.ClockKnight && _player != null)
            {
                ShowNotice("검게 물든 태엽 열쇠를 얻었다", Ui.Accent);
            }
        }

        /// <summary>방에 들어왔을 때 나오는 장면. 2스테이지 거점에 처음 들어오면 그림자를 되찾은 사람들이 맞아 준다.</summary>
        private void QueueRoomScene()
        {
            if (_layout != null && _layout.Type == RoomType.Hub && _stage == 2)
            {
                QueueScene(Story.FirstHub, SceneDelayOnEnter, SceneGroundWait);
            }
            if (_anchor != null && RoomHasAnchor())
            {
                QueueScene(Story.AnchorHub, SceneDelayOnEnter, SceneGroundWait);
            }
        }

        /// <summary>feet에서 아래로 maxDrop 안의 가장 가까운 땅 위. 없으면 feet 그대로.</summary>
        private static Vector2 GroundBelow(Vector2 feet, float maxDrop)
        {
            const float lift = 0.3f;
            float distance = Combat.SolidDistanceBelow(feet + Vector2.up * lift, maxDrop + lift);
            return distance >= 0f ? new Vector2(feet.x, feet.y + lift - distance) : feet;
        }

        // ---- 그림자 닻 ----

        /// <summary>지금 방에 그림자 닻이 내려지는지. 4스테이지 마을(거점) 한 곳뿐이다.</summary>
        private bool RoomHasAnchor()
        {
            return _layout != null && _layout.Type == RoomType.Hub && _stage == AnchorStage && _room == 0;
        }

        /// <summary>
        /// 그림자 닻이 있는 방에 들어왔다. 입구에 닻(검게 물든 태엽 열쇠)을 꽂고, 지금 상태를 닻으로 저장한다.
        /// 저장한 뒤에 불러야 한다(SaveRun과 같은 내용을 닻에도 적는다).
        /// </summary>
        private void PlaceAnchor(Transform parent, bool announce)
        {
            if (!RoomHasAnchor()) return;

            _anchorFeet = _layout.PlayerSpawn + Vector2.right * AnchorOffset;
            _anchor = PrototypeArt.CreateBox("ShadowAnchor", parent, FeetToCenter(_anchorFeet, AnchorSize), AnchorSize, AnchorColor, 2);
            PixelSprites.Dress(_anchor, "WindKey", AnchorSize);
            // 닻 둘레에 보랏빛이 천천히 숨 쉰다.
            SpriteRenderer glow = HazardArt.Create("AnchorGlow", _anchor.transform, Vector2.zero, new Vector2(2.4f, 2.6f), HazardArt.Glow, Ui.Alpha(ShadowGlow, 0.35f), 1);
            glow.gameObject.AddComponent<LampFlicker>();

            WriteAnchorCheckpoint();
            // 마을에 처음 들어온 때는 열쇠를 꽂는 장면이 알려 준다. 장면을 이미 봤으면 글로만 알린다.
            if (announce && Story.Seen(Story.AnchorHub)) ShowNotice("그림자 닻을 내렸다", Ui.Accent);
        }

        /// <summary>
        /// 지금 상태를 그림자 닻으로 적는다. 닻이 있는 마을에 들어왔을 때, 그리고 그 마을의 제단에서 강화를 받았을 때 부른다.
        /// 그래서 닻으로 돌아와도 마을에서 받은 강화가 남고, 제단은 이미 쓴 채로 있다.
        /// </summary>
        private void WriteAnchorCheckpoint()
        {
            if (_anchor == null || !RoomHasAnchor()) return;
            RunSaveData data = BuildSaveData();
            if (data != null) RunSave.WriteCheckpoint(data);
        }

        /// <summary>쓰러졌지만 그림자 닻이 있다. 닻에 닿았던 때로 돌아간다. 걸린 시간과 그림자 조각은 이어진다.</summary>
        private void ReturnToAnchor(RunSaveData checkpoint)
        {
            checkpoint.Elapsed = Time.time - _runStartTime;
            checkpoint.RunShards = _runShards;
            ResumeRun(checkpoint);
            ShowNotice("그림자 닻으로 돌아왔다", Ui.Accent);
            Sfx.Play(Sound.Anchor);
        }

        /// <summary>플레이어 머리 위에 조금 오래 떠 있는 알림.</summary>
        private void ShowNotice(string text, Color color)
        {
            if (_player == null) return;
            _popups.Add(new Popup { Position = _player.Position + Vector2.up * 2.2f, Text = text, Color = color, Age = 0f, Life = NoticeLifetime });
        }

        // ---- 그리기 ----

        private void DrawAnchorLabel()
        {
            if (_anchor == null) return;
            DrawWorldTag(_anchorFeet + Vector2.up * 1.7f, "그림자 닻", "쓰러지면 여기서", Ui.Accent, null, false, 0.85f);
        }

        /// <summary>컷신 화면: 검은 막(밝아지고 어두워질 때), 위아래 검은 띠, 대사 판, 넘기기와 건너뛰기 안내.</summary>
        private void DrawScene()
        {
            if (!SceneRunning) return;

            float now = Time.unscaledTime;
            float slide = Mathf.Clamp01((now - _sceneOpenedAt) / SceneBarSlide);
            float eased = 1f - (1f - slide) * (1f - slide);
            float bar = Mathf.Round(Screen.height * 0.1f * eased);
            float edge = Mathf.Max(1f, Mathf.Round(Ui.U(1f)));

            if (_sceneFade > 0.001f) Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, _sceneFade));
            // 검은 띠 안쪽으로 그늘이 번져서 띠의 경계가 딱딱하지 않다.
            float soft = Mathf.Round(Ui.U(28f));
            Ui.FadeDown(new Rect(0f, bar, Screen.width, soft), new Color(0f, 0f, 0f, 0.5f * eased));
            Ui.FadeUp(new Rect(0f, Screen.height - bar - soft, Screen.width, soft), new Color(0f, 0f, 0f, 0.5f * eased));
            Ui.Fill(new Rect(0f, 0f, Screen.width, bar), Color.black);
            Ui.Fill(new Rect(0f, Screen.height - bar, Screen.width, bar), Color.black);
            Ui.Band(new Rect(0f, bar, Screen.width, edge), Ui.Alpha(Ui.Accent, 0.45f * eased * (1f - _sceneFade)));
            Ui.Band(new Rect(0f, Screen.height - bar - edge, Screen.width, edge), Ui.Alpha(Ui.Accent, 0.45f * eased * (1f - _sceneFade)));

            if (!string.IsNullOrEmpty(_sceneTitle) && bar > Ui.U(12f)) DrawSceneTitle(bar);
            if (_lineActive) DrawSceneLine(bar);

            // 아래 띠에 넘기기와 건너뛰기 안내.
            if (bar > Ui.U(10f))
            {
                float keyHeight = Ui.U(13f);
                float alpha = 0.7f * eased;
                GUIStyle style = Ui.Style(9f);
                float y = Screen.height - bar * 0.5f - keyHeight * 0.5f;
                float x = Screen.width - Ui.U(20f);
                string skipLabel = "건너뛰기";
                string nextLabel = "다음";
                float total = KeycapWidth("Esc", keyHeight) + Ui.U(5f) + Ui.Measure(skipLabel, style).x;
                if (_lineActive) total += KeycapWidth("Space", keyHeight) + Ui.U(5f) + Ui.Measure(nextLabel, style).x + Ui.U(14f);
                x -= total;
                if (_lineActive)
                {
                    x += Ui.Keycap(x, y, "Space", keyHeight, alpha) + Ui.U(5f);
                    x += Ui.Text(x, y + keyHeight * 0.5f, nextLabel, 9f, Ui.Alpha(Ui.TextColor, alpha), false, TextAnchor.MiddleLeft) + Ui.U(14f);
                }
                x += Ui.Keycap(x, y, "Esc", keyHeight, alpha) + Ui.U(5f);
                Ui.Text(x, y + keyHeight * 0.5f, skipLabel, 9f, Ui.Alpha(Ui.TextColor, alpha), false, TextAnchor.MiddleLeft);
            }
        }

        /// <summary>위쪽 검은 띠 가운데의 제목: 지역 이름과 보스 이름. 띠가 내려온 뒤 천천히 떠오른다.</summary>
        private void DrawSceneTitle(float bar)
        {
            float age = Time.unscaledTime - _sceneOpenedAt;
            float alpha = Mathf.Clamp01((age - 0.45f) / 0.7f) * (1f - _sceneFade);
            if (alpha <= 0.01f) return;
            float slide = 1f - Mathf.Pow(1f - Mathf.Clamp01((age - 0.45f) / 0.9f), 3f);

            string area = StageBuilder.AreaNameFor(_stage);
            int split = _sceneTitle.IndexOf('|');
            string left = split >= 0 ? _sceneTitle.Substring(0, split) : area;
            string right = split >= 0 ? _sceneTitle.Substring(split + 1) : _sceneTitle;

            float cx = Screen.width * 0.5f;
            float cy = Mathf.Round(bar * 0.5f);
            GUIStyle leftStyle = Ui.Style(9f, false, TextAnchor.MiddleLeft);
            GUIStyle rightStyle = Ui.Style(10f, true, TextAnchor.MiddleLeft);
            float leftWidth = Ui.Measure(left, leftStyle).x;
            float rightWidth = Ui.Measure(right, rightStyle).x;
            float gap = Ui.U(12f);
            float total = leftWidth + gap + rightWidth;
            float x = Mathf.Round(cx - total * 0.5f);
            float rowHeight = Ui.U(16f);
            Ui.Label(new Rect(x, cy - rowHeight * 0.5f, leftWidth + Ui.U(4f), rowHeight), left, leftStyle, Ui.Alpha(Ui.TextDim, 0.85f * alpha), 0f);
            float dot = Mathf.Max(2f, Mathf.Round(Ui.U(3f)));
            Ui.Fill(new Rect(Mathf.Round(x + leftWidth + gap * 0.5f - dot * 0.5f), Mathf.Round(cy - dot * 0.5f), dot, dot), Ui.Alpha(Ui.Accent, alpha));
            Ui.Label(new Rect(x + leftWidth + gap, cy - rowHeight * 0.5f, rightWidth + Ui.U(4f), rowHeight), right, rightStyle, Ui.Alpha(Ui.Gold, alpha), 0f);

            // 제목 양옆으로 가는 선이 뻗어 나간다.
            float lineLength = Ui.U(56f) * slide;
            float thickness = Mathf.Max(1f, Mathf.Round(Ui.U(1f)));
            Ui.Fill(new Rect(x - Ui.U(12f) - lineLength, cy, lineLength, thickness), Ui.Alpha(Ui.Accent, 0.6f * alpha));
            Ui.Fill(new Rect(x + total + Ui.U(12f), cy, lineLength, thickness), Ui.Alpha(Ui.Accent, 0.6f * alpha));
        }

        private void DrawSceneLine(float bar)
        {
            float now = Time.unscaledTime;
            float appear = Mathf.Clamp01((now - _lineAt) / 0.18f);
            if (_lineAt < now - 100f) appear = 1f;
            int shown = LineVisibleChars();
            bool complete = shown >= _lineText.Length;
            bool narration = string.IsNullOrEmpty(_lineSpeaker);

            float width = Mathf.Round(Mathf.Min(Screen.width - Ui.U(40f), Ui.U(560f)));
            float height = Mathf.Round(Ui.U(narration ? 64f : 84f));
            // 초상화가 있으면 액자가 들어갈 만큼 판을 키운다.
            if (!narration && PortraitSprite(_linePortrait) != null)
            {
                height = Mathf.Max(height, PortraitFrameSize(height) + Mathf.Round(Ui.U(20f)));
            }
            var panel = new Rect(Mathf.Round((Screen.width - width) * 0.5f), Mathf.Round(Screen.height - bar - Ui.U(16f) - height), width, height);
            // 컷신 대사창은 거의 불투명하게: 뒤의 벽돌이나 금줄 무늬가 글자 뒤로 비치지 않게 한다.
            Ui.Fill(panel, Ui.Alpha(Ui.Ink, 0.88f), Ui.U(4f));
            Ui.Panel(panel, 1f);

            float pad = Ui.U(16f);
            if (narration)
            {
                // 장면 설명: 이름 없이 가운데에, 조금 흐린 글자로.
                var inner = new Rect(panel.x + pad, panel.y + Ui.U(8f), panel.width - pad * 2f, panel.height - Ui.U(16f));
                GUIStyle style = Ui.Style(11f, false, TextAnchor.MiddleCenter, true);
                Ui.Label(inner, VisibleLine(style, inner.width, shown), style, Ui.Alpha(Ui.TextDim, appear), 1f);
            }
            else
            {
                bool child = _lineSpeaker == ChildName;
                Color nameColor = child ? DialogueChildColor : Ui.Gold;

                // 말하는 사람의 초상화: 판 왼쪽의 액자 안에. 말이 써지는 동안 살짝 들썩인다.
                float textLeft = panel.x + pad;
                Sprite portrait = PortraitSprite(_linePortrait);
                if (portrait != null)
                {
                    float frameSize = PortraitFrameSize(panel.height);
                    float bob = complete ? 0f : Mathf.Round(Mathf.Abs(Mathf.Sin(now * 13f)) * Ui.U(1.5f));
                    var frame = new Rect(Mathf.Round(panel.x + Ui.U(10f)), Mathf.Round(panel.y + (panel.height - frameSize) * 0.5f), frameSize, frameSize);
                    DrawPortrait(frame, portrait, nameColor, appear, bob);
                    textLeft = frame.xMax + Ui.U(12f);
                }

                GUIStyle nameStyle = Ui.Style(10f, true, TextAnchor.MiddleLeft);
                float nameWidth = Ui.Measure(_lineSpeaker, nameStyle).x + Ui.U(16f);
                var namePill = new Rect(Mathf.Round(textLeft - Ui.U(6f)), Mathf.Round(panel.y - Ui.U(9f)), Mathf.Round(nameWidth), Mathf.Round(Ui.U(18f)));
                Ui.Pill(namePill, Ui.Alpha(Ui.Ink, 0.95f), Ui.Alpha(nameColor, 0.9f));
                Ui.Label(new Rect(namePill.x + Ui.U(8f), namePill.y, namePill.width - Ui.U(8f), namePill.height), _lineSpeaker, nameStyle, nameColor, 0f);

                var inner = new Rect(textLeft, panel.y + Ui.U(18f), panel.xMax - pad - textLeft, panel.height - Ui.U(26f));
                GUIStyle style = Ui.Style(12f, false, TextAnchor.UpperLeft, true);
                Ui.Label(inner, VisibleLine(style, inner.width, shown), style, Ui.Alpha(Ui.TextColor, appear), 1f);
            }

            // 다 써지면 오른쪽 아래에 다음 표시가 깜빡인다.
            if (complete)
            {
                float blink = 0.55f + 0.45f * Mathf.Sin(now * 6f);
                Ui.Text(panel.xMax - Ui.U(12f), panel.yMax - Ui.U(8f), "▶", 8f, Ui.Alpha(Ui.Accent, blink), true, TextAnchor.LowerRight);
            }
        }

        private static Sprite PortraitSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            ArtSheet sheet = ArtLibrary.Get(name);
            return sheet != null && sheet.FrameCount > 0 ? sheet.Frame(0) : null;
        }

        /// <summary>
        /// 초상화 액자 크기(화면 픽셀). 48픽셀 초상화를 정수 배로 키워서 픽셀이 고르게 보이게 한다.
        /// 액자 안쪽 여백(테두리 두 겹)만큼 더한다.
        /// </summary>
        private static float PortraitFrameSize(float panelHeight)
        {
            const float source = 48f;
            float inset = Mathf.Max(2f, Mathf.Round(Ui.U(3f)));
            float wanted = panelHeight - Mathf.Round(Ui.U(20f)) - inset * 2f;
            float k = Mathf.Max(1f, Mathf.Round(wanted / source));
            return source * k + inset * 2f;
        }

        /// <summary>액자: 어두운 바탕, 말하는 사람 색의 은은한 빛과 테두리, 안에 초상화.</summary>
        private static void DrawPortrait(Rect frame, Sprite portrait, Color tint, float alpha, float bob)
        {
            float line = Mathf.Max(1f, Mathf.Round(Ui.U(1f)));
            float inset = Mathf.Max(2f, Mathf.Round(Ui.U(3f)));
            float radius = Ui.U(3f);
            Ui.Fill(new Rect(frame.x, frame.y + Ui.U(2f), frame.width, frame.height), Ui.Alpha(Ui.Ink, 0.6f * alpha), radius);
            Ui.Fill(frame, Ui.Alpha(new Color(0.03f, 0.02f, 0.06f, 1f), 0.96f * alpha), radius);
            Ui.Glow(new Rect(frame.x - frame.width * 0.1f, frame.y + frame.height * 0.15f, frame.width * 1.2f, frame.height * 1.1f), Ui.Alpha(tint, 0.22f * alpha));

            Rect inner = new Rect(frame.x + inset, frame.y + inset, frame.width - inset * 2f, frame.height - inset * 2f);
            Texture2D texture = portrait.texture;
            Rect source = portrait.textureRect;
            var uv = new Rect(source.x / texture.width, source.y / texture.height, source.width / texture.width, source.height / texture.height);
            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.BeginGroup(inner);
            GUI.DrawTextureWithTexCoords(new Rect(0f, -bob, inner.width, inner.height), texture, uv, true);
            GUI.EndGroup();
            GUI.color = previous;

            Ui.Border(frame, Ui.Alpha(tint, 0.85f * alpha), line, radius);
            Ui.Border(new Rect(frame.x + line * 2f, frame.y + line * 2f, frame.width - line * 4f, frame.height - line * 4f), Ui.Alpha(tint, 0.25f * alpha), line, radius * 0.5f);
        }
    }
}
