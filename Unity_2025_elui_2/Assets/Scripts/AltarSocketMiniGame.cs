using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AltarSocketMiniGame : MonoBehaviour
{
    public enum AltarItemType
    {
        MemoryCrystal, // 기억의 수정
        LifeLeaf,      // 생명의 잎
        AncientStone   // 고대의 석판 / 문양석
    }

    [System.Serializable]
    public class AltarDraggableSlot
    {
        public AltarItemType itemType;
        public RectTransform itemRect;     // 끌어서 옮길 아이템 UI
        public RectTransform socketTarget; // 제단 위 맞출 자리
        public float snapDistance = 85f;   // 딱 맞춰지는 반경 (픽셀)
    }

    [Header("패널, 일러스트, 부족 멘트 및 씬 이동")]
    public GameObject altarPanel;
    public GameObject completionIllustrationObj;    // 다 올린 뒤 펼쳐질 일러스트 UI
    public float illustrationFadeDuration = 1.0f;    // 일러스트가 서서히 나타나는 시간 (초)
    public DialogueBox dialogueBox;                 // Canvas에 붙은 Dialogue Box 컴포넌트
    public GameObject dialoguePanelObj;             // 하단 대화창 패널 (DialoguePanel)
    public string insufficientItemsMessage = "물품이 부족합니다";
    public float eCloseCooldown = 0.25f;             // E키로 창 닫은 직후 재상호작용 방지 시간 (초)
    public float snapToIllustrationDelay = 0.35f;    // 마지막 아이템 스냅 후 일러스트 뜨기까지 대기 시간
    public float illustrationDuration = 2.5f;        // 일러스트가 다 보인 뒤 씬 2 이동까지 대기 시간
    public RectTransform scatterAreaRect;
    public float scatterPadding = 80f;
    public string nextSceneName = "Scene 2";

    [Header("슬롯 연결")]
    public List<AltarDraggableSlot> slots = new List<AltarDraggableSlot>();

    [Header("좌측 상단 획득 상태 표시 오브젝트 (비워두면 아래 체크박스 사용)")]
    public GameObject memoryCrystalStatusObj;
    public GameObject lifeLeafStatusObj;
    public GameObject ancientStoneStatusObj;

    [Header("현재 아이템 획득 여부 (자동 갱신되거나 수동 체크 가능)")]
    public bool hasMemoryCrystal = false;
    public bool hasLifeLeaf = false;
    public bool hasAncientStone = false;

    public static bool IsPlaying { get; private set; }
    public static bool IsBlockingInteraction { get; private set; }

    private readonly Dictionary<RectTransform, AltarDraggableSlot> rectToSlot = new Dictionary<RectTransform, AltarDraggableSlot>();
    private readonly HashSet<AltarItemType> lockedItems = new HashSet<AltarItemType>();
    private RectTransform draggingRect;
    private Vector2 dragOffset;
    private bool isTransitioning = false;
    private bool isWaitingForInsufficientClose = false;
    private float closeCooldownTimer = 0f;

    void Awake()
    {
        IsPlaying = false;
        IsBlockingInteraction = false;
        isWaitingForInsufficientClose = false;
        closeCooldownTimer = 0f;
        SetupDragHandlers();

        if (altarPanel != null)
        {
            altarPanel.SetActive(false);
        }

        if (completionIllustrationObj != null)
        {
            SetIllustrationAlpha(0f);
            completionIllustrationObj.SetActive(false);
        }

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }
    }

    void Update()
    {
        if (closeCooldownTimer > 0f)
        {
            closeCooldownTimer -= Time.deltaTime;
            if (closeCooldownTimer <= 0f && !isWaitingForInsufficientClose)
            {
                closeCooldownTimer = 0f;
                IsBlockingInteraction = false;
            }
        }

        if (!isWaitingForInsufficientClose) { return; }

        Keyboard kb = Keyboard.current;
        bool pressedE = (kb != null && kb.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);

        if (pressedE)
        {
            DismissInsufficientMessageWindow();
        }
    }

    private void DismissInsufficientMessageWindow()
    {
        isWaitingForInsufficientClose = false;
        isTransitioning = false;
        closeCooldownTimer = Mathf.Max(0.25f, eCloseCooldown);
        IsBlockingInteraction = true;

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }

        if (dialogueBox != null)
        {
            var closeMethod = dialogueBox.GetType().GetMethod(
                "CloseDialogue",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null)
                ?? dialogueBox.GetType().GetMethod(
                "HideDialogue",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null);

            if (closeMethod != null)
            {
                closeMethod.Invoke(dialogueBox, null);
            }
        }
    }

    private void SetupDragHandlers()
    {
        rectToSlot.Clear();

        for (int i = 0; i < slots.Count; i++)
        {
            AltarDraggableSlot slot = slots[i];
            if (slot == null || slot.itemRect == null) { continue; }

            rectToSlot[slot.itemRect] = slot;

            Graphic graphic = slot.itemRect.GetComponent<Graphic>();
            if (graphic != null)
            {
                graphic.raycastTarget = true;
            }

            AltarItemDragRelay relay = slot.itemRect.GetComponent<AltarItemDragRelay>();
            if (relay == null)
            {
                relay = slot.itemRect.gameObject.AddComponent<AltarItemDragRelay>();
            }
            relay.owner = this;
            relay.targetRect = slot.itemRect;
        }
    }

    public void SyncOwnedFromStatusTexts()
    {
        if (memoryCrystalStatusObj != null)
        {
            hasMemoryCrystal = IsStatusObjectAcquired(memoryCrystalStatusObj, hasMemoryCrystal);
        }

        if (lifeLeafStatusObj != null)
        {
            hasLifeLeaf = IsStatusObjectAcquired(lifeLeafStatusObj, hasLifeLeaf);
        }

        if (ancientStoneStatusObj != null)
        {
            hasAncientStone = IsStatusObjectAcquired(ancientStoneStatusObj, hasAncientStone);
        }
    }

    private bool IsStatusObjectAcquired(GameObject statusObj, bool fallbackValue)
    {
        if (statusObj == null) { return fallbackValue; }

        Text legacyText = statusObj.GetComponentInChildren<Text>(true);
        if (legacyText != null && !string.IsNullOrWhiteSpace(legacyText.text))
        {
            string t = legacyText.text.Trim();
            if (t.Contains("미획득")) { return false; }
            if (t.Contains("획득")) { return true; }
            return false;
        }

        Component[] components = statusObj.GetComponentsInChildren<Component>(true);
        for (int i = 0; i < components.Length; i++)
        {
            Component comp = components[i];
            if (comp == null) { continue; }

            var textProp = comp.GetType().GetProperty("text");
            if (textProp != null && textProp.PropertyType == typeof(string))
            {
                string t = (textProp.GetValue(comp) as string)?.Trim();
                if (!string.IsNullOrWhiteSpace(t))
                {
                    if (t.Contains("미획득")) { return false; }
                    if (t.Contains("획득")) { return true; }
                    return false;
                }
            }
        }

        return statusObj.activeInHierarchy;
    }

    public void OpenAltarMiniGame()
    {
        StopAllCoroutines();
        SetupDragHandlers();
        SyncOwnedFromStatusTexts();

        lockedItems.Clear();
        draggingRect = null;
        isTransitioning = false;
        isWaitingForInsufficientClose = false;
        closeCooldownTimer = 0f;
        IsPlaying = true;
        IsBlockingInteraction = true;

        if (completionIllustrationObj != null)
        {
            SetIllustrationAlpha(0f);
            completionIllustrationObj.SetActive(false);
        }

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }

        if (altarPanel != null)
        {
            altarPanel.SetActive(true);
        }

        ScatterOwnedItemsRandomly();
    }

    public void CloseAltarMiniGame()
    {
        CloseAltarMiniGame(true);
    }

    private void CloseAltarMiniGame(bool hideDialoguePanel)
    {
        IsPlaying = false;
        draggingRect = null;

        if (!isWaitingForInsufficientClose)
        {
            isTransitioning = false;
            IsBlockingInteraction = false;
        }

        if (completionIllustrationObj != null)
        {
            SetIllustrationAlpha(0f);
            completionIllustrationObj.SetActive(false);
        }

        if (hideDialoguePanel && dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }

        if (altarPanel != null)
        {
            altarPanel.SetActive(false);
        }
    }

    private bool IsItemOwned(AltarItemType type)
    {
        switch (type)
        {
            case AltarItemType.MemoryCrystal:
                return hasMemoryCrystal;
            case AltarItemType.LifeLeaf:
                return hasLifeLeaf;
            case AltarItemType.AncientStone:
                return hasAncientStone;
            default:
                return false;
        }
    }

    private void ScatterOwnedItemsRandomly()
    {
        Rect area = scatterAreaRect != null ? scatterAreaRect.rect : new Rect(-400f, -250f, 800f, 500f);
        float halfW = Mathf.Max(40f, area.width * 0.5f - scatterPadding);
        float halfH = Mathf.Max(40f, area.height * 0.5f - scatterPadding);

        for (int i = 0; i < slots.Count; i++)
        {
            AltarDraggableSlot slot = slots[i];
            if (slot == null || slot.itemRect == null) { continue; }

            bool owned = IsItemOwned(slot.itemType);
            slot.itemRect.gameObject.SetActive(owned);

            if (owned)
            {
                float randX = Random.Range(-halfW, halfW);
                float randY = Random.Range(-halfH, halfH);
                slot.itemRect.anchoredPosition = new Vector2(randX, randY);
            }
        }
    }

    public void BeginItemDrag(RectTransform itemRect, PointerEventData eventData)
    {
        if (!IsPlaying || isTransitioning || isWaitingForInsufficientClose || itemRect == null || eventData == null) { return; }
        if (!rectToSlot.TryGetValue(itemRect, out AltarDraggableSlot slot)) { return; }
        if (!IsItemOwned(slot.itemType) || lockedItems.Contains(slot.itemType)) { return; }

        draggingRect = itemRect;
        draggingRect.SetAsLastSibling();

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            draggingRect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
        {
            dragOffset = draggingRect.anchoredPosition - localPoint;
        }
        else
        {
            dragOffset = Vector2.zero;
        }
    }

    public void DragItem(RectTransform itemRect, PointerEventData eventData)
    {
        if (!IsPlaying || isTransitioning || isWaitingForInsufficientClose || draggingRect == null || draggingRect != itemRect || eventData == null) { return; }

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            draggingRect.parent as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint))
        {
            draggingRect.anchoredPosition = localPoint + dragOffset;
        }
    }

    public void EndItemDrag(RectTransform itemRect, PointerEventData eventData)
    {
        if (draggingRect == null || draggingRect != itemRect) { return; }

        if (rectToSlot.TryGetValue(draggingRect, out AltarDraggableSlot slot) && slot.socketTarget != null)
        {
            float dist = Vector2.Distance(draggingRect.position, slot.socketTarget.position);
            float thresholdWorld = slot.snapDistance * slot.socketTarget.lossyScale.x;

            if (dist <= thresholdWorld)
            {
                draggingRect.position = slot.socketTarget.position;
                lockedItems.Add(slot.itemType);
                EvaluateAltarProgress();
            }
        }

        draggingRect = null;
    }

    private void EvaluateAltarProgress()
    {
        bool allThreeOwned = hasMemoryCrystal && hasLifeLeaf && hasAncientStone;
        bool allThreeLocked = lockedItems.Contains(AltarItemType.MemoryCrystal)
                           && lockedItems.Contains(AltarItemType.LifeLeaf)
                           && lockedItems.Contains(AltarItemType.AncientStone);

        if (allThreeOwned && allThreeLocked)
        {
            isTransitioning = true;
            IsBlockingInteraction = true;
            StartCoroutine(ShowIllustrationAndLoadNextSceneRoutine());
            return;
        }

        int ownedCount = GetOwnedItemCount();
        if (ownedCount > 0 && lockedItems.Count >= ownedCount && !allThreeOwned)
        {
            isTransitioning = true;
            isWaitingForInsufficientClose = true;
            IsBlockingInteraction = true;
            CloseAltarMiniGame(false);
            ShowInsufficientMessage();
        }
    }

    private int GetOwnedItemCount()
    {
        int count = 0;
        if (hasMemoryCrystal) { count++; }
        if (hasLifeLeaf) { count++; }
        if (hasAncientStone) { count++; }
        return count;
    }

    private void ShowInsufficientMessage()
    {
        if (string.IsNullOrEmpty(insufficientItemsMessage)) { return; }

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(true);
            dialoguePanelObj.transform.SetAsLastSibling();

            Transform[] children = dialoguePanelObj.GetComponentsInChildren<Transform>(true);
            bool appliedBodyText = false;

            for (int i = 0; i < children.Length; i++)
            {
                Transform child = children[i];
                if (child == null || child == dialoguePanelObj.transform) { continue; }

                string lowerName = child.name.ToLower();
                if (lowerName.Contains("portrait") || lowerName.Contains("name"))
                {
                    child.gameObject.SetActive(false);
                    continue;
                }

                Text legacyText = child.GetComponent<Text>();
                if (legacyText != null)
                {
                    if (!appliedBodyText)
                    {
                        child.gameObject.SetActive(true);
                        legacyText.text = insufficientItemsMessage;
                        appliedBodyText = true;
                    }
                    else
                    {
                        child.gameObject.SetActive(false);
                    }
                    continue;
                }

                Component[] comps = child.GetComponents<Component>();
                for (int c = 0; c < comps.Length; c++)
                {
                    if (comps[c] == null) { continue; }
                    var prop = comps[c].GetType().GetProperty("text");
                    if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
                    {
                        if (!appliedBodyText)
                        {
                            child.gameObject.SetActive(true);
                            prop.SetValue(comps[c], insufficientItemsMessage);
                            appliedBodyText = true;
                        }
                        else
                        {
                            child.gameObject.SetActive(false);
                        }
                        break;
                    }
                }
            }
            return;
        }

        if (dialogueBox != null)
        {
            if (!dialogueBox.gameObject.activeInHierarchy)
            {
                dialogueBox.gameObject.SetActive(true);
            }

            string[] candidateMethodNames =
            {
                "ShowMessage", "ShowDialogue", "ShowText", "SetMessage",
                "OpenDialogue", "StartDialogue", "DisplayMessage"
            };

            for (int i = 0; i < candidateMethodNames.Length; i++)
            {
                MethodInfo m1 = dialogueBox.GetType().GetMethod(
                    candidateMethodNames[i],
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(string) }, null);
                if (m1 != null)
                {
                    m1.Invoke(dialogueBox, new object[] { insufficientItemsMessage });
                    break;
                }

                MethodInfo m2 = dialogueBox.GetType().GetMethod(
                    candidateMethodNames[i],
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { typeof(string[]) }, null);
                if (m2 != null)
                {
                    m2.Invoke(dialogueBox, new object[] { new[] { insufficientItemsMessage } });
                    break;
                }
            }
        }
    }

    private void SetIllustrationAlpha(float alpha)
    {
        if (completionIllustrationObj == null) { return; }

        float clamped = Mathf.Clamp01(alpha);

        CanvasGroup cg = completionIllustrationObj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = clamped;
        }

        Image uiImage = completionIllustrationObj.GetComponent<Image>();
        if (uiImage != null)
        {
            Color c = uiImage.color;
            c.a = clamped;
            uiImage.color = c;
        }

        SpriteRenderer sr = completionIllustrationObj.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            Color c = sr.color;
            c.a = clamped;
            sr.color = c;
        }
    }

    private IEnumerator FadeInIllustrationRoutine()
    {
        if (completionIllustrationObj == null) { yield break; }

        SetIllustrationAlpha(0f);
        completionIllustrationObj.SetActive(true);
        completionIllustrationObj.transform.SetAsLastSibling();

        if (illustrationFadeDuration <= 0f)
        {
            SetIllustrationAlpha(1f);
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < illustrationFadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / illustrationFadeDuration);
            SetIllustrationAlpha(t);
            yield return null;
        }

        SetIllustrationAlpha(1f);
    }

    private IEnumerator ShowIllustrationAndLoadNextSceneRoutine()
    {
        if (snapToIllustrationDelay > 0f)
        {
            yield return new WaitForSeconds(snapToIllustrationDelay);
        }

        yield return StartCoroutine(FadeInIllustrationRoutine());

        if (illustrationDuration > 0f)
        {
            yield return new WaitForSeconds(illustrationDuration);
        }

        IsPlaying = false;
        IsBlockingInteraction = false;
        SceneManager.LoadScene(nextSceneName);
    }
}

public class AltarItemDragRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public AltarSocketMiniGame owner;
    public RectTransform targetRect;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (owner != null) { owner.BeginItemDrag(targetRect, eventData); }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (owner != null) { owner.DragItem(targetRect, eventData); }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner != null) { owner.EndItemDrag(targetRect, eventData); }
    }
}