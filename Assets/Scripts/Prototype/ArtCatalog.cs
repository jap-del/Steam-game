namespace SteamGame.Prototype
{
    /// <summary>
    /// Assets/Resources/Art 안 그림 판의 목록. 그림 생성 도구가 그림 파일과 함께 만든다.
    /// 칸 크기, 발 기준점, 움직임 묶음(이름, 시작 칸, 칸 수, 1초에 넘기는 칸 수, 반복 여부)을 적는다.
    /// </summary>
    public static class ArtCatalog
    {
        public static ArtSheetInfo Find(string name)
        {
            switch (name)
            {
                case "Player":
                    return new ArtSheetInfo("Player", 64, 56, 1, 31, 47, true, 30.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("run", 4, 6, 12f, true), new ArtClip("jump", 10, 2, 8f, false), new ArtClip("fall", 12, 2, 8f, true), new ArtClip("dash", 14, 2, 16f, true), new ArtClip("attack", 17, 3, 14f, false), new ArtClip("hurt", 20, 1, 8f, false), new ArtClip("walk", 21, 6, 8f, true), new ArtClip("wave", 27, 4, 8f, true), new ArtClip("palm", 31, 3, 10f, false), new ArtClip("joy", 34, 1, 4f, true), new ArtClip("look", 35, 2, 2f, true), new ArtClip("lookup", 37, 2, 2f, true), new ArtClip("point", 39, 2, 3f, true), new ArtClip("nod", 41, 4, 5f, false), new ArtClip("bow", 45, 2, 5f, false) });
                case "PlayerShadow":
                    return new ArtSheetInfo("PlayerShadow", 64, 56, 1, 31, 47, true, 30.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("run", 4, 6, 12f, true), new ArtClip("jump", 10, 2, 8f, false), new ArtClip("fall", 12, 2, 8f, true), new ArtClip("dash", 14, 2, 16f, true), new ArtClip("attack", 17, 3, 14f, false), new ArtClip("hurt", 20, 1, 8f, false), new ArtClip("walk", 21, 6, 8f, true), new ArtClip("wave", 27, 4, 8f, true), new ArtClip("palm", 31, 3, 10f, false), new ArtClip("joy", 34, 1, 4f, true), new ArtClip("look", 35, 2, 2f, true), new ArtClip("lookup", 37, 2, 2f, true), new ArtClip("point", 39, 2, 3f, true), new ArtClip("nod", 41, 4, 5f, false), new ArtClip("bow", 45, 2, 5f, false) });
                case "Brute":
                    return new ArtSheetInfo("Brute", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter":
                    return new ArtSheetInfo("Shooter", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield":
                    return new ArtSheetInfo("Shield", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber":
                    return new ArtSheetInfo("Bomber", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer":
                    return new ArtSheetInfo("Flyer", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Dummy":
                    return new ArtSheetInfo("Dummy", 48, 64, 1, 8, 4, true, 24.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true) });
                case "MidBoss":
                    return new ArtSheetInfo("MidBoss", 100, 84, 1, 20, 14, true, 46.5f, 2f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Boss":
                    return new ArtSheetInfo("Boss", 120, 104, 1, 16, 14, true, 56.5f, 2f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "TwinSun":
                    return new ArtSheetInfo("TwinSun", 92, 84, 1, 21, 15, true, 42.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false), new ArtClip("down", 14, 1, 6f, false) });
                case "TwinMoon":
                    return new ArtSheetInfo("TwinMoon", 92, 84, 1, 21, 15, true, 42.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false), new ArtClip("down", 14, 1, 6f, false) });
                case "LightLord":
                    return new ArtSheetInfo("LightLord", 132, 116, 1, 15, 14, true, 64.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "ClockKnight":
                    return new ArtSheetInfo("ClockKnight", 100, 88, 1, 20, 14, true, 46.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "ClockMaster":
                    return new ArtSheetInfo("ClockMaster", 132, 124, 1, 15, 14, true, 62.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "DuskHunter":
                    return new ArtSheetInfo("DuskHunter", 100, 84, 1, 20, 14, true, 46.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "SunGiant":
                    return new ArtSheetInfo("SunGiant", 150, 136, 1, 13, 14, true, 70.5f, 2f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "HungryShadow":
                    return new ArtSheetInfo("HungryShadow", 116, 76, 1, 17, 14, true, 54.5f, 3f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "EndlessNight":
                    return new ArtSheetInfo("EndlessNight", 112, 118, 1, 17, 14, true, 52.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "FirstChild":
                    return new ArtSheetInfo("FirstChild", 64, 56, 1, 31, 17, true, 30.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 6, 8f, true), new ArtClip("windup", 10, 2, 6f, false), new ArtClip("attack", 12, 4, 14f, false), new ArtClip("recover", 16, 1, 6f, false) });
                case "LightSelf":
                    return new ArtSheetInfo("LightSelf", 64, 56, 1, 31, 17, true, 30.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 6, 8f, true), new ArtClip("windup", 10, 2, 6f, false), new ArtClip("attack", 12, 4, 14f, false), new ArtClip("recover", 16, 1, 6f, false) });
                case "Brute_Sanctum":
                    return new ArtSheetInfo("Brute_Sanctum", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Brute_Clock":
                    return new ArtSheetInfo("Brute_Clock", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Brute_Canyon":
                    return new ArtSheetInfo("Brute_Canyon", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Brute_Forest":
                    return new ArtSheetInfo("Brute_Forest", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Brute_Cradle":
                    return new ArtSheetInfo("Brute_Cradle", 60, 48, 1, 28, 14, true, 28.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter_Sanctum":
                    return new ArtSheetInfo("Shooter_Sanctum", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter_Clock":
                    return new ArtSheetInfo("Shooter_Clock", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter_Canyon":
                    return new ArtSheetInfo("Shooter_Canyon", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter_Forest":
                    return new ArtSheetInfo("Shooter_Forest", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shooter_Cradle":
                    return new ArtSheetInfo("Shooter_Cradle", 48, 44, 1, 28, 14, true, 23.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield_Sanctum":
                    return new ArtSheetInfo("Shield_Sanctum", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield_Clock":
                    return new ArtSheetInfo("Shield_Clock", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield_Canyon":
                    return new ArtSheetInfo("Shield_Canyon", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield_Forest":
                    return new ArtSheetInfo("Shield_Forest", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Shield_Cradle":
                    return new ArtSheetInfo("Shield_Cradle", 60, 56, 1, 28, 14, true, 27.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber_Sanctum":
                    return new ArtSheetInfo("Bomber_Sanctum", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber_Clock":
                    return new ArtSheetInfo("Bomber_Clock", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber_Canyon":
                    return new ArtSheetInfo("Bomber_Canyon", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber_Forest":
                    return new ArtSheetInfo("Bomber_Forest", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Bomber_Cradle":
                    return new ArtSheetInfo("Bomber_Cradle", 56, 48, 1, 28, 14, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer_Sanctum":
                    return new ArtSheetInfo("Flyer_Sanctum", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer_Clock":
                    return new ArtSheetInfo("Flyer_Clock", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer_Canyon":
                    return new ArtSheetInfo("Flyer_Canyon", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer_Forest":
                    return new ArtSheetInfo("Flyer_Forest", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Flyer_Cradle":
                    return new ArtSheetInfo("Flyer_Cradle", 60, 40, 1, 28, 14, true, 30.5f, 12.9f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("windup", 8, 2, 6f, false), new ArtClip("attack", 10, 2, 14f, false), new ArtClip("recover", 12, 2, 6f, false) });
                case "Elder":
                    return new ArtSheetInfo("Elder", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "Villager":
                    return new ArtSheetInfo("Villager", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "Villager2":
                    return new ArtSheetInfo("Villager2", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "Villager3":
                    return new ArtSheetInfo("Villager3", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "Villager4":
                    return new ArtSheetInfo("Villager4", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "Merchant":
                    return new ArtSheetInfo("Merchant", 56, 66, 1, 32, 16, true, 26.5f, 1f,
                        new[] { new ArtClip("idle", 0, 4, 6f, true), new ArtClip("walk", 4, 4, 8f, true), new ArtClip("talk", 8, 4, 6f, true), new ArtClip("point", 12, 2, 3f, true), new ArtClip("bow", 14, 2, 5f, false) });
                case "House":
                    return new ArtSheetInfo("House", 100, 62, 0, 1, 1, false, 50f, 31f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "HouseTall":
                    return new ArtSheetInfo("HouseTall", 88, 98, 0, 1, 1, false, 44f, 49f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Castle":
                    return new ArtSheetInfo("Castle", 220, 160, 0, 1, 1, false, 110f, 80f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Sun":
                    return new ArtSheetInfo("Sun", 80, 80, 0, 1, 1, false, 40f, 40f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Blot":
                    return new ArtSheetInfo("Blot", 48, 12, 0, 1, 1, false, 24f, 6f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "WindKey":
                    return new ArtSheetInfo("WindKey", 24, 36, 0, 1, 1, false, 12f, 18f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TitleFar":
                    return new ArtSheetInfo("TitleFar", 1216, 240, 0, 1, 1, false, 608f, 120f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TitleMid":
                    return new ArtSheetInfo("TitleMid", 1216, 224, 0, 1, 1, false, 608f, 112f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TitleNear":
                    return new ArtSheetInfo("TitleNear", 640, 160, 0, 1, 1, false, 320f, 80f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "ShopStall":
                    return new ArtSheetInfo("ShopStall", 480, 200, 0, 1, 1, false, 240f, 100f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "ShopStand":
                    return new ArtSheetInfo("ShopStand", 40, 28, 0, 1, 1, false, 20f, 14f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "ShopRug":
                    return new ArtSheetInfo("ShopRug", 448, 10, 0, 1, 1, false, 224f, 5f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Citadel":
                    return new ArtSheetInfo("Gate_Citadel", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Sanctum":
                    return new ArtSheetInfo("Gate_Sanctum", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Clock":
                    return new ArtSheetInfo("Gate_Clock", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Canyon":
                    return new ArtSheetInfo("Gate_Canyon", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Forest":
                    return new ArtSheetInfo("Gate_Forest", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gate_Cradle":
                    return new ArtSheetInfo("Gate_Cradle", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "GatePortal":
                    return new ArtSheetInfo("GatePortal", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "GateBars":
                    return new ArtSheetInfo("GateBars", 72, 104, 0, 1, 1, false, 36f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Citadel_0":
                    return new ArtSheetInfo("Prop_Citadel_0", 28, 40, 0, 1, 1, false, 14f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Citadel_1":
                    return new ArtSheetInfo("Prop_Citadel_1", 36, 60, 0, 1, 1, false, 18f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Citadel_2":
                    return new ArtSheetInfo("Prop_Citadel_2", 40, 44, 0, 1, 1, false, 20f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Sanctum_0":
                    return new ArtSheetInfo("Prop_Sanctum_0", 26, 52, 0, 1, 1, false, 13f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Sanctum_1":
                    return new ArtSheetInfo("Prop_Sanctum_1", 30, 56, 0, 1, 1, false, 15f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Sanctum_2":
                    return new ArtSheetInfo("Prop_Sanctum_2", 30, 40, 0, 1, 1, false, 15f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Clock_0":
                    return new ArtSheetInfo("Prop_Clock_0", 44, 30, 0, 1, 1, false, 22f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Clock_1":
                    return new ArtSheetInfo("Prop_Clock_1", 20, 64, 0, 1, 1, false, 10f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Clock_2":
                    return new ArtSheetInfo("Prop_Clock_2", 40, 36, 0, 1, 1, false, 20f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Canyon_0":
                    return new ArtSheetInfo("Prop_Canyon_0", 44, 26, 0, 1, 1, false, 22f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Canyon_1":
                    return new ArtSheetInfo("Prop_Canyon_1", 44, 64, 0, 1, 1, false, 22f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Canyon_2":
                    return new ArtSheetInfo("Prop_Canyon_2", 48, 32, 0, 1, 1, false, 24f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Forest_0":
                    return new ArtSheetInfo("Prop_Forest_0", 36, 34, 0, 1, 1, false, 18f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Forest_1":
                    return new ArtSheetInfo("Prop_Forest_1", 40, 30, 0, 1, 1, false, 20f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Forest_2":
                    return new ArtSheetInfo("Prop_Forest_2", 28, 40, 0, 1, 1, false, 14f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Cradle_0":
                    return new ArtSheetInfo("Prop_Cradle_0", 30, 44, 0, 1, 1, false, 15f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Cradle_1":
                    return new ArtSheetInfo("Prop_Cradle_1", 26, 34, 0, 1, 1, false, 13f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Prop_Cradle_2":
                    return new ArtSheetInfo("Prop_Cradle_2", 24, 64, 0, 1, 1, false, 12f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Citadel":
                    return new ArtSheetInfo("Back_Citadel", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Sanctum":
                    return new ArtSheetInfo("Back_Sanctum", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Clock":
                    return new ArtSheetInfo("Back_Clock", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Canyon":
                    return new ArtSheetInfo("Back_Canyon", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Forest":
                    return new ArtSheetInfo("Back_Forest", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Back_Cradle":
                    return new ArtSheetInfo("Back_Cradle", 512, 416, 0, 1, 1, false, 0f, 0f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Citadel":
                    return new ArtSheetInfo("Terra_Citadel", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Citadel":
                    return new ArtSheetInfo("TerraTop_Citadel", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Citadel":
                    return new ArtSheetInfo("Plat_Citadel", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Citadel":
                    return new ArtSheetInfo("PlatEnd_Citadel", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Sanctum":
                    return new ArtSheetInfo("Terra_Sanctum", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Sanctum":
                    return new ArtSheetInfo("TerraTop_Sanctum", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Sanctum":
                    return new ArtSheetInfo("Plat_Sanctum", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Sanctum":
                    return new ArtSheetInfo("PlatEnd_Sanctum", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Clock":
                    return new ArtSheetInfo("Terra_Clock", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Clock":
                    return new ArtSheetInfo("TerraTop_Clock", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Clock":
                    return new ArtSheetInfo("Plat_Clock", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Clock":
                    return new ArtSheetInfo("PlatEnd_Clock", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Canyon":
                    return new ArtSheetInfo("Terra_Canyon", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Canyon":
                    return new ArtSheetInfo("TerraTop_Canyon", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Canyon":
                    return new ArtSheetInfo("Plat_Canyon", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Canyon":
                    return new ArtSheetInfo("PlatEnd_Canyon", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Forest":
                    return new ArtSheetInfo("Terra_Forest", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Forest":
                    return new ArtSheetInfo("TerraTop_Forest", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Forest":
                    return new ArtSheetInfo("Plat_Forest", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Forest":
                    return new ArtSheetInfo("PlatEnd_Forest", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Terra_Cradle":
                    return new ArtSheetInfo("Terra_Cradle", 64, 64, 0, 1, 1, false, 32f, 32f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "TerraTop_Cradle":
                    return new ArtSheetInfo("TerraTop_Cradle", 64, 24, 0, 1, 1, false, 32f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Plat_Cradle":
                    return new ArtSheetInfo("Plat_Cradle", 64, 16, 0, 1, 1, false, 32f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "PlatEnd_Cradle":
                    return new ArtSheetInfo("PlatEnd_Cradle", 8, 16, 0, 1, 1, false, 0f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Player":
                    return new ArtSheetInfo("Portrait_Player", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_MidBoss":
                    return new ArtSheetInfo("Portrait_MidBoss", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Boss":
                    return new ArtSheetInfo("Portrait_Boss", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_TwinSun":
                    return new ArtSheetInfo("Portrait_TwinSun", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_TwinMoon":
                    return new ArtSheetInfo("Portrait_TwinMoon", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_LightLord":
                    return new ArtSheetInfo("Portrait_LightLord", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_ClockKnight":
                    return new ArtSheetInfo("Portrait_ClockKnight", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_ClockMaster":
                    return new ArtSheetInfo("Portrait_ClockMaster", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_DuskHunter":
                    return new ArtSheetInfo("Portrait_DuskHunter", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_SunGiant":
                    return new ArtSheetInfo("Portrait_SunGiant", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_HungryShadow":
                    return new ArtSheetInfo("Portrait_HungryShadow", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_EndlessNight":
                    return new ArtSheetInfo("Portrait_EndlessNight", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_FirstChild":
                    return new ArtSheetInfo("Portrait_FirstChild", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_LightSelf":
                    return new ArtSheetInfo("Portrait_LightSelf", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Elder":
                    return new ArtSheetInfo("Portrait_Elder", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Villager":
                    return new ArtSheetInfo("Portrait_Villager", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Villager2":
                    return new ArtSheetInfo("Portrait_Villager2", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Villager3":
                    return new ArtSheetInfo("Portrait_Villager3", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Villager4":
                    return new ArtSheetInfo("Portrait_Villager4", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Portrait_Merchant":
                    return new ArtSheetInfo("Portrait_Merchant", 48, 48, 0, 1, 1, false, 24f, 24f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Door":
                    return new ArtSheetInfo("Door", 52, 84, 0, 1, 1, false, 26f, 42f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Potion":
                    return new ArtSheetInfo("Potion", 32, 32, 0, 1, 1, false, 16f, 16f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Crystal":
                    return new ArtSheetInfo("Crystal", 32, 32, 0, 1, 1, false, 16f, 16f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Altar":
                    return new ArtSheetInfo("Altar", 40, 40, 0, 1, 1, false, 20f, 20f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Orb":
                    return new ArtSheetInfo("Orb", 16, 16, 0, 1, 1, false, 8f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Gear":
                    return new ArtSheetInfo("Gear", 24, 24, 0, 1, 1, false, 12f, 12f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Bomb":
                    return new ArtSheetInfo("Bomb", 16, 16, 0, 1, 1, false, 8f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Seal":
                    return new ArtSheetInfo("Seal", 24, 36, 0, 1, 1, false, 12f, 18f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Slash":
                    return new ArtSheetInfo("Slash", 54, 42, 0, 1, 1, false, 27f, 21f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Stone":
                    return new ArtSheetInfo("Stone", 32, 32, 0, 1, 1, false, 16f, 16f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Cap":
                    return new ArtSheetInfo("Cap", 32, 8, 0, 1, 1, false, 16f, 4f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Glass":
                    return new ArtSheetInfo("Glass", 32, 16, 0, 1, 1, false, 16f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                case "Spikes":
                    return new ArtSheetInfo("Spikes", 32, 16, 0, 1, 1, false, 16f, 8f,
                        new[] { new ArtClip("idle", 0, 1, 1f, true) });
                default:
                    return null;
            }
        }
    }
}
