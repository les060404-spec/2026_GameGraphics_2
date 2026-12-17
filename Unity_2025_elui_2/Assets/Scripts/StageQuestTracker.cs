using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

[Serializable]
public class QuestObjectiveEntry
{
    [Tooltip("코드나 이벤트에서 호출할 고유 ID (예: flower, animal, parrot, forest)")]
    public string objectiveId;

    [Tooltip("왼쪽 위에 표시될 항목 문구")]
    public string labelText;

    [HideInInspector]
    public bool isCompleted;
}

[Serializable]
public class StageQuestDefinition
{
    public string questTitle = "상호작용";
    public List<QuestObjectiveEntry> objectives = new List<QuestObjectiveEntry>();

    [Tooltip("모든 항목 완료 시 자동으로 다음 퀘스트 인덱스를 시작하려면 0 이상 입력 (-1이면 사용 안 함)")]
    public int nextQuestIndexOnComplete = -1;

    [Tooltip("모든 항목 완료 시 퀘스트 패널을 자동으로 숨길지 여부")]
    public bool hidePanelOnComplete = false;

    [Tooltip("이 퀘스트의 모든 항목을 완료했을 때 실행할 이벤트 (예: NPC 2 켜기)")]
    public UnityEvent onAllObjectivesCompleted;

    [HideInInspector]
    public bool completionEventFired;
}

public class StageQuestTracker : MonoBehaviour
{
    [Header("왼쪽 위 퀘스트 UI 연결")]
    public GameObject questPanelRoot;
    public TMP_Text titleText;

    [Tooltip("항목들을 보여줄 TMP_Text 슬롯들 (퀘스트 항목 수 이상으로 넉넉히 연결)")]
    public List<TMP_Text> objectiveSlots = new List<TMP_Text>();

    [Header("항목 수에 따른 패널 여백 자동 조절")]
    [Tooltip("체크하면 남은 슬롯을 끄고 활성 항목 수에 맞춰 패널 높이를 자동으로 줄임")]
    public bool autoResizePanelHeight = true;
    [Tooltip("제목 및 상/하단 기본 여백 높이 (픽셀)")]
    public float panelBaseHeight = 56f;
    [Tooltip("항목 1줄당 높이 간격 (픽셀)")]
    public float perObjectiveHeight = 34f;
    [Tooltip("최소 패널 높이 (픽셀)")]
    public float minPanelHeight = 84f;

    [Header("완료 표시 스타일")]
    public bool useStrikethroughOnComplete = true;
    public Color activeObjectiveColor = Color.white;
    public Color completedObjectiveColor = new Color(0.65f, 0.65f, 0.65f, 0.85f);

    [Header("퀘스트 목록 (0번: NPC 1 후 퀘스트 / 1번: NPC 2 후 퀘스트 / 2번: 생명의 잎 등)")]
    public List<StageQuestDefinition> quests = new List<StageQuestDefinition>();

    [Header("시작 시 패널 숨김 여부")]
    public bool hideOnStart = true;

    [Header("디버그 로그 출력")]
    public bool logDebugInfo = true;

    private int currentQuestIndex = -1;
    private float initialPanelHeight = -1f;

    void Awake()
    {
        if (questPanelRoot != null)
        {
            RectTransform rt = questPanelRoot.GetComponent<RectTransform>();
            if (rt != null)
            {
                initialPanelHeight = rt.sizeDelta.y;
            }
        }

        if (hideOnStart && questPanelRoot != null)
        {
            questPanelRoot.SetActive(false);
        }
    }

    public void HideQuestPanel()
    {
        if (questPanelRoot != null)
        {
            questPanelRoot.SetActive(false);
        }
    }

    private void EnsurePanelHierarchyVisible()
    {
        if (questPanelRoot == null) { return; }

        Transform cur = questPanelRoot.transform.parent;
        while (cur != null)
        {
            if (!cur.gameObject.activeSelf)
            {
                cur.gameObject.SetActive(true);
            }
            cur = cur.parent;
        }

        CanvasGroup cg = questPanelRoot.GetComponent<CanvasGroup>();
        if (cg != null && cg.alpha <= 0.01f)
        {
            cg.alpha = 1f;
        }

        questPanelRoot.SetActive(true);
    }

    public void StartQuest(int questIndex)
    {
        if (quests == null || questIndex < 0 || questIndex >= quests.Count)
        {
            Debug.LogWarning($"[StageQuestTracker] 잘못된 questIndex: {questIndex}");
            return;
        }

        currentQuestIndex = questIndex;
        StageQuestDefinition q = quests[currentQuestIndex];
        q.completionEventFired = false;

        if (q.objectives != null)
        {
            foreach (var obj in q.objectives)
            {
                obj.isCompleted = false;
            }
        }

        EnsurePanelHierarchyVisible();
        RefreshUI();

        if (logDebugInfo)
        {
            Debug.Log($"[StageQuestTracker] StartQuest({questIndex}) 실행됨 - 제목: {q.questTitle}, 항목 수: {(q.objectives != null ? q.objectives.Count : 0)}");
        }
    }

    public void CompleteObjective(string objectiveId)
    {
        if (string.IsNullOrWhiteSpace(objectiveId)) { return; }

        StageQuestDefinition targetQuest = GetCurrentQuest();
        if (targetQuest == null) { return; }

        bool changed = false;
        if (targetQuest.objectives != null)
        {
            foreach (var obj in targetQuest.objectives)
            {
                if (!obj.isCompleted && string.Equals(obj.objectiveId.Trim(), objectiveId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    obj.isCompleted = true;
                    changed = true;
                }
            }
        }

        if (changed)
        {
            RefreshUI();
            CheckAllCompleted(targetQuest);
        }
    }

    public void CompleteObjectiveByIndex(int index)
    {
        StageQuestDefinition targetQuest = GetCurrentQuest();
        if (targetQuest == null || targetQuest.objectives == null) { return; }
        if (index < 0 || index >= targetQuest.objectives.Count) { return; }

        if (!targetQuest.objectives[index].isCompleted)
        {
            targetQuest.objectives[index].isCompleted = true;
            RefreshUI();
            CheckAllCompleted(targetQuest);
        }
    }

    public bool IsObjectiveActive(string objectiveId)
    {
        if (string.IsNullOrWhiteSpace(objectiveId)) { return false; }

        StageQuestDefinition currentQuest = GetCurrentQuest();
        if (currentQuest == null || currentQuest.objectives == null) { return false; }

        string target = objectiveId.Trim();
        foreach (var obj in currentQuest.objectives)
        {
            if (obj == null || string.IsNullOrWhiteSpace(obj.objectiveId)) { continue; }
            if (string.Equals(obj.objectiveId.Trim(), target, StringComparison.OrdinalIgnoreCase))
            {
                return !obj.isCompleted;
            }
        }

        return false;
    }

    private StageQuestDefinition GetCurrentQuest()
    {
        if (quests == null || currentQuestIndex < 0 || currentQuestIndex >= quests.Count)
        {
            return null;
        }
        return quests[currentQuestIndex];
    }

    private void CheckAllCompleted(StageQuestDefinition q)
    {
        if (q == null || q.completionEventFired || q.objectives == null || q.objectives.Count == 0)
        {
            return;
        }

        foreach (var obj in q.objectives)
        {
            if (!obj.isCompleted) { return; }
        }

        q.completionEventFired = true;
        q.onAllObjectivesCompleted?.Invoke();

        if (q.hidePanelOnComplete)
        {
            HideQuestPanel();
        }

        if (q.nextQuestIndexOnComplete >= 0 && q.nextQuestIndexOnComplete < quests.Count && q.nextQuestIndexOnComplete != currentQuestIndex)
        {
            StartQuest(q.nextQuestIndexOnComplete);
        }
    }

    public void RefreshUI()
    {
        StageQuestDefinition q = GetCurrentQuest();
        if (q == null) { return; }

        if (titleText != null)
        {
            titleText.text = q.questTitle;
        }

        int objCount = (q.objectives != null) ? q.objectives.Count : 0;
        int activeSlotCount = 0;

        for (int i = 0; i < objectiveSlots.Count; i++)
        {
            TMP_Text slot = objectiveSlots[i];
            if (slot == null) { continue; }

            if (i < objCount)
            {
                QuestObjectiveEntry item = q.objectives[i];
                slot.gameObject.SetActive(true);
                activeSlotCount++;

                string cleanLabel = item.labelText;
                if (item.isCompleted)
                {
                    slot.text = useStrikethroughOnComplete
                        ? $"• <s>{cleanLabel}</s>"
                        : $"✓ {cleanLabel}";
                    slot.color = completedObjectiveColor;
                }
                else
                {
                    slot.text = $"• {cleanLabel}";
                    slot.color = activeObjectiveColor;
                }
            }
            else
            {
                slot.gameObject.SetActive(false);
            }
        }

        ApplyPanelHeight(activeSlotCount);
    }

    private void ApplyPanelHeight(int activeCount)
    {
        if (!autoResizePanelHeight || questPanelRoot == null) { return; }

        RectTransform rt = questPanelRoot.GetComponent<RectTransform>();
        if (rt == null) { return; }

        float targetHeight = Mathf.Max(minPanelHeight, panelBaseHeight + perObjectiveHeight * Mathf.Max(1, activeCount));
        if (initialPanelHeight > 0f && activeCount >= objectiveSlots.Count)
        {
            targetHeight = Mathf.Max(targetHeight, initialPanelHeight);
        }

        Vector2 size = rt.sizeDelta;
        size.y = targetHeight;
        rt.sizeDelta = size;
    }

    public bool IsQuestCompleted(int questIndex)
    {
        if (quests == null || questIndex < 0 || questIndex >= quests.Count)
        {
            return false;
        }
        return quests[questIndex].completionEventFired;
    }
}