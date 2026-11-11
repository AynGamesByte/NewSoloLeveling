using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoloLeveling.Combat.Editor
{
    [InitializeOnLoad]
    public static partial class ForestCompactHubBuilder
    {
        const string PlayRequest = "CompactPrismHub.PlayReview";
        static double playDeadline, finishCaptureAt;
        static float playBegan;
        static int playFirstFrame;
        static bool reviewingPlay, capturedPlay;

        static ForestCompactHubBuilder()
        {
            EditorApplication.playModeStateChanged += ReviewPlayState;
            EditorApplication.update += TickPlayReview;
        }

        [MenuItem("Tools/Forest Compact Hub/5 - Review Saved Hub In Play Mode")]
        public static void ReviewSavedPlayMode()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != ForestScene || scene.isDirty)
                throw new InvalidOperationException("Review the saved ForestTest scene from Edit Mode.");
            SessionState.SetBool(PlayRequest + ".Background", Application.runInBackground);
            SessionState.SetBool(PlayRequest + ".Audio", AudioListener.pause);
            SessionState.SetBool(PlayRequest, true);
            EditorApplication.EnterPlaymode();
        }

        static void ReviewPlayState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PlayRequest, false))
            {
                var field = typeof(GamePush.GP_PauseLogic).GetField("_cooperativeSessionActive", BindingFlags.Static | BindingFlags.NonPublic);
                SessionState.SetBool(PlayRequest + ".Pause", (bool)field.GetValue(null));
                SessionState.SetBool(PlayRequest + ".Restore", true);
                GamePush.GP_PauseLogic.SetCooperativeSessionActive(true);
                Application.runInBackground = true; EditorApplication.isPaused = false;
                playBegan = Time.time; playFirstFrame = Time.frameCount;
                playDeadline = EditorApplication.timeSinceStartup + 8;
                reviewingPlay = true; capturedPlay = false;
            }
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(PlayRequest + ".Restore", false))
            {
                reviewingPlay = false;
                Application.runInBackground = SessionState.GetBool(PlayRequest + ".Background", false);
                AudioListener.pause = SessionState.GetBool(PlayRequest + ".Audio", false);
                GamePush.GP_PauseLogic.SetCooperativeSessionActive(SessionState.GetBool(PlayRequest + ".Pause", false));
                Time.timeScale = 1;
                SessionState.SetBool(PlayRequest, false); SessionState.SetBool(PlayRequest + ".Restore", false);
            }
        }

        static void TickPlayReview()
        {
            if (!reviewingPlay || !EditorApplication.isPlaying) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (capturedPlay)
            {
                if (EditorApplication.timeSinceStartup >= finishCaptureAt)
                { reviewingPlay = false; EditorApplication.delayCall += () => EditorApplication.isPlaying = false; }
                return;
            }
            bool advanced = Time.time - playBegan >= 1 && Time.frameCount - playFirstFrame >= 15;
            if (!advanced && EditorApplication.timeSinceStartup < playDeadline) return;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var controller = player ? player.GetComponent<CharacterController>() : null;
            bool placed = player && Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(0, -50)) < .5f;
            bool passed = advanced && placed && controller && controller.isGrounded && GameObject.Find(HubName);
            Directory.CreateDirectory(Captures);
            File.WriteAllText(Captures + "/PlayMode.txt", "Actual saved ForestTest Play Mode\nFrames advanced=" + (Time.frameCount - playFirstFrame)
                + "; game seconds=" + (Time.time - playBegan).ToString("F3") + "\nPlayer=" + (player ? player.transform.position.ToString() : "missing")
                + "; grounded=" + (controller && controller.isGrounded) + "\nPlatform focus pause temporarily bypassed only for this test and restored on exit.\nRESULT: "
                + (passed ? "PASS" : "FAIL") + "\n");
            ScreenCapture.CaptureScreenshot(Captures + "/10_ActivePlayMode.png");
            capturedPlay = true; finishCaptureAt = EditorApplication.timeSinceStartup + .5;
        }
    }
}
