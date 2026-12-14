using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 자동 테스트. 에디터의 Tools > Smoke Test(또는 명령줄 -executeMethod SteamGame.Tests.SmokeTest.Run)가 켠다.
    /// 봇이 1-1부터 6-6까지 모든 방을 지나간다. 전투방은 봇이 싸우고, 보스방은 봇이 싸운 뒤 체력을 단계마다 깎아
    /// 모든 단계와 기믹을 한 번씩 거치게 하고, 쓰러뜨려 컷신까지 본다. 상점, 제단, 퍼즐, 쓰러짐과 그림자 닻,
    /// 이어하기, 메뉴도 시험한다. 그동안 나온 오류와 예외, 실패한 확인을 SmokeResults/report.txt에 적는다.
    /// 저장(PlayerPrefs)을 지우고 시작하므로, 제품 이름에 SmokeTest가 들어간 복사본 프로젝트에서만 돈다.
    /// </summary>
    public sealed class SmokeRunner : MonoBehaviour
    {
        public const string ActiveKey = "SteamGame.SmokeTest.Active";
        public const string ExitKey = "SteamGame.SmokeTest.ExitWhenDone";
        public const string SpeedKey = "SteamGame.SmokeTest.Speed";
        public const string ProductMarker = "SmokeTest";

        private const float StepRealLimit = 300f;
        private const float TotalRealLimit = 60f * 60f;
        private const int MaxShots = 140;
        /// <summary>이미 찍은 컷신들. 컷신마다 한 장만 찍는다.</summary>
        private readonly HashSet<string> _sceneShots = new HashSet<string>();
        private float _sceneHoldSince = -1f;
        private float _sceneCompleteAt = -1f;

        private sealed class Issue
        {
            public string Type;
            public string Message;
            public string Stack;
            public string FirstStep;
            public int Count;
        }

        private sealed class Step
        {
            public string Name;
            public System.Func<IEnumerator> Body;
        }

        private sealed class StepStats
        {
            public string Name;
            public float RealSeconds;
            public int Frames;
            public int Hitches;
            public float WorstFrame;
            public string Result = "ok";
        }

        private readonly Dictionary<string, Issue> _issues = new Dictionary<string, Issue>();
        private readonly List<Issue> _issueOrder = new List<Issue>();
        private readonly Dictionary<string, Issue> _warnings = new Dictionary<string, Issue>();
        private readonly List<string> _failures = new List<string>();
        private readonly List<string> _notes = new List<string>();
        private readonly List<Step> _steps = new List<Step>();
        private readonly List<StepStats> _stepStats = new List<StepStats>();
        private readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();
        private readonly System.Random _random = new System.Random(20261207);

        private PrototypeGame _game;
        private string _outDir;
        private string _shotDir;
        private int _shotCount;
        private int _stepIndex = -1;
        private float _stepStartedAt;
        private float _startedAt;
        private StepStats _current;
        private string _where = "boot";
        private bool _finished;
        /// <summary>준비를 마쳤는지. 스크립트가 다시 불러와지면(도메인 리로드) false로 돌아가 진행 상태가 사라진 것을 안다.</summary>
        private bool _prepared;
        private bool _reloadLocked;
        private float _speed = 2f;
        private bool _exitWhenDone;
        private int _exitCode;

        // 봇
        private bool _botFight;
        private Vector2? _botGoal;
        private float _nextAttack;
        private float _nextJump;
        private float _jumpHoldUntil;
        private float _nextDash;
        private float _nextSwap;
        private float _nextAnchor;
        private float _nextDrop;
        private float _stuckSince;
        private float _lastBotX;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
#if UNITY_EDITOR
            if (!UnityEditor.SessionState.GetBool(ActiveKey, false)) return;
            UnityEditor.SessionState.SetBool(ActiveKey, false);
            var go = new GameObject("SmokeRunner");
            DontDestroyOnLoad(go);
            var runner = go.AddComponent<SmokeRunner>();
            runner._exitWhenDone = UnityEditor.SessionState.GetBool(ExitKey, false);
            runner._speed = Mathf.Clamp(UnityEditor.SessionState.GetFloat(SpeedKey, 2f), 0.5f, 4f);
            runner.Prepare();
#endif
        }

        private void Prepare()
        {
            _prepared = true;
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
#if UNITY_EDITOR
            // 테스트 도중에 스크립트를 다시 불러오면 진행 상태가 모두 사라진다. 끝날 때까지 막아 둔다.
            UnityEditor.EditorApplication.LockReloadAssemblies();
            _reloadLocked = true;
#endif
            _startedAt = Time.realtimeSinceStartup;
            _outDir = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", "SmokeResults");
            _shotDir = Path.Combine(_outDir, "shots");
            if (Directory.Exists(_shotDir)) Directory.Delete(_shotDir, true);
            Directory.CreateDirectory(_shotDir);

            if (!Application.productName.Contains(ProductMarker))
            {
                // 진짜 저장을 지우지 않도록, 복사본에서만 돈다.
                _failures.Add("Product name must contain '" + ProductMarker + "' (now '" + Application.productName + "'). Run the smoke test in a copy of the project.");
                Finish(3);
                return;
            }

            // 깨끗한 저장에서 시작한다(모든 컷신이 나오고, 이어하기 저장이 없다).
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            SmokeHooks.AutoDialogue = true;
            SmokeHooks.Immortal = true;
            SmokeHooks.Bot = Drive;
            BuildSteps();
            Debug.Log("[Smoke] start: " + _steps.Count + " steps, speed " + _speed + ", batch " + Application.isBatchMode);
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            SmokeHooks.Bot = null;
            SmokeHooks.AutoDialogue = false;
            SmokeHooks.HoldDialogue = false;
            SmokeHooks.Immortal = false;
        }

        // ---- 기록 ----

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (condition != null && condition.StartsWith("[Smoke]")) return;
            bool error = type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
            if (!error && type != LogType.Warning) return;

            string firstLine = FirstLine(stackTrace);
            string key = type + "|" + condition + "|" + firstLine;
            Dictionary<string, Issue> table = error ? _issues : _warnings;
            Issue issue;
            if (table.TryGetValue(key, out issue))
            {
                issue.Count++;
                return;
            }
            if (!error && table.Count >= 60) return;
            issue = new Issue { Type = type.ToString(), Message = condition, Stack = Trim(stackTrace, 1800), FirstStep = _where, Count = 1 };
            table.Add(key, issue);
            if (error)
            {
                _issueOrder.Add(issue);
                if (_current != null) _current.Result = "error";
            }
        }

        private static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int end = text.IndexOf('\n');
            return end < 0 ? text : text.Substring(0, end);
        }

        private static string Trim(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }

        private void Fail(string message)
        {
            string line = "[" + _where + "] " + message;
            _failures.Add(line);
            if (_current != null) _current.Result = "fail";
            Debug.Log("[Smoke] FAIL " + line);
        }

        private void Note(string message)
        {
            _notes.Add("[" + _where + "] " + message);
        }

        private void Check(bool condition, string message)
        {
            if (!condition) Fail(message);
        }

        /// <summary>
        /// 컷신마다 처음으로 인물이 말하는 대사에서 한 장 찍는다. 대사가 끝까지 써질 때까지 넘기지 않고 붙잡아 두어
        /// 초상화, 대사, 조명, 위쪽 제목이 모두 보이는 순간을 담는다. 보스전 도중에 나온 장면도 찍힌다.
        /// </summary>
        private void WatchScenes()
        {
            if (_game == null || !_game.SmokeSceneRunning)
            {
                SmokeHooks.HoldDialogue = false;
                _sceneHoldSince = -1f;
                return;
            }
            string id = _game.SmokeSceneId;
            // 인물의 대사가 없는 장면(마지막 보스)은 6초가 지난 뒤의 장면 설명에서 찍는다.
            bool line = _game.SmokeSpokenLine || (_game.SmokeAnyLine && _game.SmokeSceneAge > 6f);
            if (id == null || _sceneShots.Contains(id) || (!line && !SmokeHooks.HoldDialogue)) return;

            float now = Time.realtimeSinceStartup;
            if (!SmokeHooks.HoldDialogue)
            {
                SmokeHooks.HoldDialogue = true;
                _sceneHoldSince = now;
                _sceneCompleteAt = -1f;
            }
            if (_sceneCompleteAt < 0f && _game.SmokeLineComplete) _sceneCompleteAt = now;
            bool ready = _sceneCompleteAt >= 0f && now - _sceneCompleteAt >= 0.4f;
            if (!ready && now - _sceneHoldSince < 8f) return;

            _sceneShots.Add(id);
            if (!Application.isBatchMode && _shotCount < MaxShots)
            {
                _shotCount++;
                ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, _shotCount.ToString("00") + "_scene-" + id + ".png"));
            }
            SmokeHooks.HoldDialogue = false;
            _sceneHoldSince = -1f;
        }

        /// <summary>화면을 캡처한다. 캡처가 실제로 찍힐 때까지 몇 프레임 기다려, 바로 뒤의 순간이동이 찍히지 않게 한다.</summary>
        private IEnumerator Shot(string label)
        {
            if (Application.isBatchMode || _shotCount >= MaxShots) yield break;
            _shotCount++;
            string safe = label.Replace(' ', '_').Replace('/', '_').Replace(':', '_');
            ScreenCapture.CaptureScreenshot(Path.Combine(_shotDir, _shotCount.ToString("00") + "_" + safe + ".png"));
            yield return Frames(3);
        }

        // ---- 진행 ----

        private void Update()
        {
            if (_finished) return;
            if (!_prepared)
            {
                // 도중에 스크립트가 다시 불러와져 시험 목록과 기록이 사라졌다. 통과로 치지 않는다.
                _prepared = true;
                _where = "reload";
                Fail("Scripts were reloaded during the test (domain reload); the run state was lost.");
                Finish(1);
                return;
            }

            WatchScenes();

            // 게임이 원래 속도(1)로 돌 때만 빠르게 한다. 멈춤(0)과 타격 멈춤(작은 값)은 건드리지 않는다.
            if (_speed != 1f && Mathf.Approximately(Time.timeScale, 1f)) Time.timeScale = _speed;

            if (Time.realtimeSinceStartup - _startedAt > TotalRealLimit)
            {
                _where = "total";
                Fail("Smoke test took longer than " + TotalRealLimit + "s; stopped.");
                Finish(1);
                return;
            }

            if (_current != null)
            {
                float frame = Time.unscaledDeltaTime;
                _current.Frames++;
                if (frame > 0.1f) _current.Hitches++;
                if (frame > _current.WorstFrame && _current.Frames > 3) _current.WorstFrame = frame;
            }

            if (_stack.Count == 0)
            {
                NextStep();
                return;
            }

            if (Time.realtimeSinceStartup - _stepStartedAt > StepRealLimit)
            {
                Fail("Step took longer than " + StepRealLimit + "s; skipped the rest of it.");
                _stack.Clear();
                return;
            }

            // 단계 안의 기다림들을 차례로 돌린다. 테스트 쪽 예외는 그 단계만 끝내고 다음으로 간다.
            try
            {
                while (_stack.Count > 0)
                {
                    IEnumerator top = _stack.Peek();
                    if (!top.MoveNext())
                    {
                        _stack.Pop();
                        continue;
                    }
                    IEnumerator nested = top.Current as IEnumerator;
                    if (nested != null)
                    {
                        _stack.Push(nested);
                        continue;
                    }
                    break;
                }
            }
            catch (System.Exception exception)
            {
                Fail("Test step threw " + exception.GetType().Name + ": " + exception.Message + "\n" + Trim(exception.StackTrace, 1200));
                _stack.Clear();
            }
        }

        private void NextStep()
        {
            if (_current != null) _current.RealSeconds = Time.realtimeSinceStartup - _stepStartedAt;
            _stepIndex++;
            if (_stepIndex >= _steps.Count)
            {
                Finish(_issueOrder.Count > 0 || _failures.Count > 0 ? 1 : 0);
                return;
            }

            Step step = _steps[_stepIndex];
            _where = step.Name;
            _current = new StepStats { Name = step.Name };
            _stepStats.Add(_current);
            _stepStartedAt = Time.realtimeSinceStartup;
            _botFight = false;
            _botGoal = null;
            Debug.Log("[Smoke] step " + (_stepIndex + 1) + "/" + _steps.Count + ": " + step.Name);
            _stack.Push(step.Body());
        }

        private void Finish(int code)
        {
            if (_finished) return;
            _finished = true;
            if (code == 0 && (_steps.Count == 0 || _stepStats.Count < _steps.Count))
            {
                Fail("Only " + _stepStats.Count + " of " + _steps.Count + " steps ran.");
                code = 1;
            }
            _exitCode = code;
#if UNITY_EDITOR
            if (_reloadLocked)
            {
                _reloadLocked = false;
                UnityEditor.EditorApplication.UnlockReloadAssemblies();
            }
#endif
            SmokeHooks.Bot = null;
            Time.timeScale = 1f;
            WriteReport();
            Debug.Log("[Smoke] done: " + _issueOrder.Count + " errors, " + _failures.Count + " failed checks. Report: " + Path.Combine(_outDir, "report.txt"));
            StartCoroutine(ExitSoon());
        }

        private IEnumerator ExitSoon()
        {
            // 마지막 화면 캡처가 파일로 써질 틈을 준다.
            yield return new WaitForSecondsRealtime(1f);
#if UNITY_EDITOR
            if (_exitWhenDone) UnityEditor.EditorApplication.Exit(_exitCode);
            else UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        private void WriteReport()
        {
            var text = new StringBuilder();
            text.AppendLine("SMOKE TEST REPORT");
            text.AppendLine("Result: " + (_issueOrder.Count == 0 && _failures.Count == 0 ? "PASS" : "FAIL")
                + " (errors " + _issueOrder.Count + ", failed checks " + _failures.Count + ", warnings " + _warnings.Count + ")");
            text.AppendLine("Unity " + Application.unityVersion + ", batch " + Application.isBatchMode + ", speed " + _speed
                + ", real time " + Mathf.RoundToInt(Time.realtimeSinceStartup - _startedAt) + "s, steps run " + _stepStats.Count + "/" + _steps.Count
                + ", screenshots " + _shotCount + ", player saved from death " + SmokeHooks.SavedFromDeath + " times");
            text.AppendLine();

            text.AppendLine("== FAILED CHECKS ==");
            if (_failures.Count == 0) text.AppendLine("(none)");
            for (int i = 0; i < _failures.Count; i++) text.AppendLine("- " + _failures[i]);
            text.AppendLine();

            text.AppendLine("== ERRORS AND EXCEPTIONS (first step seen, count) ==");
            if (_issueOrder.Count == 0) text.AppendLine("(none)");
            for (int i = 0; i < _issueOrder.Count; i++)
            {
                Issue issue = _issueOrder[i];
                text.AppendLine("- [" + issue.FirstStep + "] x" + issue.Count + " " + issue.Type + ": " + issue.Message);
                text.AppendLine(Indent(issue.Stack));
            }
            text.AppendLine();

            text.AppendLine("== WARNINGS ==");
            if (_warnings.Count == 0) text.AppendLine("(none)");
            foreach (Issue issue in _warnings.Values)
            {
                text.AppendLine("- [" + issue.FirstStep + "] x" + issue.Count + " " + issue.Message);
            }
            text.AppendLine();

            text.AppendLine("== NOTES ==");
            for (int i = 0; i < _notes.Count; i++) text.AppendLine("- " + _notes[i]);
            text.AppendLine();

            text.AppendLine("== STEPS (result, real seconds, frames, frames over 100ms, worst frame ms) ==");
            for (int i = 0; i < _stepStats.Count; i++)
            {
                StepStats stats = _stepStats[i];
                text.AppendLine(stats.Name.PadRight(26) + stats.Result.PadRight(7) + stats.RealSeconds.ToString("0.0").PadLeft(7)
                    + stats.Frames.ToString().PadLeft(7) + stats.Hitches.ToString().PadLeft(5) + Mathf.RoundToInt(stats.WorstFrame * 1000f).ToString().PadLeft(7));
            }

            try
            {
                Directory.CreateDirectory(_outDir);
                File.WriteAllText(Path.Combine(_outDir, "report.txt"), text.ToString(), new UTF8Encoding(false));
            }
            catch (System.Exception exception)
            {
                Debug.Log("[Smoke] could not write report: " + exception.Message);
            }
            Debug.Log("[Smoke] REPORT\n" + text);
        }

        private static string Indent(string stack)
        {
            if (string.IsNullOrEmpty(stack)) return "    (no stack)";
            return "    " + stack.TrimEnd().Replace("\n", "\n    ");
        }

        // ---- 기다리기 ----

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Real(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        /// <summary>게임 시간으로 seconds가 지날 때까지. 게임이 멈춰 있으면 realCap초에서 그만둔다.</summary>
        private static IEnumerator Game(float seconds, float realCap)
        {
            float end = Time.time + seconds;
            float realEnd = Time.realtimeSinceStartup + realCap;
            while (Time.time < end && Time.realtimeSinceStartup < realEnd) yield return null;
        }

        private bool _waitOk;

        /// <summary>condition이 참이 될 때까지 기다린다. realCap초 안에 안 되면 _waitOk가 false.</summary>
        private IEnumerator Until(System.Func<bool> condition, float realCap)
        {
            float end = Time.realtimeSinceStartup + realCap;
            _waitOk = false;
            while (Time.realtimeSinceStartup < end)
            {
                if (condition())
                {
                    _waitOk = true;
                    yield break;
                }
                yield return null;
            }
            _waitOk = condition();
        }

        // ---- 봇 ----

        private float Rand(float min, float max)
        {
            return min + (float)_random.NextDouble() * (max - min);
        }

        private BotInput Drive(PlayerController player)
        {
            var input = new BotInput();
            if (!_botFight && !_botGoal.HasValue) return input;

            float now = Time.time;
            Vector2 position = player.Position;
            Vector2 target = position;
            bool hasTarget = false;
            if (_botGoal.HasValue)
            {
                target = _botGoal.Value;
                hasTarget = true;
            }
            else if (_game != null)
            {
                float best = float.MaxValue;
                IList<Enemy> enemies = _game.SmokeEnemies;
                for (int i = 0; i < enemies.Count; i++)
                {
                    Enemy enemy = enemies[i];
                    if (enemy == null || enemy.Kind == EnemyKind.Dummy) continue;
                    float distance = ((Vector2)enemy.transform.position - position).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        target = enemy.transform.position;
                        hasTarget = true;
                    }
                }
            }

            if (hasTarget)
            {
                float dx = target.x - position.x;
                float keep = _botGoal.HasValue ? 0.25f : 1.2f;
                if (Mathf.Abs(dx) > keep) input.Move = Mathf.Sign(dx);
                if (!_botGoal.HasValue && Mathf.Abs(dx) < 2.8f && Mathf.Abs(target.y - position.y) < 2.5f && now >= _nextAttack)
                {
                    input.Attack = true;
                    _nextAttack = now + Rand(0.3f, 0.45f);
                }
                if (target.y - position.y > 1.5f && now >= _nextJump) Jump(ref input, now);
            }

            // 막혀서 못 움직이면 뛴다.
            if (Mathf.Abs(position.x - _lastBotX) > 0.05f || Mathf.Abs(input.Move) < 0.01f) _stuckSince = now;
            _lastBotX = position.x;
            if (now - _stuckSince > 0.5f && now >= _nextJump) Jump(ref input, now);

            if (_botFight)
            {
                if (now >= _nextJump) Jump(ref input, now);
                if (now >= _nextDash)
                {
                    input.Dash = true;
                    _nextDash = now + Rand(2f, 4f);
                }
                if (now >= _nextSwap)
                {
                    input.Swap = true;
                    _nextSwap = now + Rand(3f, 6f);
                }
                if (now >= _nextAnchor)
                {
                    input.Anchor = true;
                    _nextAnchor = now + Rand(10.5f, 14f);
                }
                if (now >= _nextDrop && !input.Jump)
                {
                    // 아래 + 점프로 발판 아래로 내려가 본다.
                    input.Down = true;
                    input.Jump = true;
                    _nextDrop = now + Rand(6f, 9f);
                }
            }
            input.JumpHeld = input.Jump || now < _jumpHoldUntil;
            return input;
        }

        private void Jump(ref BotInput input, float now)
        {
            input.Jump = true;
            _jumpHoldUntil = now + Rand(0.1f, 0.35f);
            _nextJump = now + Rand(0.9f, 2.2f);
        }

        // ---- 시험 목록 ----

        private void BuildSteps()
        {
            Add("boot", BootStep);
            Add("title-and-menus", TitleStep);
            Add("difficulty-door-intro", IntroStep);
            for (int stage = 1; stage <= PrototypeGame.FinalStage; stage++)
            {
                for (int room = stage == 1 ? 1 : 0; room <= PrototypeGame.RoomsPerStage; room++)
                {
                    int s = stage;
                    int r = room;
                    Add(s + "-" + r, () => RoomStep(s, r));
                }
            }
            Add("run-clear", ClearStep);
            Add("death-returns-to-anchor", AnchorDeathStep);
            Add("death-before-anchor", EarlyDeathStep);
            Add("save-and-continue", ContinueStep);
            Add("boss-again-scene-seen", SeenSceneStep);
        }

        private void Add(string name, System.Func<IEnumerator> body)
        {
            _steps.Add(new Step { Name = name, Body = body });
        }

        private IEnumerator BootStep()
        {
            yield return Until(() => PrototypeGame.Current != null, 20f);
            _game = PrototypeGame.Current;
            if (_game == null)
            {
                Fail("PrototypeGame did not start in SampleScene.");
                _steps.RemoveRange(_stepIndex + 1, _steps.Count - _stepIndex - 1);
                yield break;
            }
            yield return Until(() => _game.SmokeOnTitle, 10f);
            Check(_waitOk, "Title screen did not appear.");
            CheckArt();
            yield return Real(1f);
            yield return Shot("title");
        }

        /// <summary>보스 그림과 음악 파일이 모두 있는지.</summary>
        private void CheckArt()
        {
            EnemyKind[] kinds = (EnemyKind[])System.Enum.GetValues(typeof(EnemyKind));
            for (int i = 0; i < kinds.Length; i++)
            {
                string name = kinds[i].ToString();
                if (name == "Dummy") continue;
                if (ArtCatalog.Find(name) != null && ArtLibrary.Get(name) == null) Fail("Art sheet listed but not loaded: " + name);
                if (ArtCatalog.Find(name) == null) Note("No art sheet for enemy kind " + name + " (uses fallback)");
            }
            MusicTrack[] tracks = (MusicTrack[])System.Enum.GetValues(typeof(MusicTrack));
            for (int i = 0; i < tracks.Length; i++)
            {
                if (tracks[i] == MusicTrack.None || tracks[i] == MusicTrack.Boss) continue;
                if (Resources.Load<AudioClip>("Audio/Music_" + tracks[i]) == null) Fail("Music file missing: Music_" + tracks[i]);
            }
        }

        private IEnumerator TitleStep()
        {
            _game.SmokeCloseMenu();
            yield return Frames(3);
            Check(!_game.SmokeMenuOpen, "Title did not close.");
            Check(_game.SmokeStage == 1 && _game.SmokeRoom == 0, "Not in the first hub after the title.");
            _botGoal = _game.SmokeLayout.PlayerSpawn + Vector2.right * 4f;
            yield return Game(2f, 6f);
            _botGoal = null;
            yield return Shot("hub1");

            _game.SmokeOpenPauseMenu();
            yield return Real(0.6f);
            Check(_game.SmokeMenuOpen, "Pause menu did not open.");
            yield return Shot("pause");
            _game.SmokeOpenKeyMenu();
            yield return Real(0.6f);
            yield return Shot("keys");
            _game.SmokeCloseMenu();
            yield return Frames(3);
            Check(!_game.SmokeMenuOpen, "Pause menu did not close.");
        }

        private IEnumerator IntroStep()
        {
            _game.SmokeEnterDifficultyDoor(1);
            yield return Until(() => _game.SmokeSceneRunning || _game.SmokeRoom == 1, 5f);
            Check(_waitOk, "Difficulty door did nothing.");
            if (_game.SmokeSceneRunning)
            {
                yield return Real(2.5f);
                yield return Shot("intro-scene");
                yield return Until(() => !_game.SmokeSceneRunning, 150f);
                if (!_waitOk)
                {
                    Fail("Intro cutscene did not finish in 150s.");
                    _game.SmokeSkipScene();
                }
            }
            else
            {
                Fail("Intro cutscene did not play on a fresh save.");
            }
            yield return Until(() => _game.SmokeStage == 1 && _game.SmokeRoom == 1, 5f);
            Check(_waitOk, "Did not reach 1-1 after the intro (now " + _game.SmokeStage + "-" + _game.SmokeRoom + ").");
        }

        private IEnumerator RoomStep(int stage, int room)
        {
            if (_game.SmokeRunCleared || _game.SmokeStage != stage || _game.SmokeRoom != room)
            {
                Note("Jumped to " + stage + "-" + room + " (was " + _game.SmokeStage + "-" + _game.SmokeRoom + ")");
                _game.SmokeGoTo(stage, room);
                yield return Frames(2);
            }

            StageLayout layout = _game.SmokeLayout;
            RoomType type = layout.Type;
            _where = stage + "-" + room + " " + type;
            _current.Name = _where;
            int objectsAtStart = _game.SmokeRoomObjectCount();

            bool bossRoom = _game.SmokeBosses.Count > 0;
            if (bossRoom)
            {
                Check(_game.SmokeIntroActive, "Boss intro did not start.");
                // 보스 이름이 뜬 순간을 찍는다.
                yield return Real(2.1f);
                yield return Shot(stage + "-" + room + "_intro");
                yield return Until(() => !_game.SmokeIntroActive, 10f);
                Check(_waitOk, "Boss intro did not end within 10s.");
            }

            // 2스테이지 거점에 처음 오면 사람들이 맞아 주는 장면이 나온다.
            if (type == RoomType.Hub && stage == 2) yield return WaitScene(Story.FirstHub, true, "first hub scene");
            // 4스테이지 마을에 처음 오면 아이가 태엽 열쇠를 꽂아 그림자 닻을 내리는 장면이 나온다.
            if (type == RoomType.Hub && stage == 4)
            {
                yield return WaitScene(Story.AnchorHub, true, "anchor village scene");
                Check(_game.SmokeHasAnchor, "The stage 4 village has no shadow anchor.");
            }
            else if (_game.SmokeHasAnchor)
            {
                Fail("Shadow anchor in " + stage + "-" + room + " (it belongs only to the stage 4 village).");
            }

            yield return Game(1.5f, 6f);
            CheckSanity(layout, "after 1.5s");
            if (!bossRoom) yield return Shot(stage + "-" + room + "_" + type);

            switch (type)
            {
                case RoomType.Hub: yield return HubRoom(stage); break;
                case RoomType.Shop: yield return ShopRoom(); break;
                case RoomType.Puzzle: yield return PuzzleRoom(); break;
                case RoomType.MidBoss:
                case RoomType.Boss: yield return BossRoom(stage, room); break;
                default: yield return MobRoom(layout); break;
            }

            int objects = _game.SmokeRoomObjectCount();
            if (objects > objectsAtStart + 600) Fail("Room objects piled up: " + objectsAtStart + " -> " + objects);
            yield return Leave(stage, room);
        }

        /// <summary>플레이어와 적이 방 밖으로 떨어지거나 빠져나가지 않았는지.</summary>
        private void CheckSanity(StageLayout layout, string when)
        {
            PlayerController player = _game.Player;
            if (player == null)
            {
                Fail("No player " + when);
                return;
            }
            Vector2 p = player.Position;
            // 구덩이에 빠지면 KillY 아래에서 되돌려 놓으므로, 떨어지는 중인 자리는 실패로 치지 않는다.
            if (p.y < StageBuilder.KillY - 4f || p.x < -3f || p.x > layout.Width + 3f) Fail("Player outside the room " + when + ": " + p);

            IList<Enemy> enemies = _game.SmokeEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (enemy == null) continue;
                Vector2 e = enemy.transform.position;
                if (e.y < StageBuilder.KillY - 4f || e.x < -3f || e.x > layout.Width + 3f)
                {
                    Fail("Enemy " + enemy.Kind + " outside the room " + when + ": " + e);
                }
            }
        }

        private IEnumerator MobRoom(StageLayout layout)
        {
            int start = _game.SmokeEnemies.Count;
            Check(start > 0, "Mob room has no enemies.");
            _botFight = true;
            float end = Time.time + 18f;
            float realEnd = Time.realtimeSinceStartup + 40f;
            float sanityAt = Time.time + 6f;
            while (Time.time < end && Time.realtimeSinceStartup < realEnd && CountFoes() > 0)
            {
                if (Time.time >= sanityAt)
                {
                    sanityAt = float.MaxValue;
                    CheckSanity(layout, "after 6s of fighting");
                }
                yield return null;
            }
            _botFight = false;
            int left = CountFoes();
            Note("bot cleared " + (start - left) + "/" + start + " enemies by itself");
            if (_game.SmokeRoom == 1 && !_game.SmokeDoorOpen)
            {
                // 스테이지마다 한 번, 창살로 잠긴 문을 가까이에서 찍는다. 살아 있는 적에게 맞지 않도록 시간을 멈추고 찍은 뒤
                // 플레이어를 제자리로 돌려놓는다. 카메라는 실제 시간으로 움직이므로 멈춰 있어도 따라간다.
                Vector2 door = _game.SmokeDoorFeet;
                Vector2 back = _game.Player.Position;
                float scale = Time.timeScale;
                Time.timeScale = 0f;
                _game.Player.SmokeTeleport(door + new Vector2(-3f, PlayerController.BodySize.y * 0.5f + 0.05f));
                yield return Real(0.8f);
                yield return Shot("door-closed-" + _game.SmokeStage);
                _game.Player.SmokeTeleport(back);
                yield return Real(0.5f);
                Time.timeScale = scale;
            }
            KillAll();
            yield return Game(1f, 4f);
            Check(_game.SmokeEnemies.Count == 0, "Enemies left after killing all: " + _game.SmokeEnemies.Count);
            Check(_game.SmokeDoorOpen, "Door did not open after the room was cleared.");
            if (_game.SmokeRoom == 1)
            {
                // 스테이지마다 한 번, 창살이 걷히고 빛나는 문을 가까이에서 찍는다(닿지는 않게 조금 떨어져 선다).
                Vector2 door = _game.SmokeDoorFeet;
                _game.Player.SmokeTeleport(door + new Vector2(-3f, PlayerController.BodySize.y * 0.5f + 0.05f));
                yield return Real(1.2f);
                yield return Shot("door-" + _game.SmokeStage);
            }
        }

        private int CountFoes()
        {
            int count = 0;
            IList<Enemy> enemies = _game.SmokeEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                if (enemies[i] != null && enemies[i].Kind != EnemyKind.Dummy) count++;
            }
            return count;
        }

        private void KillAll()
        {
            var copy = new List<Enemy>(_game.SmokeEnemies);
            for (int i = 0; i < copy.Count; i++)
            {
                if (copy[i] != null) copy[i].SmokeKill();
            }
        }

        private IEnumerator ShopRoom()
        {
            int items = _game.SmokeShopItemCount;
            Check(items >= 2, "Shop has " + items + " items.");
            _game.SmokeGold = 500;
            _game.SmokeShards = Mathf.Max(_game.SmokeShards, 50);
            for (int i = 0; i < items; i++)
            {
                int sold = _game.SmokeSoldCount;
                Vector2 feet = _game.SmokeShopItemFeet(i);
                _game.Player.SmokeTeleport(feet + new Vector2(0f, PlayerController.BodySize.y * 0.5f + 0.05f));
                yield return Frames(3);
                _game.SmokeInteract();
                yield return Frames(2);
                Check(_game.SmokeSoldCount == sold + 1, "Could not buy shop item " + i + ".");
            }
            yield return Shot("shop-bought");
        }

        private IEnumerator PuzzleRoom()
        {
            int plates = _game.SmokePlateCount;
            Check(plates == 2, "Puzzle room has " + plates + " plates.");
            if (plates < 2) yield break;

            // 두 번째 발판에 서 있다가 첫 발판으로 옮겨 가면, 2초 늦은 분신이 두 번째 발판에 남는다.
            PlayerController player = _game.Player;
            Vector2 lift = new Vector2(0f, PlayerController.BodySize.y * 0.5f + 0.05f);
            player.SmokeTeleport(_game.SmokePlateFeet(1) + lift);
            yield return Game(2.6f, 8f);
            player.SmokeTeleport(_game.SmokePlateFeet(0) + lift);
            yield return Until(() => _game.SmokePuzzleSolved, 4f);
            Check(_waitOk, "Puzzle was not solved by standing on one plate while the shadow stood on the other.");
            // 순간이동한 플레이어를 카메라가 따라잡을 틈을 준다.
            yield return Real(0.6f);
            yield return Shot("puzzle");
        }

        private IEnumerator HubRoom(int stage)
        {
            StageLayout layout = _game.SmokeLayout;
            Check(layout.HasAltar == (stage >= 2), "Altar " + (layout.HasAltar ? "present" : "missing") + " in stage " + stage + " hub.");
            if (layout.HasAltar)
            {
                _game.SmokeShards = Mathf.Max(_game.SmokeShards, 50);
                _game.Player.SmokeTeleport(layout.Altar + new Vector2(0f, PlayerController.BodySize.y * 0.5f + 0.05f));
                yield return Frames(3);
                _game.SmokeInteract();
                yield return Frames(2);
                Check(_game.SmokeChoicesOpen, "Altar did not open the upgrade choice.");
                if (_game.SmokeChoicesOpen)
                {
                    yield return Real(0.5f);
                    yield return Shot("altar-" + stage);
                    _game.SmokeChoose(0);
                    yield return Frames(2);
                    Check(_game.SmokeAltarUsed && !_game.SmokeChoicesOpen, "Choosing an altar upgrade did not work.");
                    if (stage == 4)
                    {
                        RunSaveData anchor = RunSave.LoadCheckpoint();
                        Check(anchor != null && anchor.Stage == 4 && anchor.Room == 0 && anchor.AltarUsed,
                            "The anchor checkpoint did not keep the altar upgrade taken in the stage 4 village.");
                    }
                }
            }
        }

        private IEnumerator BossRoom(int stage, int room)
        {
            var bosses = new List<Enemy>(_game.SmokeBosses);
            Check(bosses.Count > 0, "Boss room has no boss.");
            if (bosses.Count == 0) yield break;
            string names = "";
            for (int i = 0; i < bosses.Count; i++) names += (i > 0 ? "+" : "") + bosses[i].Kind;
            _where = stage + "-" + room + " " + names;
            _current.Name = _where;

            // 봇이 그냥 싸운다. 보스의 공격 패턴이 여러 번 나온다.
            _botFight = true;
            yield return Game(16f, 45f);
            float health = 0f;
            for (int i = 0; i < bosses.Count; i++) if (bosses[i] != null) health += bosses[i].HealthRatio;
            Note(names + " health after 16s of bot fighting: " + Mathf.RoundToInt(100f * health / bosses.Count) + "%");
            yield return Shot(stage + "-" + room + "_fight");

            // 체력을 단계마다 깎아 모든 단계와 기믹을 거친다.
            float[] steps = { 0.8f, 0.62f, 0.45f, 0.3f, 0.15f, 0.05f };
            for (int s = 0; s < steps.Length; s++)
            {
                for (int i = 0; i < bosses.Count; i++)
                {
                    if (bosses[i] != null && !bosses[i].SmokeDead) bosses[i].SmokeSetHealth(steps[s]);
                }
                yield return Game(5f, 15f);
                CheckSanity(_game.SmokeLayout, "at " + Mathf.RoundToInt(steps[s] * 100f) + "% health");
                if (s == 3 && _game.SmokeBosses.Count > 0) yield return Shot(stage + "-" + room + "_late");
            }
            _botFight = false;

            string id = Story.BossScene(stage, room);
            bool expectScene = Story.Has(id) && !Story.Seen(id);
            KillAll();
            yield return Frames(2);
            Check(_game.SmokeBosses.Count == 0, "Bosses still alive after killing them.");
            // 보스가 쓰러지는 순간의 빛살(두 곳만 찍는다).
            if (room == 6 && (stage == 1 || stage == 4))
            {
                yield return Real(0.45f);
                yield return Shot("boss-down-" + stage);
            }
            yield return WaitScene(id, expectScene, "boss scene " + id);
            if (expectScene) Check(Story.Seen(id), "Scene " + id + " was not marked as seen.");
            yield return Until(() => _game.SmokeDoorOpen, 5f);
            Check(_waitOk, "Door did not open after the boss died.");
        }

        /// <summary>
        /// 장면 id가 나와서 끝날 때까지 기다린다. 벌써 나와서 끝났으면 그대로 넘어간다.
        /// expect가 아니면 장면이 나오지 않는지 본다.
        /// </summary>
        private IEnumerator WaitScene(string sceneId, bool expect, string what)
        {
            if (!expect)
            {
                yield return Until(() => _game.SmokeSceneRunning, 4f);
                if (_waitOk) Fail("Unexpected cutscene " + _game.SmokeSceneId + " (" + what + ").");
                else yield break;
            }
            else
            {
                yield return Until(() => _game.SmokeSceneRunning || Story.Seen(sceneId), 12f);
                if (!_game.SmokeSceneRunning)
                {
                    if (!Story.Seen(sceneId)) Fail("Cutscene " + sceneId + " did not start (" + what + ").");
                    yield break;
                }
            }
            // 장면 사진은 WatchScenes가 첫 대사에서 찍는다.
            string id = _game.SmokeSceneId;
            yield return Until(() => !_game.SmokeSceneRunning, 150f);
            if (!_waitOk)
            {
                Fail("Cutscene " + id + " did not finish in 150s.");
                _game.SmokeSkipScene();
            }
            yield return Frames(3);
        }

        private IEnumerator Leave(int stage, int room)
        {
            StageLayout layout = _game.SmokeLayout;
            if (!layout.HasExit) yield break;
            yield return Until(() => _game.SmokeDoorOpen, 3f);
            if (!_waitOk)
            {
                Fail("Door is still closed when trying to leave.");
                yield break;
            }

            Vector2 feet = _game.SmokeDoorFeet;
            _game.Player.SmokeTeleport(feet + new Vector2(0f, PlayerController.BodySize.y * 0.5f + 0.05f));
            yield return Until(() => _game.SmokeRunCleared || _game.SmokeStage != stage || _game.SmokeRoom != room, 5f);
            Check(_waitOk, "Standing in the open door did not leave the room.");

            int nextStage = room < PrototypeGame.RoomsPerStage ? stage : stage + 1;
            int nextRoom = room < PrototypeGame.RoomsPerStage ? room + 1 : 0;
            if (_waitOk && !_game.SmokeRunCleared)
            {
                Check(_game.SmokeStage == nextStage && _game.SmokeRoom == nextRoom,
                    "Left to " + _game.SmokeStage + "-" + _game.SmokeRoom + " instead of " + nextStage + "-" + nextRoom + ".");
            }
        }

        private IEnumerator ClearStep()
        {
            Check(_game.SmokeRunCleared, "Leaving 6-6 did not clear the run.");
            if (_game.SmokeRunCleared)
            {
                yield return Real(1.5f);
                yield return Shot("run-clear");
            }
            _game.SmokeRestart();
            yield return Until(() => !_game.SmokeRunCleared && _game.SmokeStage == 1 && _game.SmokeRoom == 0, 5f);
            Check(_waitOk, "Restart after the clear did not go back to the first hub.");
            Check(RunSave.Load() == null, "A run save is still there after the clear.");
        }

        private IEnumerator AnchorDeathStep()
        {
            // 그림자 닻은 4스테이지 마을 하나뿐이다. 5스테이지, 6스테이지 마을에 들어가도 닻은 4스테이지에 남는다.
            RunSave.Delete();
            _game.SmokeGoTo(4, 0);
            yield return WaitIntroAndFrames();
            Check(_game.SmokeHasAnchor, "The stage 4 village has no shadow anchor.");
            RunSaveData anchor = RunSave.LoadCheckpoint();
            Check(anchor != null && anchor.Stage == 4 && anchor.Room == 0, "Entering the stage 4 village did not write the anchor checkpoint.");
            _game.SmokeGoTo(5, 0);
            yield return WaitIntroAndFrames();
            _game.SmokeGoTo(6, 1);
            yield return WaitIntroAndFrames();
            anchor = RunSave.LoadCheckpoint();
            Check(anchor != null && anchor.Stage == 4 && anchor.Room == 0, "The anchor checkpoint moved away from the stage 4 village.");
            yield return Die();
            yield return Until(() => _game.SmokeStage == 4 && _game.SmokeRoom == 0 && _game.Player != null && _game.Player.Health > 0, 6f);
            Check(_waitOk, "Dying in 6-1 did not return to the anchor in the stage 4 village (now " + _game.SmokeStage + "-" + _game.SmokeRoom + ").");
            yield return Real(1f);
            yield return Shot("back-at-anchor");
        }

        private IEnumerator EarlyDeathStep()
        {
            // 4스테이지 마을 전(3-3을 넘었어도)에 쓰러지면 첫 거점에서 처음부터 한다.
            RunSave.Delete();
            _game.SmokeGoTo(3, 5);
            yield return WaitIntroAndFrames();
            Check(RunSave.LoadCheckpoint() == null, "There is an anchor checkpoint before the stage 4 village.");
            yield return Die();
            yield return Until(() => _game.SmokeStage == 1 && _game.SmokeRoom == 0 && _game.Player != null, 6f);
            Check(_waitOk, "Dying in 3-5 did not restart at the first hub (now " + _game.SmokeStage + "-" + _game.SmokeRoom + ").");
        }

        private IEnumerator Die()
        {
            SmokeHooks.Immortal = false;
            PlayerController player = _game.Player;
            for (int i = 0; i < 20 && player != null && player.Health > 0; i++)
            {
                player.TakeDamage(99, player.Position.x - 1f, true);
                yield return null;
            }
            yield return Frames(3);
            SmokeHooks.Immortal = true;
        }

        private IEnumerator ContinueStep()
        {
            _game.SmokeGoTo(2, 4);
            yield return WaitIntroAndFrames();
            Check(RunSave.Load() != null, "Entering 2-4 did not save the run.");
            _game.SmokeShowTitle();
            yield return Real(0.8f);
            yield return Shot("title-with-continue");
            Check(_game.SmokeContinueFromTitle(), "Title has no Continue item although a run is saved.");
            yield return Frames(3);
            Check(!_game.SmokeMenuOpen && _game.SmokeStage == 2 && _game.SmokeRoom == 4, "Continue did not bring back 2-4 (now " + _game.SmokeStage + "-" + _game.SmokeRoom + ").");
        }

        private IEnumerator SeenSceneStep()
        {
            // 이미 본 장면은 다시 나오지 않고, 문이 바로 열려야 한다.
            _game.SmokeGoTo(3, 3);
            yield return WaitIntroAndFrames();
            yield return Game(1f, 4f);
            KillAll();
            yield return WaitScene(Story.ClockKnight, false, "3-3 again");
            yield return Until(() => _game.SmokeDoorOpen, 5f);
            Check(_waitOk, "Door did not open after beating an already-seen boss.");
        }

        private IEnumerator WaitIntroAndFrames()
        {
            yield return Frames(2);
            yield return Until(() => !_game.SmokeIntroActive && !_game.SmokeSceneRunning, 12f);
            yield return Frames(2);
        }
    }
}
