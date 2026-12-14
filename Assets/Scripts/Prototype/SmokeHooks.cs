using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>자동 테스트의 봇이 누르는 키. 한 프레임의 입력이다.</summary>
    public struct BotInput
    {
        public float Move;
        public bool Jump;
        public bool JumpHeld;
        public bool Attack;
        public bool Swap;
        public bool Dash;
        public bool Interact;
        public bool Anchor;
        public bool Down;
    }

    /// <summary>
    /// 자동 테스트(SmokeRunner.cs, Assets/Editor/SmokeTest.cs)가 켜는 스위치. 게임에서는 늘 꺼져 있다.
    /// 켜면 봇이 키 대신 플레이어를 움직이고, 컷신 대사가 저절로 넘어가고, 플레이어가 쓰러지지 않는다.
    /// </summary>
    public static class SmokeHooks
    {
        /// <summary>null이 아니면 키보드, 마우스, 패드 대신 이 봇의 입력을 쓴다.</summary>
        public static System.Func<PlayerController, BotInput> Bot;
        /// <summary>컷신 대사를 누르지 않아도 넘긴다.</summary>
        public static bool AutoDialogue;
        /// <summary>켜져 있으면 AutoDialogue라도 대사를 넘기지 않는다. 대사창을 찍는 동안 붙잡아 둔다.</summary>
        public static bool HoldDialogue;
        /// <summary>체력이 0이 되면 쓰러지는 대신 다시 가득 찬다. 쓰러짐을 시험할 때는 끈다.</summary>
        public static bool Immortal;
        /// <summary>Immortal 덕분에 쓰러지지 않은 횟수.</summary>
        public static int SavedFromDeath;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Bot = null;
            AutoDialogue = false;
            HoldDialogue = false;
            Immortal = false;
            SavedFromDeath = 0;
        }

        /// <summary>쓰러질 체력이면 Immortal일 때 다시 채운다. 채웠으면 true.</summary>
        public static bool TrySaveFromDeath(ref int health, int maxHealth)
        {
            if (health > 0 || !Immortal) return false;
            health = maxHealth;
            SavedFromDeath++;
            return true;
        }
    }
}
