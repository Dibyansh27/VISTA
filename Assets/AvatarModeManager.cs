using UnityEngine;
using UnityEngine.UI;

public enum AvatarMode
{
    VoiceChat,
    ChatOnly
}

public class AvatarModeManager : MonoBehaviour
{
    [Header("Current Mode")]
    public AvatarMode currentMode = AvatarMode.VoiceChat;

    [Header("References")]
    public VoiceManager voiceManager;
    public ChatbotManager chatbotManager;

    [Header("UI Panels")]
    public GameObject chatUI;
    public GameObject micButton;

    [Header("Mode Buttons")]
    public Button optionsButton;
    public Button voiceModeButton;
    public Button chatModeButton;

    void Start()
    {
        if (optionsButton != null) optionsButton.onClick.AddListener(OnOptionsButtonClicked);
        if (voiceModeButton != null)
        {
            voiceModeButton.onClick.AddListener(() => { SetMode(AvatarMode.VoiceChat); HideModeButtons(); });
            voiceModeButton.gameObject.SetActive(false);
        }
        if (chatModeButton != null)
        {
            chatModeButton.onClick.AddListener(() => { SetMode(AvatarMode.ChatOnly); HideModeButtons(); });
            chatModeButton.gameObject.SetActive(false);
        }

        ApplyModeSettings();
    }

    private void OnOptionsButtonClicked()
    {
        bool anyVisible = (voiceModeButton != null && voiceModeButton.gameObject.activeSelf)
                          || (chatModeButton != null && chatModeButton.gameObject.activeSelf);
        SetModeButtonsVisible(!anyVisible);
    }

    private void SetModeButtonsVisible(bool visible)
    {
        if (voiceModeButton != null) voiceModeButton.gameObject.SetActive(visible);
        if (chatModeButton != null) chatModeButton.gameObject.SetActive(visible);
    }

    private void HideModeButtons() => SetModeButtonsVisible(false);

    public void SetMode(AvatarMode mode)
    {
        currentMode = mode;
        ApplyModeSettings();
    }

    private void ApplyModeSettings()
    {
        bool voice = currentMode == AvatarMode.VoiceChat;
        if (chatUI != null) chatUI.SetActive(!voice);
        if (micButton != null) micButton.SetActive(voice);
        if (voiceManager != null) voiceManager.enabled = voice;
    }

    public void ToggleMode() =>
        SetMode(currentMode == AvatarMode.ChatOnly ? AvatarMode.VoiceChat : AvatarMode.ChatOnly);
}
