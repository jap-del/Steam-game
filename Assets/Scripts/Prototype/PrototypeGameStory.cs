using UnityEngine;
using UnityEngine.InputSystem;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 이야기 연출: 대화 컷신과 그림자 닻(체크포인트).
    ///
    /// 대화 컷신은 보스를 쓰러뜨렸을 때와 큰 사건(새 게임의 도입, 첫 거점)에만 나온다. 대본은 Story.cs에 있다.
    /// 나오는 동안 게임이 멈추고 화면 위아래에 검은 띠가 친다. 대사는 화면 아래 판에 한 글자씩 써지고,
    /// 점프, 공격, 상호작용, Space, Enter, 클릭으로 넘긴다(써지는 중이면 한 번에 다 보인다). Esc는 장면 전체를 건너뛴다.
    /// 장면마다 처음 볼 때만 나온다.
    ///
    /// 그림자 닻: 3-3의 태엽 기사를 쓰러뜨리면 같은 순간을 되풀이하게 하던 태엽이 더는 감기지 않는다.
    /// 그래서 그 뒤로는 쓰러져도 판의 처음으로 돌아가지 않고, 3-4 입구에 내려진 닻에서 다시 시작한다.
    /// 닻에 처음 닿은 때(그 방에 들어온 때)의 체력, 골드, 강화로 돌아간다. 걸린 시간과 그림자 조각은 이어진다.
    /// 닻은 판과 함께 저장되므로, 게임을 껐다가 이어해도 남는다(RunSave.cs). 판이 끝나면 지워진다.
    /// 나중에 4스테이지 이후가 생기면 스테이지마다 X-1과 X-4에도 닻이 내려진다.
    /// </summary>
    public sealed partial class PrototypeGame
    {
        /// <summary>보스를 쓰러뜨린 뒤 대화가 시작되기까지(초, 실제 시간). 쓰러지는 연출을 먼저 보여 준다.</summary>
        private const float DialogueDelayAfterBoss = 1.6f;
        /// <summary>방에 들어와서 대화가 시작되기까지(초, 실제 시간).</summary>
        private const float DialogueDelayOnEnter = 0.5f;
        private const float DialogueCharsPerSecond = 26f;
        /// <summary>대화가 뜬 직후에 누른 키는 받지 않는다. 공격하다가 그대로 넘겨 버리지 않게.</summary>
        private const float DialogueInputDelay = 0.35f;
        private const float DialogueBarSlide = 0.3f;
        /// <summary>3스테이지(멈춘 시계탑). 이 스테이지의 3-3을 넘으면 그림자 닻이 생긴다.</summary>
        private const int AnchorStartStage = 3;
        private const float NoticeLifetime = 2.6f;

        private static readonly Vector2 AnchorSize = new Vector2(1f, 1f);
        private static readonly Color AnchorColor = new Color(0.36f, 0.24f, 0.58f, 1f);
        private static readonly Color DialogueChildColor = new Color(0.78f, 0.66f, 1f, 1f);

        private DialogueLine[] _dialogue;
        private int _dialogueIndex;
        private float _dialogueLineAt;
        private float _dialogueOpenedAt;
        private int _dialogueEndFrame = -1;
        /// <summary>곧 시작할 대화. 보스가 쓰러지는 연출이 끝나기를 기다리는 중이다. 기다리는 동안에는 문이 열리지 않는다.</summary>
        private string _pendingDialogue;
        private float _pendingDialogueAt;
        /// <summary>지금 방의 그림자 닻. 닻이 없는 방이면 null.</summary>
        private SpriteRenderer _anchor;
        private Vector2 _anchorFeet;
        /// <summary>다시 시작하는 까닭이 플레이어가 쓰러진 것인지(다시 시작 키가 아니라).</summary>
        private bool _restartFromDeath;

        /// <summary>대화 컷신이 떠 있는지.</summary>
        private bool DialogueOpen => _dialogue != null;

        /// <summary>플레이어가 쓰러졌다. 그림자 닻이 있으면 닻에서, 없으면 판의 처음부터 다시 한다.</summary>
        public void OnPlayerDied()
        {
            _restartRequested = true;
            _restartFromDeath = true;
        }

        // ---- 대화 컷신 ----

        /// <summary>
        /// 아직 보지 않은 장면이면 delay초 뒤에 대화를 띄운다. 띄울 장면이 없거나 이미 본 장면이면 false.
        /// </summary>
        private bool QueueDialogue(string id, float delay)
        {
            if (Story.Get(id) == null || Story.Seen(id)) return false;
            _pendingDialogue = id;
            _pendingDialogueAt = Time.unscaledTime + delay;
            return true;
        }

        /// <summary>기다리던 대화를 띄울 때가 됐으면 띄운다. 띄웠으면 true.</summary>
        private bool UpdatePendingDialogue()
        {
            if (_pendingDialogue == null || Time.unscaledTime < _pendingDialogueAt) return false;
            string id = _pendingDialogue;
            _pendingDialogue = null;
            return StartDialogue(id);
        }

        private bool StartDialogue(string id)
        {
            DialogueLine[] lines = Story.Get(id);
            if (lines == null || lines.Length == 0) return false;

            _dialogue = lines;
            _dialogueIndex = 0;
            _dialogueOpenedAt = Time.unscaledTime;
            _dialogueLineAt = Time.unscaledTime;
            // 건너뛰어도 본 것으로 친다.
            Story.MarkSeen(id);
            Feel.CancelFreeze();
            Time.timeScale = 0f;
            return true;
        }

        private void UpdateDialogue()
        {
            float now = Time.unscaledTime;
            if (now - _dialogueOpenedAt < DialogueInputDelay) return;

            if (DialogueSkipPressed())
            {
                EndDialogue();
                return;
            }
            if (!DialogueAdvancePressed()) return;

            if (DialogueVisibleChars() < _dialogue[_dialogueIndex].Text.Length)
            {
                // 아직 써지는 중이면 한 번에 다 보여 준다.
                _dialogueLineAt = now - 1000f;
                return;
            }

            _dialogueIndex++;
            if (_dialogueIndex >= _dialogue.Length)
            {
                EndDialogue();
                return;
            }
            _dialogueLineAt = now;
            Sfx.Play(Sound.Tick, 0.5f);
        }

        private void EndDialogue()
        {
            _dialogue = null;
            _dialogueEndFrame = Time.frameCount;
            Time.timeScale = 1f;
        }

        /// <summary>지금 줄에서 보이는 글자 수.</summary>
        private int DialogueVisibleChars()
        {
            if (_dialogue == null) return 0;
            int length = _dialogue[_dialogueIndex].Text.Length;
            float since = Time.unscaledTime - _dialogueLineAt;
            return Mathf.Clamp(Mathf.FloorToInt(since * DialogueCharsPerSecond) + 1, 0, length);
        }

        private static bool DialogueAdvancePressed()
        {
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

        /// <summary>방의 보스를 모두 쓰러뜨렸다. 그 방의 장면이 있으면 쓰러지는 연출 뒤에 띄운다.</summary>
        private void OnBossesDefeated()
        {
            string id = Story.BossScene(_stage, _room);
            bool queued = QueueDialogue(id, DialogueDelayAfterBoss);
            // 이미 본 장면이라 대화가 없으면, 닻이 내려졌다는 것만 알려 준다.
            if (!queued && id == Story.ClockKnight && _player != null)
            {
                ShowNotice("그림자 닻이 내려졌다", Ui.Accent);
            }
        }

        /// <summary>방에 들어왔을 때 나오는 장면. 2스테이지 거점에 처음 들어오면 되찾은 사람들이 맞아 준다.</summary>
        private void QueueRoomDialogue()
        {
            if (_layout != null && _layout.Type == RoomType.Hub && _stage == 2)
            {
                QueueDialogue(Story.FirstHub, DialogueDelayOnEnter);
            }
        }

        /// <summary>방을 새로 만들 때 대화와 닻을 비운다.</summary>
        private void ResetStoryForRoom()
        {
            _dialogue = null;
            _pendingDialogue = null;
            _anchor = null;
        }

        // ---- 그림자 닻 ----

        /// <summary>지금 방에 그림자 닻이 내려지는지. 3-4, 그리고 앞으로 생길 4스테이지부터는 X-1과 X-4.</summary>
        private bool RoomHasAnchor()
        {
            if (_layout == null || _layout.Type == RoomType.Hub) return false;
            if (_stage == AnchorStartStage) return _room == 4;
            return _stage > AnchorStartStage && (_room == 1 || _room == 4);
        }

        /// <summary>
        /// 그림자 닻이 있는 방에 들어왔다. 입구에 닻을 세우고, 지금 상태를 닻으로 저장한다.
        /// 저장한 뒤에 불러야 한다(SaveRun과 같은 내용을 닻에도 적는다).
        /// </summary>
        private void PlaceAnchor(Transform parent, bool announce)
        {
            if (!RoomHasAnchor()) return;

            _anchorFeet = _layout.PlayerSpawn + Vector2.right * 1.8f;
            _anchor = PrototypeArt.CreateBox("ShadowAnchor", parent, FeetToCenter(_anchorFeet, AnchorSize), AnchorSize, AnchorColor, 2);
            PixelSprites.Dress(_anchor, "Gear", AnchorSize);

            RunSaveData data = BuildSaveData();
            if (data != null) RunSave.WriteCheckpoint(data);
            if (announce) ShowNotice("그림자 닻에 닿았다", Ui.Accent);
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

        private void DrawDialogue()
        {
            if (_dialogue == null) return;

            float now = Time.unscaledTime;
            float slide = Mathf.Clamp01((now - _dialogueOpenedAt) / DialogueBarSlide);
            float eased = 1f - (1f - slide) * (1f - slide);
            float bar = Mathf.Round(Screen.height * 0.1f * eased);
            float edge = Mathf.Max(1f, Mathf.Round(Ui.U(1f)));

            // 화면을 살짝 어둡게 하고, 위아래에 검은 띠를 친다.
            Ui.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.01f, 0f, 0.03f, 0.35f * eased));
            Ui.Fill(new Rect(0f, 0f, Screen.width, bar), Color.black);
            Ui.Fill(new Rect(0f, Screen.height - bar, Screen.width, bar), Color.black);
            Ui.Band(new Rect(0f, bar, Screen.width, edge), Ui.Alpha(Ui.Accent, 0.45f * eased));
            Ui.Band(new Rect(0f, Screen.height - bar - edge, Screen.width, edge), Ui.Alpha(Ui.Accent, 0.45f * eased));

            DialogueLine line = _dialogue[_dialogueIndex];
            int shown = DialogueVisibleChars();
            bool complete = shown >= line.Text.Length;
            string text = line.Text.Substring(0, shown);

            float width = Mathf.Round(Mathf.Min(Screen.width - Ui.U(40f), Ui.U(560f)));
            float height = Mathf.Round(Ui.U(84f));
            float rise = (1f - eased) * Ui.U(12f);
            var panel = new Rect(Mathf.Round((Screen.width - width) * 0.5f), Mathf.Round(Screen.height - bar - Ui.U(16f) - height + rise), width, height);
            Ui.Panel(panel, eased);

            float pad = Ui.U(16f);
            if (line.IsNarration)
            {
                // 장면 설명: 이름 없이 가운데에, 조금 흐린 글자로.
                var inner = new Rect(panel.x + pad, panel.y + Ui.U(8f), panel.width - pad * 2f, panel.height - Ui.U(16f));
                Ui.Label(inner, text, Ui.Style(11f, false, TextAnchor.MiddleCenter, true), Ui.Alpha(Ui.TextDim, eased), 1f);
            }
            else
            {
                bool child = line.Speaker == "아이";
                Color nameColor = child ? DialogueChildColor : Ui.Gold;
                GUIStyle nameStyle = Ui.Style(10f, true, TextAnchor.MiddleLeft);
                float nameWidth = Ui.Measure(line.Speaker, nameStyle).x + Ui.U(16f);
                var namePill = new Rect(Mathf.Round(panel.x + pad - Ui.U(6f)), Mathf.Round(panel.y - Ui.U(9f)), Mathf.Round(nameWidth), Mathf.Round(Ui.U(18f)));
                Ui.Pill(namePill, Ui.Alpha(Ui.Ink, 0.95f * eased), Ui.Alpha(nameColor, 0.9f * eased));
                Ui.Label(new Rect(namePill.x + Ui.U(8f), namePill.y, namePill.width - Ui.U(8f), namePill.height), line.Speaker, nameStyle, Ui.Alpha(nameColor, eased), 0f);

                var inner = new Rect(panel.x + pad, panel.y + Ui.U(18f), panel.width - pad * 2f, panel.height - Ui.U(26f));
                Ui.Label(inner, text, Ui.Style(12f, false, TextAnchor.UpperLeft, true), Ui.Alpha(Ui.TextColor, eased), 1f);
            }

            // 다 써지면 오른쪽 아래에 다음 표시가 깜빡인다.
            if (complete)
            {
                float blink = 0.55f + 0.45f * Mathf.Sin(now * 6f);
                Ui.Text(panel.xMax - Ui.U(12f), panel.yMax - Ui.U(8f), "▶", 8f, Ui.Alpha(Ui.Accent, blink * eased), true, TextAnchor.LowerRight);
            }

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
                float total = KeycapWidth("Space", keyHeight) + Ui.U(5f) + Ui.Measure(nextLabel, style).x + Ui.U(14f)
                    + KeycapWidth("Esc", keyHeight) + Ui.U(5f) + Ui.Measure(skipLabel, style).x;
                x -= total;
                x += Ui.Keycap(x, y, "Space", keyHeight, alpha) + Ui.U(5f);
                x += Ui.Text(x, y + keyHeight * 0.5f, nextLabel, 9f, Ui.Alpha(Ui.TextColor, alpha), false, TextAnchor.MiddleLeft) + Ui.U(14f);
                x += Ui.Keycap(x, y, "Esc", keyHeight, alpha) + Ui.U(5f);
                Ui.Text(x, y + keyHeight * 0.5f, skipLabel, 9f, Ui.Alpha(Ui.TextColor, alpha), false, TextAnchor.MiddleLeft);
            }
        }
    }
}
