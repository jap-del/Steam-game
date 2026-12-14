using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>컷신 대사의 한 줄. Speaker가 비어 있으면 누가 말하는 게 아니라 장면을 설명하는 글이다.</summary>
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
    /// 이야기 컷신의 이름과, 이미 본 장면의 기록.
    /// 컷신은 보스를 쓰러뜨렸을 때와 큰 사건이 있을 때만 나오고, 장면마다 처음 볼 때만 나온다.
    /// 본 장면은 PlayerPrefs에 적어 둔다(거점에서 저장을 지우면 다시 나온다).
    /// 장면의 연출과 대사는 PrototypeGameScenes.cs에 있다. 대본 원본은 스토리 설정 문서의 "컷신 대화 대본"이다.
    /// </summary>
    public static class Story
    {
        /// <summary>새 게임을 시작할 때. 한낮의 마을에서 아이에게 그림자가 생긴다.</summary>
        public const string Intro = "intro";
        /// <summary>1-6 다음, 2스테이지 거점에 처음 들어갈 때. 그림자를 되찾은 사람들이 맞아 준다.</summary>
        public const string FirstHub = "hub-2";
        /// <summary>3-3 태엽 기사를 쓰러뜨렸을 때. 검게 물든 태엽 열쇠를 얻는다(그림자 닻이 될 열쇠).</summary>
        public const string ClockKnight = "3-3";
        /// <summary>3-6 다음, 4스테이지 마을에 처음 들어갈 때. 마을에 태엽 열쇠를 꽂아 그림자 닻을 내린다.</summary>
        public const string AnchorHub = "hub-4";

        /// <summary>있는 장면 전부. 보스 장면의 이름은 그 방의 번호와 같다.</summary>
        private static readonly string[] All =
        {
            Intro, "1-3", "1-6", FirstHub, "2-3", "2-6", ClockKnight, "3-6", AnchorHub,
            "4-3", "4-6", "5-3", "5-6", "6-3", "6-6",
        };

        private const string SeenPrefix = "story.seen.";

        /// <summary>그 이름의 장면이 있는지.</summary>
        public static bool Has(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i] == id) return true;
            }
            return false;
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
            for (int i = 0; i < All.Length; i++)
            {
                PlayerPrefs.DeleteKey(SeenPrefix + All[i]);
            }
            PlayerPrefs.Save();
        }
    }
}
