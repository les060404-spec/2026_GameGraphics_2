using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class LifeLeafPlantMiniGame : MonoBehaviour
{
    [System.Serializable]
    public class LeafDraggableSlot
    {
        public string slotId = "life_leaf";
        public RectTransform itemRect;     // 끌어서 옮길 생명의 잎 UI
        public RectTransform socketTarget; // 빈 땅/제단 위 심을 자리
        public float snapDistance = 85f;   // 딱 맞춰지는 반경 (픽셀)
    }

    [Header("퍼즐 패널 및 완료 연출")]
    public GameObject plantPanel;
    public GameObject completionIllustrationObj;      // 다 심은 뒤 펼쳐질 일러스트 UI (선택)
    public float illustrationFadeDuration = 1.0f;
    public float snapToIllustrationDelay = 0.35f;
    public float illustrationDuration = 2.0f;
    public bool closePanelAfterComplete = true;
    public RectTransform scatterAreaRect;
    public float scatterPadding = 80f;

    [Header("나무 주변 반짝임 파티클 제어")]
    [Tooltip("퍼즐 완료 시 나무 주변에서 반짝일 Particle System")]
    public ParticleSystem treeSparkleParticle;
    [Tooltip("체크하면 퍼즐 완료 시 파티클 재생, 끄면 재생하지 않음")]
    public bool enableSparkleOnComplete = true;
    [Tooltip("체크하면 퍼즐이 열릴 때 기존 파티클을 끔")]
    public bool stopSparkleOnOpen = true;

    [Header("NPC 4 등장 연결")]
    [Tooltip("퍼즐 완료 후 등장시킬 NPC 4 오브젝트 (초기에는 비활성화 권장)")]
    public GameObject npc4Object;
    [Tooltip("파티클 재생 후 NPC 4가 나타나기까지 기다릴 시간(초)")]
    public float npc4AppearDelay = 2.0f;
    [Tooltip("NPC 4가 켜질 때 자동으로 대사를 시작할 컴포넌트 (선택, 비우면 플레이어가 직접 상호작용)")]
    public Component npc4DialogueComponent;
    [Tooltip("NPC 4 등장 후 자동 대사 시작 전 대기 시간(초)")]
    public float npc4DialogueStartDelay = 0.3f;
    [Tooltip("체크하면 NPC 4 등장 시 입력/상호작용 블록을 해제")]
    public bool releaseBlockOnNpc4Spawn = true;

    [Header("부족 멘트 및 전용 대화창 (타입 무관 연결 가능)")]
    [Tooltip("씬 5 전용 대화창 컴포넌트(IllustratedDialogueBox 등)가 있으면 연결 (선택)")]
    public Component messageDialogueComponent;
    [Tooltip("직접 문구를 띄울 TMP_Text가 있으면 연결 (선택)")]
    public TMP_Text messageBodyText;
    public GameObject dialoguePanelObj;
    public string missingLeafMessage = "생명의 잎이 필요하다";
    public float eCloseCooldown = 0.25f;

    [Header("슬롯 연결 (기본 1개: 생명의 잎)")]
    public List<LeafDraggableSlot> slots = new List<LeafDraggableSlot>();

    [Header("생명의 잎 보유 판정")]
    public GameObject lifeLeafStatusObj;
    public bool hasLifeLeaf = true;
    [Tooltip("체크하면 생명의 잎이 없을 때 퍼즐 대신 안내 문구를 띄움")]
    public bool requireLifeLeaf = false;

    [Header("완료 시 추가 이벤트 (퀘스트 체크 등)")]
    public UnityEvent onPuzzleCompleted;

    public static bool IsPlaying { get; private set; }
    public static bool IsBlockingInteraction { get; private set; }

    private readonly Dictionary<RectTransform, LeafDraggableSlot> rectToSlot = new Dictionary<RectTransform, LeafDraggableSlot>();
    private readonly HashSet<int> lockedSlotIndices = new HashSet<int>();
    private RectTransform draggingRect;
    private Vector2 dragOffset;
    private bool isTransitioning = false;
    private bool isWaitingForMissingClose = false;
    private float closeCooldownTimer = 0f;

    void Awake()
    {
        IsPlaying = false;
        IsBlockingInteraction = false;
        isWaitingForMissingClose = false;
        closeCooldownTimer = 0f;
        SetupDragHandlers();

        if (plantPanel != null)
        {
            plantPanel.SetActive(false);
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
            if (closeCooldownTimer <= 0f && !isWaitingForMissingClose)
            {
                closeCooldownTimer = 0f;
                IsBlockingInteraction = false;
            }
        }

        if (!isWaitingForMissingClose) { return; }

        Keyboard kb = Keyboard.current;
        bool pressedE = (kb != null && kb.eKey.wasPressedThisFrame) || Input.GetKeyDown(KeyCode.E);

        if (pressedE)
        {
            DismissMissingMessageWindow();
        }
    }

    public void SetSparkleEnabled(bool enabled)
    {
        enableSparkleOnComplete = enabled;
        if (!enabled)
        {
            StopTreeSparkle();
        }
    }

    public void PlayTreeSparkle()
    {
        if (!enableSparkleOnComplete || treeSparkleParticle == null) { return; }

        if (!treeSparkleParticle.gameObject.activeSelf)
        {
            treeSparkleParticle.gameObject.SetActive(true);
        }

        ParticleSystemRenderer psr = treeSparkleParticle.GetComponent<ParticleSystemRenderer>();
        if (psr != null && psr.sortingOrder < 20)
        {
            psr.sortingOrder = 20;
        }

        treeSparkleParticle.Clear(true);
        treeSparkleParticle.Play(true);
    }

    public void StopTreeSparkle()
    {
        if (treeSparkleParticle == null) { return; }
        treeSparkleParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void SpawnNpc4AndStartDialogue()
    {
        if (npc4Object != null && !npc4Object.activeSelf)
        {
            npc4Object.SetActive(true);
        }

        if (releaseBlockOnNpc4Spawn)
        {
            IsBlockingInteraction = false;
        }

        if (npc4DialogueComponent != null)
        {
            StartCoroutine(StartNpc4DialogueRoutine());
        }
    }

    private IEnumerator StartNpc4DialogueRoutine()
    {
        if (npc4DialogueStartDelay > 0f)
        {
            yield return new WaitForSeconds(npc4DialogueStartDelay);
        }

        if (npc4DialogueComponent == null) { yield break; }

        if (!npc4DialogueComponent.gameObject.activeInHierarchy)
        {
            npc4DialogueComponent.gameObject.SetActive(true);
        }

        string[] startMethodNames =
        {
            "StartDialogue", "OpenDialogue", "ShowDialogue", "BeginDialogue", "TriggerDialogue", "Say"
        };

        for (int i = 0; i < startMethodNames.Length; i++)
        {
            MethodInfo method = npc4DialogueComponent.GetType().GetMethod(
                startMethodNames[i],
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null);

            if (method != null)
            {
                method.Invoke(npc4DialogueComponent, null);
                break;
            }
        }
    }

    private void DismissMissingMessageWindow()
    {
        isWaitingForMissingClose = false;
        isTransitioning = false;
        closeCooldownTimer = Mathf.Max(0.25f, eCloseCooldown);
        IsBlockingInteraction = true;

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(false);
        }

        if (messageDialogueComponent != null)
        {
            var closeMethod = messageDialogueComponent.GetType().GetMethod(
                "CloseDialogue",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null)
                ?? messageDialogueComponent.GetType().GetMethod(
                "HideDialogue",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, System.Type.EmptyTypes, null);

            if (closeMethod != null)
            {
                closeMethod.Invoke(messageDialogueComponent, null);
            }
        }
    }

    private void SetupDragHandlers()
    {
        rectToSlot.Clear();

        for (int i = 0; i < slots.Count; i++)
        {
            LeafDraggableSlot slot = slots[i];
            if (slot == null || slot.itemRect == null) { continue; }

            rectToSlot[slot.itemRect] = slot;

            Graphic graphic = slot.itemRect.GetComponent<Graphic>();
            if (graphic != null)
            {
                graphic.raycastTarget = true;
            }

            LeafItemDragRelay relay = slot.itemRect.GetComponent<LeafItemDragRelay>();
            if (relay == null)
            {
                relay = slot.itemRect.gameObject.AddComponent<LeafItemDragRelay>();
            }
            relay.owner = this;
            relay.targetRect = slot.itemRect;
        }
    }

    public void SyncLeafStatus()
    {
        if (lifeLeafStatusObj == null) { return; }

        Text legacyText = lifeLeafStatusObj.GetComponentInChildren<Text>(true);
        if (legacyText != null && !string.IsNullOrWhiteSpace(legacyText.text))
        {
            string t = legacyText.text.Trim();
            if (t.Contains("미획득")) { hasLifeLeaf = false; return; }
            if (t.Contains("획득")) { hasLifeLeaf = true; return; }
        }

        Component[] components = lifeLeafStatusObj.GetComponentsInChildren<Component>(true);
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
                    if (t.Contains("미획득")) { hasLifeLeaf = false; return; }
                    if (t.Contains("획득")) { hasLifeLeaf = true; return; }
                }
            }
        }
    }

    public void OpenPlantMiniGame()
    {
        StopAllCoroutines();
        SetupDragHandlers();
        SyncLeafStatus();

        if (stopSparkleOnOpen)
        {
            StopTreeSparkle();
        }

        if (requireLifeLeaf && !hasLifeLeaf)
        {
            isTransitioning = true;
            isWaitingForMissingClose = true;
            IsBlockingInteraction = true;
            ShowMissingLeafMessage();
            return;
        }

        lockedSlotIndices.Clear();
        draggingRect = null;
        isTransitioning = false;
        isWaitingForMissingClose = false;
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

        if (plantPanel != null)
        {
            plantPanel.SetActive(true);
        }

        ScatterItemsRandomly();
    }

    public void ClosePlantMiniGame()
    {
        ClosePlantMiniGame(true);
    }

    private void ClosePlantMiniGame(bool hideDialoguePanel)
    {
        IsPlaying = false;
        draggingRect = null;

        if (!isWaitingForMissingClose)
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

        if (plantPanel != null)
        {
            plantPanel.SetActive(false);
        }
    }

    private void ScatterItemsRandomly()
    {
        Rect area = scatterAreaRect != null ? scatterAreaRect.rect : new Rect(-400f, -250f, 800f, 500f);
        float halfW = Mathf.Max(40f, area.width * 0.5f - scatterPadding);
        float halfH = Mathf.Max(40f, area.height * 0.5f - scatterPadding);

        for (int i = 0; i < slots.Count; i++)
        {
            LeafDraggableSlot slot = slots[i];
            if (slot == null || slot.itemRect == null) { continue; }

            slot.itemRect.gameObject.SetActive(true);
            float randX = Random.Range(-halfW, halfW);
            float randY = Random.Range(-halfH, halfH);
            slot.itemRect.anchoredPosition = new Vector2(randX, randY);
        }
    }

    public void BeginItemDrag(RectTransform itemRect, PointerEventData eventData)
    {
        if (!IsPlaying || isTransitioning || isWaitingForMissingClose || itemRect == null || eventData == null) { return; }
        if (!rectToSlot.TryGetValue(itemRect, out LeafDraggableSlot slot)) { return; }

        int slotIdx = slots.IndexOf(slot);
        if (slotIdx >= 0 && lockedSlotIndices.Contains(slotIdx)) { return; }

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
        if (!IsPlaying || isTransitioning || isWaitingForMissingClose || draggingRect == null || draggingRect != itemRect || eventData == null) { return; }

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

        if (rectToSlot.TryGetValue(draggingRect, out LeafDraggableSlot slot) && slot.socketTarget != null)
        {
            float dist = Vector2.Distance(draggingRect.position, slot.socketTarget.position);
            float thresholdWorld = slot.snapDistance * slot.socketTarget.lossyScale.x;

            if (dist <= thresholdWorld)
            {
                draggingRect.position = slot.socketTarget.position;
                int slotIdx = slots.IndexOf(slot);
                if (slotIdx >= 0)
                {
                    lockedSlotIndices.Add(slotIdx);
                }
                EvaluatePlantProgress();
            }
        }

        draggingRect = null;
    }

    private void EvaluatePlantProgress()
    {
        int validSlotCount = 0;
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null && slots[i].itemRect != null)
            {
                validSlotCount++;
            }
        }

        if (validSlotCount > 0 && lockedSlotIndices.Count >= validSlotCount)
        {
            isTransitioning = true;
            IsBlockingInteraction = true;
            StartCoroutine(CompletePlantRoutine());
        }
    }

    private IEnumerator CompletePlantRoutine()
    {
        if (snapToIllustrationDelay > 0f)
        {
            yield return new WaitForSeconds(snapToIllustrationDelay);
        }

        if (closePanelAfterComplete && plantPanel != null)
        {
            plantPanel.SetActive(false);
        }

        IsPlaying = false;

        if (completionIllustrationObj != null)
        {
            completionIllustrationObj.SetActive(true);
            float t = 0f;
            while (t < illustrationFadeDuration)
            {
                t += Time.deltaTime;
                SetIllustrationAlpha(Mathf.Clamp01(t / Mathf.Max(0.01f, illustrationFadeDuration)));
                yield return null;
            }
            SetIllustrationAlpha(1f);

            if (illustrationDuration > 0f)
            {
                yield return new WaitForSeconds(illustrationDuration);
            }

            completionIllustrationObj.SetActive(false);
            SetIllustrationAlpha(0f);
        }

        PlayTreeSparkle();
        onPuzzleCompleted?.Invoke();

        if (npc4AppearDelay > 0f)
        {
            yield return new WaitForSeconds(npc4AppearDelay);
        }

        SpawnNpc4AndStartDialogue();
        isTransitioning = false;
    }

    private void SetIllustrationAlpha(float alpha)
    {
        if (completionIllustrationObj == null) { return; }

        CanvasGroup cg = completionIllustrationObj.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = alpha;
            return;
        }

        Graphic g = completionIllustrationObj.GetComponent<Graphic>();
        if (g != null)
        {
            Color c = g.color;
            c.a = alpha;
            g.color = c;
        }
    }

    private void ShowMissingLeafMessage()
    {
        if (string.IsNullOrEmpty(missingLeafMessage)) { return; }

        if (messageBodyText != null)
        {
            messageBodyText.text = missingLeafMessage;
        }

        if (dialoguePanelObj != null)
        {
            dialoguePanelObj.SetActive(true);
            dialoguePanelObj.transform.SetAsLastSibling();

            if (messageBodyText == null)
            {
                TMP_Text tmp = dialoguePanelObj.GetComponentInChildren<TMP_Text>(true);
                if (tmp != null)
                {
                    tmp.text = missingLeafMessage;
                }
            }
            return;
        }

        if (messageDialogueComponent != null)
        {
            if (!messageDialogueComponent.gameObject.activeInHierarchy)
            {
                messageDialogueComponent.gameObject.SetActive(true);
            }

            string[] candidateMethodNames =
            {
                "ShowMessage", "ShowDialogue", "ShowText", "SetMessage",
                "OpenDialogue", "StartDialogue", "DisplayMessage"
            };

            for (int i = 0; i < candidateMethodNames.Length; i++)
            {
                MethodInfo method = messageDialogueComponent.GetType().GetMethod(
                    candidateMethodNames[i],
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (method != null && method.GetParameters().Length == 1 && method.GetParameters()[0].ParameterType == typeof(string))
                {
                    method.Invoke(messageDialogueComponent, new object[] { missingLeafMessage });
                    break;
                }
            }
        }
    }
}

public class LeafItemDragRelay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public LifeLeafPlantMiniGame owner;
    public RectTransform targetRect;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (owner != null)
        {
            owner.BeginItemDrag(targetRect != null ? targetRect : transform as RectTransform, eventData);
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (owner != null)
        {
            owner.DragItem(targetRect != null ? targetRect : transform as RectTransform, eventData);
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (owner != null)
        {
            owner.EndItemDrag(targetRect != null ? targetRect : transform as RectTransform, eventData);
        }
    }
}