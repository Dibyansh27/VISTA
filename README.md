# VISTA

VISTA puts a 3D character on a table or floor through your Android camera. Ask a question, hear the answer, or tell the character to dance. On a computer, **Studio** gives you the same characters and text chat without a camera.

<p align="center">
  <img src="docs/media/studio.jpg" width="29%" alt="VISTA Studio ready for a question">
  <img src="docs/media/moves.gif" width="29%" alt="The three characters waving, dancing and jumping">
  <img src="docs/media/chat.jpg" width="29%" alt="A live answer from Groq in VISTA">
</p>

<p align="center">
  <a href="docs/media/chat.mp4">Watch the chat demo</a> ·
  <a href="docs/media/moves.mp4">Watch all three characters</a>
</p>

These silent clips show Unity Studio in portrait mode. The chat demo uses a real Groq response. Camera placement and speech are Android features.

## Try it on your computer

1. Install **Unity Hub** and the **Unity 6000.2.2f1** editor. You can find that version in the [Unity download archive](https://unity.com/releases/editor/archive).
2. Download the project with **Code → Download ZIP** and unzip it, or run `git clone https://github.com/Dibyansh27/VISTA.git`.
3. In Unity Hub, choose **Add → Add project from disk**. Select the folder that contains `Assets`, `Packages` and `ProjectSettings`. The first import takes time because Unity prepares the models, textures and animations.
4. In the Project window, open **Assets → Scenes → LoadingScene**. Press **Play**. You should see one character with controls below it.
5. Click **Wave**, **Dance** or **Jump**. Choose **Switch avatar** to cycle through all three characters. These controls work without a key.

## Ask a question

1. Sign in to [Groq Console](https://console.groq.com/keys) and create a personal API key. Groq offers a [free tier with usage limits](https://console.groq.com/docs/rate-limits).
2. In VISTA, open **Settings**, paste the key, then choose **Use key**. The app keeps it in memory until you quit or choose **Forget key**.
3. Type *Why does the sky turn orange at sunset?* and press **Send** or **Enter**. Then try *What color did I ask about?* VISTA remembers the last four question-and-answer pairs. **Settings → Clear conversation** resets them.

VISTA sends your text or the transcript of your question and recent conversation to Groq. The camera feed stays on your device. Android handles speech recognition and reading answers aloud. Those services may use the internet.

### Keep your key for Unity Editor sessions

You can skip this step if you prefer to paste the key when you open the app.

1. Copy [VistaConfig.example.txt](VistaConfig.example.txt) to `UserSettings/VistaConfig.txt` inside the project. Create the `UserSettings` folder if necessary.
2. Paste your key after `GROQ_API_KEY=`, save, then restart Play mode. Keep the default model, [openai/gpt-oss-20b](https://console.groq.com/docs/model/openai/gpt-oss-20b).
3. Keep this file private. Git ignores `UserSettings`. An environment variable named `GROQ_API_KEY` takes priority in the Editor and desktop player.

**Upgrading from the old version?** Move `Assets/Resources/VistaConfig.txt` to `UserSettings/VistaConfig.txt` and change the model to `openai/gpt-oss-20b`. Groq [retired the previous Llama model](https://console.groq.com/docs/deprecations). Unity packages files under `Resources` into builds. If you shared an old build containing a key, revoke that key and replace it.

## Run it on Android

1. In Unity Hub, open **Installs**, select the editor's menu, and choose **Add modules**. Install **Android Build Support**, including **Android SDK & NDK Tools** and **OpenJDK**.
2. Open **File → Build Profiles** in Unity. Select Android, create a profile if prompted and choose **Switch Platform**. In the scene list, keep **LoadingScene** first and **MainScene** second. Both should be checked.
3. Enable USB debugging on your phone, connect it by USB and accept the phone's debugging prompt. Choose your device in Unity and select **Build And Run**.
4. Grant camera permission for AR. Aim at a well-lit, textured table or floor and move the phone slowly. The character appears when the center of the screen finds a flat surface. Use **Studio** if you prefer a fixed background.
5. Add your own key under **Settings** for AI chat. The Editor key stays on your computer. Tap **Mic** and allow microphone access to speak a question, or type it.

**If the camera stays black**, tap **Studio**. VISTA also switches to Studio automatically after 12 seconds without a fresh camera frame once AR is ready. You can still use the characters, moves, chat and voice. Tap **AR** to try the camera again. A live preview can take longer to find a surface, so keep scanning if you can see the room.

For camera placement, use a [supported ARCore device](https://developers.google.com/ar/devices) with Google Play Services for AR. The Android build targets Android 7.0 or newer. This repository includes the Android speech plugin. It does not include a complete iOS speech implementation.

| To do this | Use this control |
| --- | --- |
| Move the character in AR | Double-tap the character, drag on a detected surface, then double-tap again to lock it |
| Resize or turn in AR | Pinch or twist with two fingers |
| Show or hide a reply | Tap **Hide** or **Reply**, or use three fingers in AR |
| Stop an answer | Tap **Stop** with the input empty, or send a new question |
| Mute spoken replies on Android | Open **Settings → Spoken answers** |
| Try a voice or text command | Say or type *Wave*, *Please jump* or *Can you dance for me?* |

## If something goes wrong

| What you see | What to check |
| --- | --- |
| No character on the phone | Check camera permission, lighting and ARCore support. Try **Studio**. |
| Black or frozen camera | Close VISTA and check the main rear camera in the phone's Camera app. If that preview fails too, use Studio until the phone's camera works again. |
| Chat asks for a key | Add it in **Settings** on the device running the app. Local moves still work. |
| Groq rejects the key | Check the key and model permissions in Groq Console. A rate-limit message means you need to wait before retrying. |
| No microphone in the Editor | Use text in Studio. Test the mic and text-to-speech engine on Android. |
| Build stops at the config check | Move private configuration out of `Assets/Resources`. Never put a shared developer key inside an APK. |

## For contributors

Use **VISTA → Check chat and avatars** in Unity to check the two scenes, character prefabs, command recognition and streaming parser without an API call. To build from a terminal, run the Unity editor executable with `-batchmode -quit -projectPath "<project folder>" -buildTarget Android -executeMethod VistaBuild.Android`. The APK goes to `Builds/VISTA.apk`.

| Part | Start here |
| --- | --- |
| Text chat and conversation history | [ChatbotManager.cs](Assets/ChatbotManager.cs) |
| API configuration and streaming | [VistaConfig.cs](Assets/VistaConfig.cs) and [SseAssistantHandler.cs](Assets/SseAssistantHandler.cs) |
| Android speech | [VoiceManager.cs](Assets/VoiceManager.cs) |
| Placement, Studio and avatar switching | [PlaneAvatarSpawner.cs](Assets/PlaneAvatarSpawner.cs) |
| Controls and styling | [VistaView.cs](Assets/VistaView.cs), [Vista.uxml](Assets/Resources/Vista.uxml) and [VistaStyle.uss](Assets/Resources/VistaStyle.uss) |

For a public app that uses one shared Groq account, keep its key on an authenticated server and route requests through that server. This project uses a personal key supplied by each user.
