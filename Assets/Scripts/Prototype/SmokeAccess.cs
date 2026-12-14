using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 자동 테스트(SmokeRunner)가 게임 안을 들여다보고 움직이는 통로. 게임은 이것을 부르지 않는다.
    /// </summary>
    public sealed partial class PrototypeGame
    {
        internal int SmokeStage => _stage;
        internal int SmokeRoom => _room;
        internal StageLayout SmokeLayout => _layout;
        internal IList<Enemy> SmokeEnemies => _enemies;
        internal IList<Enemy> SmokeBosses => _bosses;
        internal bool SmokeIntroActive => _introActive;
        internal bool SmokeSceneRunning => SceneRunning;
        internal string SmokeSceneId => _sceneId;
        internal bool SmokeScenePending => _pendingScene != null;
        /// <summary>컷신에서 인물이 말하는 대사가 떠 있는지(장면 설명이 아니라).</summary>
        internal bool SmokeSpokenLine => SceneRunning && _lineActive && !string.IsNullOrEmpty(_lineSpeaker);
        /// <summary>대사든 장면 설명이든 글이 떠 있는지.</summary>
        internal bool SmokeAnyLine => SceneRunning && _lineActive;
        /// <summary>컷신이 뜬 뒤 지난 실제 시간(초).</summary>
        internal float SmokeSceneAge => SceneRunning ? Time.unscaledTime - _sceneOpenedAt : 0f;
        /// <summary>떠 있는 대사가 끝까지 써졌는지.</summary>
        internal bool SmokeLineComplete => _lineActive && LineVisibleChars() >= _lineText.Length;
        internal bool SmokeChoicesOpen => _choices != null;
        internal bool SmokeRunCleared => _runCleared;
        internal bool SmokeOnTitle => _menu == MenuScreen.Title;
        internal bool SmokeMenuOpen => _menu != MenuScreen.None;
        internal bool SmokeDoorOpen => _layout != null && _door != null && IsDoorOpen();
        internal Vector2 SmokeDoorFeet => _layout != null ? _layout.ExitPosition : Vector2.zero;
        internal bool SmokeHasAnchor => _anchor != null;
        internal bool SmokeAltarUsed => _altarUsed;
        internal bool SmokePuzzleSolved => _puzzleSolved;
        internal int SmokeShopItemCount => _shopItems.Count;
        internal int SmokePlateCount => _plates.Count;
        internal Camera SmokeCamera => _camera;

        internal int SmokeGold
        {
            get { return _gold; }
            set { _gold = value; }
        }

        internal int SmokeShards
        {
            get { return _shards; }
            set
            {
                _shards = value;
                MetaProgress.Shards = value;
            }
        }

        internal int SmokeSoldCount
        {
            get
            {
                int sold = 0;
                for (int i = 0; i < _shopItems.Count; i++)
                {
                    if (_shopItems[i].Sold) sold++;
                }
                return sold;
            }
        }

        internal Vector2 SmokeShopItemFeet(int index)
        {
            return index >= 0 && index < _shopItems.Count ? _shopItems[index].Position : Vector2.zero;
        }

        internal Vector2 SmokePlateFeet(int index)
        {
            return index >= 0 && index < _plates.Count ? _plates[index].Position : Vector2.zero;
        }

        internal void SmokeCloseMenu()
        {
            if (_menu != MenuScreen.None) CloseMenu();
        }

        internal void SmokeShowTitle()
        {
            ShowTitle();
        }

        /// <summary>메인 화면의 이어하기를 누른다. 이어하기가 없으면 false.</summary>
        internal bool SmokeContinueFromTitle()
        {
            int index = _titleItems.IndexOf(TitleItem.Continue);
            if (_menu != MenuScreen.Title || index < 0) return false;
            ActivateTitleItem(index);
            return true;
        }

        internal void SmokeOpenPauseMenu()
        {
            if (_menu == MenuScreen.None && CanOpenMenu()) OpenMenu();
        }

        internal void SmokeOpenKeyMenu()
        {
            if (_menu == MenuScreen.Pause) OpenKeyMenu(MenuScreen.Pause);
        }

        internal void SmokeEnterDifficultyDoor(int index)
        {
            _pendingDifficulty = index;
        }

        /// <summary>거점의 테스트 건너뛰기처럼 바로 stage-room을 만든다. room 0은 그 스테이지의 거점.</summary>
        internal void SmokeGoTo(int stage, int room)
        {
            if (_menu != MenuScreen.None) CloseMenu();
            _runCleared = false;
            _choices = null;
            Stats.MaxHealth = Mathf.Max(Stats.MaxHealth, new RunStats().MaxHealth + _difficulty.MaxHealthBonus);
            _stage = Mathf.Clamp(stage, 1, FinalStage);
            _room = Mathf.Clamp(room, 0, RoomsPerStage);
            BuildRoom(Stats.MaxHealth);
        }

        /// <summary>컷신이 끝나지 않을 때 건너뛰기 키를 누른 것처럼 끝낸다.</summary>
        internal void SmokeSkipScene()
        {
            if (SceneRunning) EndScene(true);
        }

        internal void SmokeRestart()
        {
            _restartRequested = true;
        }

        internal void SmokeChoose(int index)
        {
            if (_choices != null && index >= 0 && index < _choices.Count) Choose(index);
        }

        internal void SmokeInteract()
        {
            OnInteract();
        }

        /// <summary>방 안의 물건 수. 탄이나 효과가 쌓여 사라지지 않는지 볼 때 쓴다.</summary>
        internal int SmokeRoomObjectCount()
        {
            return _root != null ? _root.GetComponentsInChildren<Transform>(true).Length : 0;
        }
    }

    public sealed partial class Enemy
    {
        internal bool SmokeDead => _dead;
        internal bool SmokeDowned => _downed;
        internal string SmokeState => _state.ToString();
        internal float SmokeHealth => _health;

        /// <summary>체력을 MaxHealth의 ratio로 맞추고 단계 넘김을 확인한다. 막는 기믹은 건너뛴다.</summary>
        internal void SmokeSetHealth(float ratio)
        {
            if (_dead || _downed) return;
            float target = Mathf.Max(1f, MaxHealth * ratio);
            if (target >= _health) return;
            _health = target;
            CheckRaidPhases();
            UpdateHealthBar();
        }

        /// <summary>바로 쓰러뜨린다. 쌍둥이는 맞아서 쓰러질 때와 같은 길로 간다.</summary>
        internal void SmokeKill()
        {
            if (_dead || Kind == EnemyKind.Dummy) return;
            _health = 0f;
            if (TryGoDown()) return;
            Die();
        }
    }
}
