using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class IllustratedDialogueBox : MonoBehaviour
{
    [Header("배경 및 양옆 캐릭터 UI")]
    public Image backgroundImage;
    public Image leftCharacterImage;
    public Image rightCharacterImage;

    [Header("이름표 및 대사 UI")]
    public GameObject panelRoot;
    public GameObject dialoguePanelObj;
    public GameObject speakerBoxObj;
    public TMP_Text speakerText;
    public TMP_Text bodyText;

    [Header("선택지 UI")]
    public GameObject choicePanelObj;
    public Button choice1Button;
    public TMP_Text choice1Label;
    public Button choice2Button;
    public TMP_Text choice2Label;

    [Header("부드러운 전환 설정")]
    public CanvasGroup screenFadeGroup;
    public float lineFadeDuration = 0.2f;
    public float sceneFadeDuration = 0.7f;

    [Header("화자 강조 색상")]
    public Color activeSpeakerColor = Color.white;
    public Color inactiveSpeakerColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [HideInInspector]
    public IllustratedTalk nearTalk;

    public static bool IsPlaying { get; set; }
    public static bool IsBlockedMovement => IsPlaying;

    private IllustratedTalk currentTalk;
    private IllustratedDialogueLine[] activeLines;
    private bool isUsingLockedLines = false;
    private int currentIndex = 0;
    private bool isChoiceOpen = false;
    private bool isTransitioning = false;
    private float openCooldown = 0f;
    private Coroutine lineRoutine;

    void Awake()
    {
        IsPlaying = false;
        SetupChoiceButtons();
        ClearDialogueVisuals();
        SetPanelVisible(false);
        HideChoices();
    }

    void Start()
    {
        if (screenFadeGroup != null)
        {
            screenFadeGroup.gameObject.SetActive(true);
            screenFadeGroup.alpha = 0f;
            screenFadeGroup.blocksRaycasts = false;
        }

        if (!IsPlaying && !isTransitioning)
        {
            ClearDialogueVisuals();
            SetPanelVisible(false);
        }
    }

    public static Vector2 GetMoveInputVector()
    {
        if (IsPlaying)
        {
            return Vector2.zero;
        }

        float x = GetHorizontalAxis();
        float y = GetVerticalAxis();
        return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
    }

    public static float GetHorizontalAxis()
    {
        if (IsPlaying)
        {
            return 0f;
        }

        float val = 0f;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) { val -= 1f; }
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) { val += 1f; }
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(val, 0f))
        {
            val = Input.GetAxisRaw("Horizontal");
        }
#endif
        return Mathf.Clamp(val, -1f, 1f);
    }

    public static float GetVerticalAxis()
    {
        if (IsPlaying)
        {
            return 0f;
        }

        float val = 0f;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) { val -= 1f; }
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) { val += 1f; }
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(val, 0f))
        {
            val = Input.GetAxisRaw("Vertical");
        }
#endif
        return Mathf.Clamp(val, -1f, 1f);
    }

    private void SetupChoiceButtons()
    {
        if (choice1Button != null)
        {
            choice1Button.onClick.RemoveAllListeners();
            choice1Button.onClick.AddListener(() => OnSelectChoice(1));
        }

        if (choice2Button != null)
        {
            choice2Button.onClick.RemoveAllListeners();
            choice2Button.onClick.AddListener(() => OnSelectChoice(2));
        }
    }

    public void Open(IllustratedTalk talk)
    {
        if (talk == null || isTransitioning)
        {
            return;
        }

        bool questMet = talk.IsQuestRequirementMet();
        isUsingLockedLines = !questMet && talk.lockedLines != null && talk.lockedLines.Length > 0;
        activeLines = isUsingLockedLines ? talk.lockedLines : talk.lines;

        if (activeLines == null || activeLines.Length == 0)
        {
            CloseDialogue();
            return;
        }

        currentTalk = talk;
        currentIndex = 0;
        IsPlaying = true;
        isChoiceOpen = false;
        openCooldown = 0.15f;

        currentTalk.SetIndicatorVisible(false);

        HideChoices();
        SetPanelVisible(true);

        if (lineRoutine != null) { StopCoroutine(lineRoutine); }
        lineRoutine = StartCoroutine(ShowLineSmooth(currentIndex, false));
    }

    void Update()
    {
        if (isTransitioning) { return; }

        if (openCooldown > 0f)
        {
            openCooldown -= Time.deltaTime;
        }

        if (!IsPlaying)
        {
            bool panelActive = panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf;
            if (panelActive && !isChoiceOpen)
            {
                ClearDialogueVisuals();
                SetPanelVisible(false);
            }

            if (nearTalk != null && openCooldown <= 0f && IsInteractPressed())
            {
                nearTalk.Say();
            }
            return;
        }

        if (isChoiceOpen) { return; }

        if (openCooldown <= 0f && IsInteractPressed())
        {
            AdvanceLine();
        }
    }

    private bool IsInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null &&
            (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
        {
            return true;
        }
#endif
        return false;
    }

    private void AdvanceLine()
    {
        if (currentTalk == null || activeLines == null) { return; }

        if (currentIndex + 1 < activeLines.Length)
        {
            currentIndex++;
            if (lineRoutine != null) { StopCoroutine(lineRoutine); }
            lineRoutine = StartCoroutine(ShowLineSmooth(currentIndex, true));
        }
        else
        {
            HandleDialogueFinished();
        }
    }

    private void HandleDialogueFinished()
    {
        if (currentTalk == null)
        {
            CloseDialogue();
            return;
        }

        if (isUsingLockedLines)
        {
            FinishAndClose(null, skipEndEvents: currentTalk.blockEndEventsWhenLocked);
            return;
        }

        bool hasC1 = currentTalk.HasChoice1();
        bool hasC2 = currentTalk.HasChoice2();

        if (hasC1 || hasC2)
        {
            ShowChoices(hasC1, hasC2);
            return;
        }

        FinishAndClose(null, skipEndEvents: false);
    }

    private void ShowChoices(bool hasC1, bool hasC2)
    {
        isChoiceOpen = true;

        if (choicePanelObj != null)
        {
            choicePanelObj.SetActive(true);
            choicePanelObj.transform.SetAsLastSibling();
        }

        if (choice1Button != null)
        {
            choice1Button.gameObject.SetActive(hasC1);
            if (choice1Label != null && hasC1)
            {
                choice1Label.text = currentTalk.choice1;
            }
        }

        if (choice2Button != null)
        {
            choice2Button.gameObject.SetActive(hasC2);
            if (choice2Label != null && hasC2)
            {
                choice2Label.text = currentTalk.choice2;
            }
        }
    }

    private void HideChoices()
    {
        isChoiceOpen = false;
        if (choicePanelObj != null)
        {
            choicePanelObj.SetActive(false);
        }
    }

    private void OnSelectChoice(int choiceIndex)
    {
        if (!isChoiceOpen || currentTalk == null) { return; }

        HideChoices();

        if (choiceIndex == 1)
        {
            FinishAndClose(currentTalk.onChoice1, skipEndEvents: false);
        }
        else if (choiceIndex == 2)
        {
            FinishAndClose(currentTalk.onChoice2, skipEndEvents: false);
        }
    }

    private void FinishAndClose(UnityEngine.Events.UnityEvent choiceEvent, bool skipEndEvents)
    {
        IllustratedTalk finishedTalk = currentTalk;

        IsPlaying = false;
        currentTalk = null;
        activeLines = null;
        isUsingLockedLines = false;

        if (!skipEndEvents)
        {
            choiceEvent?.Invoke();
            if (finishedTalk != null)
            {
                finishedTalk.onDialogueEnd?.Invoke();
            }
        }

        if (!skipEndEvents && finishedTalk != null && finishedTalk.loadSceneOnEnd && !string.IsNullOrWhiteSpace(finishedTalk.nextSceneName))
        {
            isTransitioning = true;
            StartCoroutine(FadeAndLoadScene(finishedTalk.nextSceneName));
        }
        else
        {
            ClearDialogueVisuals();
            SetPanelVisible(false);
        }
    }

    public void CloseDialogue()
    {
        if (lineRoutine != null) { StopCoroutine(lineRoutine); }
        IsPlaying = false;
        isChoiceOpen = false;
        currentTalk = null;
        activeLines = null;
        isUsingLockedLines = false;
        HideChoices();
        ClearDialogueVisuals();
        SetPanelVisible(false);
    }

    private void ClearDialogueVisuals()
    {
        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }
        if (speakerBoxObj != null)
        {
            speakerBoxObj.SetActive(false);
        }
        if (speakerText != null)
        {
            speakerText.text = "";
            speakerText.gameObject.SetActive(false);
        }
        if (bodyText != null)
        {
            bodyText.text = "";
            bodyText.gameObject.SetActive(false);
        }
    }

    private void SetPanelVisible(bool visible)
    {
        if (!visible && dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(visible);
        }
        else
        {
            gameObject.SetActive(visible);
        }
    }

    private bool MatchesSpeakerAndSprite(string speaker, Sprite sprite)
    {
        if (string.IsNullOrWhiteSpace(speaker) || sprite == null)
        {
            return false;
        }

        string cleanSpeaker = speaker.Trim();
        string spriteName = sprite.name ?? "";

        if (spriteName.Contains(cleanSpeaker) || cleanSpeaker.Contains(spriteName))
        {
            return true;
        }

        if (cleanSpeaker.Contains("고양이") && spriteName.Contains("고양이"))
        {
            return true;
        }

        if (cleanSpeaker.Contains("앵무새") && spriteName.Contains("앵무새"))
        {
            return true;
        }

        return false;
    }

    private Color ResolveSlotColor(IllustratedDialogueLine line, Sprite slotSprite)
    {
        if (slotSprite == null)
        {
            return new Color(activeSpeakerColor.r, activeSpeakerColor.g, activeSpeakerColor.b, 0f);
        }

        if (!line.highlightActiveSpeaker || string.IsNullOrWhiteSpace(line.speaker))
        {
            return activeSpeakerColor;
        }

        return MatchesSpeakerAndSprite(line.speaker, slotSprite) ? activeSpeakerColor : inactiveSpeakerColor;
    }

    private IEnumerator ShowLineSmooth(int idx, bool fadeImages)
    {
        if (currentTalk == null || activeLines == null || idx < 0 || idx >= activeLines.Length) { yield break; }

        IllustratedDialogueLine line = activeLines[idx];

        bool hasSpeaker = !string.IsNullOrWhiteSpace(line.speaker);
        bool hasBody = !string.IsNullOrWhiteSpace(line.text);

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(hasBody || hasSpeaker);
        }

        if (speakerBoxObj != null)
        {
            speakerBoxObj.SetActive(hasSpeaker);
        }

        if (speakerText != null)
        {
            speakerText.text = hasSpeaker ? line.speaker : "";
            speakerText.gameObject.SetActive(hasSpeaker);
        }

        if (bodyText != null)
        {
            bodyText.text = hasBody ? line.text : "";
            bodyText.gameObject.SetActive(hasBody);
        }

        Color targetLeft = ResolveSlotColor(line, line.leftCharacterSprite);
        Color targetRight = ResolveSlotColor(line, line.rightCharacterSprite);

        bool bgChanged = backgroundImage != null && backgroundImage.sprite != line.backgroundSprite;
        bool leftChanged = leftCharacterImage != null && leftCharacterImage.sprite != line.leftCharacterSprite;
        bool rightChanged = rightCharacterImage != null && rightCharacterImage.sprite != line.rightCharacterSprite;

        bool anyChanged = bgChanged || leftChanged || rightChanged;

        if (!fadeImages || !anyChanged || lineFadeDuration <= 0f)
        {
            ApplyVisualsImmediate(line, targetLeft, targetRight, bgChanged, leftChanged, rightChanged);
            yield break;
        }

        float half = lineFadeDuration * 0.5f;
        float t = 0f;

        Color startBg = bgChanged ? backgroundImage.color : Color.white;
        Color startLeft = leftChanged ? leftCharacterImage.color : targetLeft;
        Color startRight = rightChanged ? rightCharacterImage.color : targetRight;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);

            if (bgChanged)
            {
                backgroundImage.color = new Color(startBg.r, startBg.g, startBg.b, Mathf.Lerp(startBg.a, 0f, p));
            }
            if (leftChanged)
            {
                leftCharacterImage.color = new Color(startLeft.r, startLeft.g, startLeft.b, Mathf.Lerp(startLeft.a, 0f, p));
            }
            if (rightChanged)
            {
                rightCharacterImage.color = new Color(startRight.r, startRight.g, startRight.b, Mathf.Lerp(startRight.a, 0f, p));
            }
            yield return null;
        }

        ApplyVisualsImmediate(line, targetLeft, targetRight, bgChanged, leftChanged, rightChanged);

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);

            if (bgChanged && line.backgroundSprite != null)
            {
                backgroundImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0f, 1f, p));
            }
            if (leftChanged && line.leftCharacterSprite != null)
            {
                leftCharacterImage.color = new Color(targetLeft.r, targetLeft.g, targetLeft.b, Mathf.Lerp(0f, targetLeft.a, p));
            }
            if (rightChanged && line.rightCharacterSprite != null)
            {
                rightCharacterImage.color = new Color(targetRight.r, targetRight.g, targetRight.b, Mathf.Lerp(0f, targetRight.a, p));
            }
            yield return null;
        }

        ApplyVisualsImmediate(line, targetLeft, targetRight, bgChanged, leftChanged, rightChanged);
    }

    private void ApplyVisualsImmediate(
        IllustratedDialogueLine line,
        Color targetLeft,
        Color targetRight,
        bool bgChanged,
        bool leftChanged,
        bool rightChanged)
    {
        if (backgroundImage != null)
        {
            if (line.backgroundSprite == null)
            {
                backgroundImage.sprite = null;
                backgroundImage.color = new Color(1f, 1f, 1f, 0f);
            }
            else
            {
                if (bgChanged || backgroundImage.sprite == null)
                {
                    backgroundImage.sprite = line.backgroundSprite;
                }
                backgroundImage.color = Color.white;
            }
        }

        ApplySlot(leftCharacterImage, line.leftCharacterSprite, targetLeft, leftChanged);
        ApplySlot(rightCharacterImage, line.rightCharacterSprite, targetRight, rightChanged);
    }

    private void ApplySlot(Image targetImage, Sprite sprite, Color targetColor, bool spriteChanged)
    {
        if (targetImage == null) { return; }

        if (sprite == null)
        {
            targetImage.sprite = null;
            targetImage.color = new Color(targetColor.r, targetColor.g, targetColor.b, 0f);
            return;
        }

        if (spriteChanged || targetImage.sprite == null)
        {
            targetImage.sprite = sprite;
        }
        targetImage.color = targetColor;
    }

    private IEnumerator FadeAndLoadScene(string sceneName)
    {
        if (screenFadeGroup != null && sceneFadeDuration > 0f)
        {
            screenFadeGroup.gameObject.SetActive(true);
            screenFadeGroup.blocksRaycasts = true;

            float t = 0f;
            while (t < sceneFadeDuration)
            {
                t += Time.deltaTime;
                screenFadeGroup.alpha = Mathf.Clamp01(t / sceneFadeDuration);
                yield return null;
            }
            screenFadeGroup.alpha = 1f;
        }

        SceneManager.LoadScene(sceneName);
    }
}