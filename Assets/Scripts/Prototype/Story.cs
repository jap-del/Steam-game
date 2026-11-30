using System.Collections.Generic;
using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>대화 컷신의 한 줄. Speaker가 비어 있으면 누가 말하는 게 아니라 장면을 설명하는 글이다.</summary>
    public readonly struct DialogueLine
    {
        public readonly string Speaker;
        public readonly string Text;

        public DialogueLine(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }

        public bool IsNarration => string.IsNullOrEmpty(Speaker);
    }

    /// <summary>
    /// 이야기의 대화 컷신 대본. 보스를 쓰러뜨렸을 때와 큰 사건이 있을 때만 나온다.
    /// 그림자(분신)는 끝까지 말을 하지 않고, 동작으로만 대답한다. 그 대답은 언제나 2초 늦다.
    /// 장면마다 처음 볼 때만 나오고, 본 장면은 PlayerPrefs에 적어 둔다(거점에서 저장을 지우면 다시 나온다).
    /// 대본 원본은 스토리 설정 문서의 "컷신 대화 대본"이다. 대사를 고칠 때는 여기만 바꾸면 된다.
    /// </summary>
    public static class Story
    {
        /// <summary>새 게임을 시작해 1-1에 들어갈 때.</summary>
        public const string Intro = "intro";
        /// <summary>1-6 다음, 2스테이지 거점에 처음 들어갈 때.</summary>
        public const string FirstHub = "hub-2";
        /// <summary>3-3 태엽 기사를 쓰러뜨렸을 때. 이 장면 뒤로 그림자 닻이 생긴다.</summary>
        public const string ClockKnight = "3-3";

        private const string SeenPrefix = "story.seen.";

        private const string Child = "아이";
        private const string Elder = "마을 노인";

        private static readonly Dictionary<string, DialogueLine[]> Scenes = new Dictionary<string, DialogueLine[]>
        {
            {
                Intro, new[]
                {
                    N("한낮의 마을. 아이 발밑에 처음 보는 검은 얼룩이 있다."),
                    L(Child, "...이게 뭐야?"),
                    N("아이가 손을 흔든다. 2초 뒤, 얼룩도 손을 흔든다."),
                    L(Elder, "그림자... 십 년이 넘도록 못 본 것이로구나."),
                    N("성채의 종이 울리고 빛의 병사들이 마을로 내려온다."),
                    L(Elder, "놈들이 그걸 가지러 올 게다. 뛰어라!"),
                    N("아이는 그림자와 함께, 병사들이 내려온 길을 거슬러 무너진 성채로 향한다."),
                }
            },
            {
                "1-3", new[]
                {
                    L("성채의 문지기", "...내 그림자는... 어디에..."),
                    N("아이가 숨을 몰아쉬며 그림자를 돌아본다. 손바닥을 들어 보인다."),
                    N("2초 뒤, 그림자가 손바닥을 맞댄다."),
                    L(Child, "...늦었어."),
                    N("아이가 웃는다."),
                }
            },
            {
                "1-6", new[]
                {
                    L("봉인의 수호자", "또 해의 아이가 왔구나."),
                    L(Child, "해의 아이? 그게 무슨..."),
                    L("봉인의 수호자", "이번엔... 내려놓거라."),
                    N("봉인이 깨지고 수많은 그림자 조각이 하늘로 흩어진다. 몇 조각이 아이의 그림자에 스며들어 그림자가 조금 짙어진다."),
                    N("아이가 손바닥을 든다. 2초 뒤, 그림자가 손을 맞댄다."),
                }
            },
            {
                FirstHub, new[]
                {
                    N("그림자를 되찾은 사람들이 그늘 아래 모여 있다."),
                    L("되찾은 사람", "내 그림자가 돌아왔어. 고맙다, 꼬마야. 그리고 너도."),
                    N("그 사람이 그림자에게 고개를 숙인다. 2초 뒤, 그림자도 고개를 숙인다."),
                }
            },
            {
                "2-3", new[]
                {
                    L("달의 수문장", "드디어... 그림자를 봤구나."),
                    L("해의 수문장", "누이를 묶은 건 내가 아니다. 군주다."),
                    L("달의 수문장", "가거라. 해가 지는 걸, 나도 다시 보고 싶구나."),
                    N("아이가 손바닥을 든다. 2초 뒤, 그림자가 손을 맞댄다."),
                }
            },
            {
                "2-6", new[]
                {
                    L("백광의 군주", "해는 지지 않는다. 내가 아니라, 네가 빛나는 한."),
                    N("군주가 쓰러진다. 아이가 손바닥을 들고, 2초 뒤 그림자가 손을 맞댄다."),
                    N("아이가 하늘을 올려다본다. 해는 그대로다."),
                    L(Child, "왜... 왜 안 져?"),
                    N("멀리 멈춘 시계탑이 보인다. 2초 뒤, 그림자가 그쪽을 가리킨다."),
                }
            },
            {
                ClockKnight, new[]
                {
                    L("태엽 기사", "태엽이... 풀린다... 드디어 쉬는군."),
                    N("기사의 가슴에서 태엽 열쇠가 떨어져 바닥에 꽂힌다. 그림자가 열쇠에 닿자 열쇠가 검게 물든다."),
                    L(Child, "이제... 처음으로 돌아가지 않는 거야?"),
                    N("2초 뒤, 그림자가 고개를 끄덕인다. 아이가 손바닥을 들자 그림자가 또 2초 늦게 손을 맞댄다."),
                    N("그림자 닻이 내려졌다. 이제 쓰러져도 처음이 아니라 다음 방의 닻에서 다시 시작한다."),
                }
            },
            {
                "3-6", new[]
                {
                    L("시계탑의 주인", "시계가 돌면 너도 자란다. 네 안의 해도 꺼져 간다. 그래도 가겠느냐."),
                    L(Child, "...응."),
                    N("아이가 큰 바늘을 민다. 덜컥. 십여 년 만에 종이 울린다."),
                    N("창밖의 해가 아주 조금 움직이고, 아이의 그림자가 아주 조금 길어진다."),
                    N("아이가 손바닥을 든다. 2초 뒤, 그림자가 손을 맞댄다."),
                }
            },
        };

        /// <summary>장면의 대사. 없는 장면이면 null.</summary>
        public static DialogueLine[] Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return Scenes.TryGetValue(id, out DialogueLine[] lines) ? lines : null;
        }

        /// <summary>보스를 쓰러뜨린 방의 장면 이름. "1-3"처럼 방 번호와 같다.</summary>
        public static string BossScene(int stage, int room)
        {
            return stage + "-" + room;
        }

        public static bool Seen(string id)
        {
            return PlayerPrefs.GetInt(SeenPrefix + id, 0) == 1;
        }

        public static void MarkSeen(string id)
        {
            PlayerPrefs.SetInt(SeenPrefix + id, 1);
            PlayerPrefs.Save();
        }

        /// <summary>본 장면 기록을 모두 지운다. 다시 처음부터 모든 장면이 나온다.</summary>
        public static void ResetAll()
        {
            foreach (string id in Scenes.Keys)
            {
                PlayerPrefs.DeleteKey(SeenPrefix + id);
            }
            PlayerPrefs.Save();
        }

        private static DialogueLine N(string text)
        {
            return new DialogueLine(null, text);
        }

        private static DialogueLine L(string speaker, string text)
        {
            return new DialogueLine(speaker, text);
        }
    }
}
