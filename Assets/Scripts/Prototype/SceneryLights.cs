using UnityEngine;

namespace SteamGame.Prototype
{
    /// <summary>
    /// 문과 바닥 소품 그림에서 불빛이 나는 곳(횃불, 등불, 빛나는 수정). 그림 아래 가운데에서 잰 유닛 거리.
    /// 그림 생성 도구(Tools/ArtGen/scenery.py)가 그림과 함께 만든다.
    /// </summary>
    public static class SceneryLights
    {
        public static Vector2[] For(string name)
        {
            switch (name)
            {
                case "Gate_Citadel": return new[] { new Vector2(-0.77f, 1.62f), new Vector2(0.77f, 1.62f) };
                case "Gate_Clock": return new[] { new Vector2(0.81f, 2.22f), new Vector2(0f, 2.84f) };
                case "Gate_Cradle": return new[] { new Vector2(0f, 2.81f) };
                case "Gate_Forest": return new[] { new Vector2(-0.88f, 0.31f), new Vector2(0.84f, 0.28f) };
                case "Gate_Sanctum": return new[] { new Vector2(0f, 2.94f) };
                case "Prop_Citadel_0": return new[] { new Vector2(0f, 0.97f) };
                case "Prop_Clock_1": return new[] { new Vector2(0f, 1.59f) };
                case "Prop_Cradle_0": return new[] { new Vector2(0f, 0.75f) };
                case "Prop_Cradle_2": return new[] { new Vector2(0f, 1.31f) };
                case "Prop_Forest_0": return new[] { new Vector2(0.16f, 0.81f), new Vector2(-0.22f, 0.62f) };
                case "Prop_Forest_2": return new[] { new Vector2(0.03f, 1.06f), new Vector2(-0.31f, 0.84f), new Vector2(0.31f, 0.75f) };
                case "Prop_Sanctum_0": return new[] { new Vector2(-0.28f, 1.31f), new Vector2(0f, 1.41f), new Vector2(0.28f, 1.31f) };
                case "Prop_Sanctum_2": return new[] { new Vector2(0f, 0.69f) };
                default: return System.Array.Empty<Vector2>();
            }
        }
    }
}
