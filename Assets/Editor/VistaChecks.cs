using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vista.Runtime;

public static class VistaChecks
{
    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    [MenuItem("VISTA/Check chat and avatars")]
    public static void Run()
    {
        Check(AvatarActionRecognizer.TryCommand("Can you dance for me?", out var dance)
              && dance.TriggerName == "Dance", "Dance command");
        Check(AvatarActionRecognizer.TryCommand("Hi!", out var wave)
              && wave.TriggerName == "Wave", "Greeting");
        Check(!AvatarActionRecognizer.TryCommand("What is a wave?", out _), "Question falsely detected as a command");
        Check(!AvatarActionRecognizer.Recognize("shopping, visit and history").IsValid, "Partial word match");
        string result = "";
        var stream = new AssistantStream(s => result += s);
        byte[] bytes = Encoding.UTF8.GetBytes(
            ": keepalive\r\n\r\ndata: {\"choices\":[]}\n\n" +
            "data: {\"choices\":[{\"delta\":{\"content\":\"Café 🌍\"}}]}\r\n\r\n" +
            "data: {\"choices\":[{\"delta\":{\"content\":\"!\"}}]}\n\ndata: [DONE]");
        foreach (byte b in bytes) stream.Feed(new[] { b }, 1);
        stream.EndLine();
        Check(result == "Café 🌍!" && stream.Finished && !stream.Failed, "Split UTF-8 or CRLF stream");
        var error = new AssistantStream(_ => throw new Exception("Unexpected output"));
        bytes = Encoding.UTF8.GetBytes("data: {\"error\":{}}\n\n");
        error.Feed(bytes, bytes.Length);
        Check(error.Failed && !error.Finished, "Stream error");
        Check(ChatbotManager.ErrorMessage(401) != ChatbotManager.ErrorMessage(429), "API error handling");

        var camera = new CameraFrameMonitor();
        Check(!camera.TimedOut(false, 60), "AR service setup should not time out");
        for (int i = 1; i <= 30; i++)
        {
            camera.Received(i);
            Check(!camera.TimedOut(true, 1), "A live camera should allow a long plane scan");
        }
        camera.Reset();
        camera.Received(0);
        Check(!camera.TimedOut(true, 6), "Camera fallback was too early");
        camera.Received(30);
        Check(camera.TimedOut(true, 6), "Frozen frame did not trigger Studio");
        camera.Received(31);
        Check(!camera.TimedOut(true, 6), "A new frame should restart the timeout");
        Check(!camera.TimedOut(false, 60) && !camera.TimedOut(true, 7), "Paused while waiting for the camera");
        camera.Reset();
        Check(camera.TimedOut(true, CameraFrameMonitor.TimeoutSeconds), "Camera never started");

        foreach (var path in new[] { "Assets/Avatar.prefab", "Assets/Resources/Characters/character (4).prefab",
                                     "Assets/Resources/Characters/Uncle Jon.prefab" })
        {
            var avatar = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Check(avatar && avatar.GetComponent<Collider>(), "Missing prefab or collider " + path);
            var controller = avatar.GetComponent<AvatarAnimationController>();
            Check(controller && controller.avatarAnimator && controller.avatarAnimator.avatar.isValid &&
                  controller.avatarAnimator.runtimeAnimatorController, "Check Animator on " + path);
        }

        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (!scene.enabled) continue;
            var preview = EditorSceneManager.OpenPreviewScene(scene.path);
            try
            {
                int loaders = 0, managers = 0;
                foreach (var root in preview.GetRootGameObjects())
                {
                    foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        Check(component != null, "Missing component in " + scene.path + " on " + root.name);
                        if (component is LoadingScreen) loaders++;
                        if (component is ChatbotManager chat)
                        {
                            managers++;
                            Check(chat.voiceManager && chat.voiceManager.chatbotManager == chat && chat.spawner
                                  && chat.spawner.chat == chat && chat.spawner.raycastManager &&
                                  chat.spawner.defaultAvatarPrefab, "Missing reference in the chat or AR rig");
                        }
                    }
                }
                Check(preview.name == "LoadingScene" ? loaders == 1 : managers == 1, "Scene wiring " + scene.path);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
        Debug.Log("VISTA checks passed.");
    }
}
