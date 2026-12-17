using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[Serializable]
public class StoryLineEntry
{
    public string speaker;

    [TextArea(2, 5)]
    public string text;

    [Header("배경 및 양옆 캐릭터 일러스트")]
    public Sprite backgroundSprite;
    public Sprite leftCharacterSprite;
    public Sprite rightCharacterSprite;

    [Header("말풍선 강조 (선택)")]
    public bool highlightActiveSpeaker = true;
}

public class StorySceneController : MonoBehaviour
{
    [Header("배경 및 양옆 캐릭터 UI 연결")]
    public Image backgroundImage;
    public Image leftCharacterImage;
    public Image rightCharacterImage;

    [Header("이름표 및 대사 UI 연결")]
    public GameObject dialoguePanelObj;
    public GameObject speakerBoxObj;
    public TMP_Text speakerText;
    public TMP_Text narrationText;

    [Header("부드러운 전환 설정")]
    public CanvasGroup screenFadeGroup;
    public float lineFadeDuration = 0.25f;
    public float sceneFadeDuration = 0.7f;

    [Header("화자 강조 색상 (선택)")]
    public Color activeSpeakerColor = Color.white;
    public Color inactiveSpeakerColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("스토리 대사 및 일러스트")]
    public List<StoryLineEntry> lines = new List<StoryLineEntry>();

    [Header("종료 후 이동할 씬")]
    public string nextSceneName = "Ending";

    private int currentIndex = 0;
    private bool isTransitioning = false;
    private Coroutine lineRoutine;

    void Start()
    {
        int count = (lines == null) ? -1 : lines.Count;
        Debug.Log($"[StorySceneController] Start -> scene:{gameObject.scene.name}, obj:{gameObject.name}, count:{count}, next:{nextSceneName}");

        if (lines == null || lines.Count == 0)
        {
            Debug.LogError("[StorySceneController] 실행 시 lines 개수가 0입니다! 씬 저장 상태나 인스펙터 값을 확인하세요.");
            if (narrationText != null)
            {
                narrationText.text = "[디버그] 실행 시 Lines가 0개라 자동 씬 이동을 멈췄습니다.";
            }
            return;
        }

        if (screenFadeGroup != null)
        {
            screenFadeGroup.gameObject.SetActive(true);
            screenFadeGroup.alpha = 0f;
            screenFadeGroup.blocksRaycasts = false;
        }

        currentIndex = 0;
        isTransitioning = false;
        lineRoutine = StartCoroutine(ShowLineSmooth(currentIndex, false));
    }

    void Update()
    {
        if (isTransitioning) { return; }
        if (lines == null || lines.Count == 0) { return; }

        if (IsAdvancePressed())
        {
            AdvanceLine();
        }
    }

    bool IsAdvancePressed()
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

    void AdvanceLine()
    {
        if (currentIndex + 1 < lines.Count)
        {
            currentIndex++;
            Debug.Log($"[StorySceneController] {currentIndex + 1} / {lines.Count} 줄 출력");
            if (lineRoutine != null) { StopCoroutine(lineRoutine); }
            lineRoutine = StartCoroutine(ShowLineSmooth(currentIndex, true));
        }
        else
        {
            isTransitioning = true;
            Debug.Log($"[StorySceneController] 마지막 줄 완료 -> {nextSceneName} 이동");
            StartCoroutine(FadeAndLoadNextScene());
        }
    }

    IEnumerator ShowLineSmooth(int idx, bool fadeImages)
    {
        if (idx < 0 || idx >= lines.Count) { yield break; }

        StoryLineEntry line = lines[idx];

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(true);
        }

        bool hasSpeaker = !string.IsNullOrWhiteSpace(line.speaker);

        if (speakerBoxObj != null)
        {
            speakerBoxObj.SetActive(hasSpeaker);
        }

        if (speakerText != null)
        {
            speakerText.text = hasSpeaker ? line.speaker : "";
            speakerText.gameObject.SetActive(hasSpeaker);
        }

        if (narrationText != null)
        {
            narrationText.text = line.text;
        }

        Color targetLeftColor = line.highlightActiveSpeaker && IsLeftSpeaker(line.speaker)
            ? activeSpeakerColor
            : inactiveSpeakerColor;
        Color targetRightColor = line.highlightActiveSpeaker && IsRightSpeaker(line.speaker)
            ? activeSpeakerColor
            : inactiveSpeakerColor;

        // 각 슬롯별로 스프라이트가 실제로 바뀌는지 검사 (같은 스프라이트면 페이드 안 함)
        bool bgChanged = backgroundImage != null &&
                         line.backgroundSprite != null &&
                         backgroundImage.sprite != line.backgroundSprite;

        bool leftChanged = leftCharacterImage != null &&
                           (leftCharacterImage.gameObject.activeSelf != (line.leftCharacterSprite != null) ||
                            leftCharacterImage.sprite != line.leftCharacterSprite);

        bool rightChanged = rightCharacterImage != null &&
                            (rightCharacterImage.gameObject.activeSelf != (line.rightCharacterSprite != null) ||
                             rightCharacterImage.sprite != line.rightCharacterSprite);

        bool anyVisualChanged = bgChanged || leftChanged || rightChanged;

        if (!fadeImages || !anyVisualChanged || lineFadeDuration <= 0f)
        {
            ApplyVisualsImmediate(line, targetLeftColor, targetRightColor, bgChanged, leftChanged, rightChanged);
            yield break;
        }

        float half = lineFadeDuration * 0.5f;
        float t = 0f;

        Color startBg = bgChanged ? backgroundImage.color : Color.white;
        Color startLeft = leftChanged ? leftCharacterImage.color : targetLeftColor;
        Color startRight = rightChanged ? rightCharacterImage.color : targetRightColor;

        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);

            if (bgChanged)
            {
                backgroundImage.color = new Color(startBg.r, startBg.g, startBg.b, Mathf.Lerp(startBg.a, 0.25f, p));
            }
            if (leftChanged && leftCharacterImage.gameObject.activeSelf)
            {
                leftCharacterImage.color = new Color(startLeft.r, startLeft.g, startLeft.b, Mathf.Lerp(startLeft.a, 0f, p));
            }
            if (rightChanged && rightCharacterImage.gameObject.activeSelf)
            {
                rightCharacterImage.color = new Color(startRight.r, startRight.g, startRight.b, Mathf.Lerp(startRight.a, 0f, p));
            }
            yield return null;
        }

        // 바뀐 슬롯만 새 스프라이트 적용
        ApplyVisualsImmediate(line, targetLeftColor, targetRightColor, bgChanged, leftChanged, rightChanged);

        t = 0f;
        while (t < half)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / half);

            if (bgChanged)
            {
                backgroundImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, p));
            }
            if (leftChanged && leftCharacterImage.gameObject.activeSelf)
            {
                leftCharacterImage.color = new Color(targetLeftColor.r, targetLeftColor.g, targetLeftColor.b, Mathf.Lerp(0f, targetLeftColor.a, p));
            }
            if (rightChanged && rightCharacterImage.gameObject.activeSelf)
            {
                rightCharacterImage.color = new Color(targetRightColor.r, targetRightColor.g, targetRightColor.b, Mathf.Lerp(0f, targetRightColor.a, p));
            }
            yield return null;
        }

        ApplyVisualsImmediate(line, targetLeftColor, targetRightColor, bgChanged, leftChanged, rightChanged);
    }

    private void ApplyVisualsImmediate(
        StoryLineEntry line,
        Color targetLeftColor,
        Color targetRightColor,
        bool bgChanged,
        bool leftChanged,
        bool rightChanged)
    {
        if (backgroundImage != null && line.backgroundSprite != null)
        {
            if (bgChanged || backgroundImage.sprite == null)
            {
                backgroundImage.sprite = line.backgroundSprite;
            }
            backgroundImage.color = Color.white;
        }

        ApplyCharacterSlot(leftCharacterImage, line.leftCharacterSprite, targetLeftColor, leftChanged);
        ApplyCharacterSlot(rightCharacterImage, line.rightCharacterSprite, targetRightColor, rightChanged);
    }

    private bool IsLeftSpeaker(string speaker)
    {
        if (string.IsNullOrWhiteSpace(speaker)) { return false; }
        return speaker.Contains("고양이");
    }

    private bool IsRightSpeaker(string speaker)
    {
        if (string.IsNullOrWhiteSpace(speaker)) { return false; }
        return speaker.Contains("앵무새");
    }

    private void ApplyCharacterSlot(Image targetImage, Sprite sprite, Color targetColor, bool spriteChanged)
    {
        if (targetImage == null) { return; }

        if (sprite == null)
        {
            targetImage.gameObject.SetActive(false);
            return;
        }

        targetImage.gameObject.SetActive(true);
        if (spriteChanged || targetImage.sprite == null)
        {
            targetImage.sprite = sprite;
        }
        targetImage.color = targetColor;
    }

    IEnumerator FadeAndLoadNextScene()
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

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}