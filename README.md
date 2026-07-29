# VISTA — AR AI Avatar

An AR app that drops an animated AI-driven avatar into your real-world camera
view. Ask it questions by voice or text, get spoken + on-screen answers, and
tell it to dance, wave, flip, spin, and more — the avatar responds physically.

Built in Unity with AR Foundation. LLM backend: Groq (Llama 3.1 8B by default).

---

## Setup

### 1. API key

The app is gated on a free Groq key.

1. Grab a key at https://console.groq.com/keys
2. Copy `Assets/Resources/VistaConfig.example.txt` → `Assets/Resources/VistaConfig.txt`
3. Paste your key into the `GROQ_API_KEY=` line

`VistaConfig.txt` is gitignored — it will never be committed. If the file is
missing at runtime, the app still runs but chat is disabled (warning in the
Unity console).

### 2. Build

- Unity 2022.3 LTS or newer
- Open the project, load `Assets/Scenes/MainScene.unity`
- Build target: Android (ARCore) or iOS (ARKit)
- On Android, mic + camera permissions are declared by the SpeechToText plugin

### 3. Add optional animation states in the Animator

The default prefab ships with `Wave`, `Dance`, `Jump`, `Sit`, and `IsTalking`.
The code recognizer supports many more — add matching **Trigger parameters**
+ states in your Animator Controller to enable them:

```
Backflip, Frontflip, Cartwheel, Roll, Spin, Flip,
Clap, Cheer, Bow, Laugh, Cry, Angry, Sleep,
Punch, Kick, Nod, Shake, ThumbsUp, Point, Salute, Stand
```

If a trigger is not present in the Animator, the app logs a warning and does
nothing (no crash) — safe to leave any of them out.

---

## Key files

| File | Responsibility |
| --- | --- |
| `Assets/VistaConfig.cs` | Runtime config loader (reads `Resources/VistaConfig.txt`) |
| `Assets/ChatBotManager.cs` | LLM streaming, conversation memory, cancellation |
| `Assets/SseAssistantHandler.cs` | Server-sent-event parser for Groq streaming |
| `Assets/VoiceManager.cs` | STT input + queued sentence-by-sentence TTS |
| `Assets/AvatarActionRecognizer.cs` | Central keyword → animation trigger table |
| `Assets/AvatarAnimationController.cs` | Plays animations, safe against missing triggers |
| `Assets/PlaneAvatarSpawner.cs` | AR plane detection, smooth touch drag/scale/rotate |

---

## What's new vs. the original

**Security**
- Removed hardcoded Groq API key from source. Key now lives in a gitignored
  runtime config file.

**Response speed / feel**
- Streaming LLM responses via SSE — text appears as it's generated instead of
  after a full-response wait.
- Sentence-boundary TTS chunking — the avatar starts speaking the first
  sentence while the model is still generating the last one.
- Switched default model to `llama-3.1-8b-instant` (faster than the previous
  `llama3-8b-8192`).
- Trigger avatar animation the instant the assistant *mentions* an action word,
  not after the full reply completes.

**Conversation quality**
- Multi-turn memory (last 4 turns kept by default; tune in the inspector).
- Custom system prompt that tells the model it's an AR avatar and to keep
  replies short + speech-friendly.
- Input `Enter` key submits (not just the Send button).

**Command vocabulary**
- Unified recognizer used by both text and voice paths.
- Fixed a case-sensitivity bug where "Hello" would never match after lowering.
- 25+ recognized actions with synonyms (dance/groove/boogie, wave/hi/hello,
  backflip/back flip, roll/barrel roll, etc.).

**AR interaction**
- Smoothed avatar movement (lerp) so drag doesn't feel snappy.
- Two-finger rotate no longer fights the auto-face-camera behavior.
- Cached `Camera.main` / `FindObjectOfType` — no per-frame allocations.
- Clamped scale (0.1x → 3x) so pinch can't shrink the avatar to invisibility
  or blow it up out of frame.

**Robustness**
- Cancellation: sending a new message aborts the in-flight LLM request and
  stops the current TTS so responses don't overlap.
- TTS queue: streamed chunks play in order instead of interrupting each other.
- Graceful degradation when the API key is missing.

---

## Voice / touch gestures

| Gesture | Effect |
| --- | --- |
| Mic button | Push-to-talk (toggle) |
| Stop button | Cancels current TTS |
| Double-tap avatar | Toggle move mode |
| Two-finger drag | Pinch scale + rotate |
| Three-finger tap | Toggle response panel |
| Triple-tap background | Hide response panel |

---

## Notes for contributors

- Never commit `Assets/Resources/VistaConfig.txt`. If you accidentally do,
  rotate the key immediately at console.groq.com/keys and force-purge history.
- Public MonoBehaviour class names (`ChatbotManager`, `VoiceManager`, etc.)
  are load-bearing for scene wiring — renaming them will unlink components in
  `MainScene.unity`.
