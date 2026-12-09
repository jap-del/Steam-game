using SteamGame.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SteamGame.Tests
{
    /// <summary>
    /// 자동 테스트를 켠다. 실제 진행은 SmokeRunner(Assets/Scripts/Prototype/SmokeRunner.cs)가 플레이 모드 안에서 한다.
    /// 저장을 지우고 시작하므로, 프로젝트를 복사하고 그 복사본의 제품 이름(Player Settings > Product Name)에
    /// SmokeTest를 넣은 뒤에만 돈다. 결과는 복사본 폴더의 SmokeResults/report.txt와 shots/ 화면 캡처에 남는다.
    ///
    /// 명령줄(맥): /Applications/Unity/Hub/Editor/버전/Unity.app/Contents/MacOS/Unity -projectPath 복사본
    ///   -executeMethod SteamGame.Tests.SmokeTest.Run -logFile 복사본/smoke.log [-smokeSpeed 2]
    /// 끝나면 에디터가 꺼진다. 종료 코드 0은 통과, 1은 오류나 실패한 확인이 있음, 3은 복사본이 아님.
    /// </summary>
    [InitializeOnLoad]
    public static class SmokeTest
    {
        /// <summary>플레이 모드로 들어가기를 기다리는 중인지. 그 사이에 스크립트를 다시 불러와도 이어서 기다린다.</summary>
        private const string PendingKey = "SteamGame.SmokeTest.PendingPlay";

        static SmokeTest()
        {
            if (SessionState.GetBool(PendingKey, false) && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _settleFrames = 0;
                EditorApplication.delayCall += PlayWhenSettled;
            }
        }

        public static void Run()
        {
            Begin(true);
        }

        [MenuItem("Tools/Smoke Test (copy of the project only)")]
        private static void RunFromMenu()
        {
            Begin(false);
        }

        private static void Begin(bool exitWhenDone)
        {
            if (!PlayerSettings.productName.Contains(SmokeRunner.ProductMarker))
            {
                Debug.LogError("[Smoke] The smoke test wipes saves, so it only runs in a copy of the project whose Product Name contains '"
                    + SmokeRunner.ProductMarker + "'. Product Name now: " + PlayerSettings.productName);
                if (exitWhenDone) EditorApplication.Exit(3);
                return;
            }

            SessionState.SetBool(SmokeRunner.ActiveKey, true);
            SessionState.SetBool(SmokeRunner.ExitKey, exitWhenDone);
            SessionState.SetFloat(SmokeRunner.SpeedKey, ReadSpeed());
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            // 에디터가 다 뜨고 컴파일과 가져오기가 끝난 뒤에 플레이 모드로 들어간다.
            SessionState.SetBool(PendingKey, true);
            _settleFrames = 0;
            EditorApplication.delayCall += PlayWhenSettled;
            AssetDatabase.Refresh();
        }

        private static int _settleFrames;

        private static void PlayWhenSettled()
        {
            // 컴파일이나 가져오기가 없는 상태가 잠깐 이어지면 들어간다. 도중에 다시 불러오기가 일어나지 않게.
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) _settleFrames = 0;
            else _settleFrames++;
            if (_settleFrames < 30)
            {
                EditorApplication.delayCall += PlayWhenSettled;
                return;
            }
            SessionState.SetBool(PendingKey, false);
            EditorApplication.EnterPlaymode();
        }

        private static float ReadSpeed()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                float speed;
                if (args[i] == "-smokeSpeed" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out speed))
                {
                    return speed;
                }
            }
            return 2f;
        }
    }
}
