using System;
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
    public Sprite illustration;
}

public class StorySceneController : MonoBehaviour
{
    [Header("UI 연결")]
    public Image illustrationImage;
    public TMP_Text speakerText;
    public TMP_Text narrationText;

    [Header("스토리 대사 및 일러스트")]
    public List<StoryLineEntry> lines = new List<StoryLineEntry>();

    [Header("종료 후 이동할 씬")]
    public string nextSceneName = "Scene 3";

    private int currentIndex = 0;
    private bool isTransitioning = false;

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

        currentIndex = 0;
        isTransitioning = false;
        ShowLine(currentIndex);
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
            ShowLine(currentIndex);
        }
        else
        {
            isTransitioning = true;
            Debug.Log($"[StorySceneController] 마지막 줄 완료 -> {nextSceneName} 이동");
            GoNextScene();
        }
    }

    void ShowLine(int idx)
    {
        if (idx < 0 || idx >= lines.Count) { return; }

        StoryLineEntry line = lines[idx];

        if (speakerText != null)
        {
            speakerText.text = line.speaker;
            speakerText.gameObject.SetActive(!string.IsNullOrEmpty(line.speaker));
        }

        if (narrationText != null)
        {
            narrationText.text = line.text;
        }

        if (line.illustration != null && illustrationImage != null)
        {
            illustrationImage.sprite = line.illustration;
            illustrationImage.color = Color.white;
        }
    }

    void GoNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}