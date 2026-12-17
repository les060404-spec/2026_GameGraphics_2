using UnityEngine;
using UnityEngine.Events;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class QuestInspectable : MonoBehaviour
{
    [Header("퀘스트 연동 설정")]
    public StageQuestTracker questTracker;
    [Tooltip("StageQuestTracker에 등록한 objectiveId와 똑같이 입력")]
    public string objectiveId;
    [Tooltip("체크하면 현재 활성화된 퀘스트의 미완료 objectiveId일 때만 느낌표가 뜨고 조사/E키가 동작")]
    public bool requireActiveObjective = true;

    [Header("조사 방식 설정")]
    public bool completeOnce = true;
    [Tooltip("체크하면 E키 없이 트리거 영역에 닿는 순간 바로 완료 처리 (다리 건너기용)")]
    public bool triggerOnEnter = false;

    [Header("느낌표/프롬프트 및 조사 문구 (선택)")]
    public GameObject promptObj;
    public GameObject inspectBannerObj;
    public TMP_Text inspectBannerText;
    [TextArea(1, 3)]
    public string inspectMessage = "";
    public float bannerDuration = 2f;

    [Header("조사 시 추가 이벤트 (선택)")]
    public UnityEvent onInspected;

    [Header("기존 일반 대화창 (선택)")]
    public DialogueBox dialogueBox;

    private bool playerInRange = false;
    private bool alreadyCompleted = false;
    private float bannerTimer = 0f;

    void Awake()
    {
        if (promptObj != null)
        {
            promptObj.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (!playerInRange && promptObj != null)
        {
            promptObj.SetActive(false);
        }
    }

    void Update()
    {
        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
            if (bannerTimer <= 0f && inspectBannerObj != null)
            {
                inspectBannerObj.SetActive(false);
            }
        }

        bool canUse = CanInteractNow();

        if (promptObj != null)
        {
            bool shouldShowPrompt = !triggerOnEnter && playerInRange && canUse && !(completeOnce && alreadyCompleted);
            if (promptObj.activeSelf != shouldShowPrompt)
            {
                promptObj.SetActive(shouldShowPrompt);
            }
        }

        if (triggerOnEnter) { return; }
        if (!playerInRange || !canUse) { return; }
        if (completeOnce && alreadyCompleted) { return; }

        if (IsInteractPressed())
        {
            Inspect();
        }
    }

    public void Inspect()
    {
        if (!CanInteractNow()) { return; }
        if (completeOnce && alreadyCompleted) { return; }

        if (questTracker != null && !string.IsNullOrWhiteSpace(objectiveId))
        {
            questTracker.CompleteObjective(objectiveId);
        }

        alreadyCompleted = true;

        if (promptObj != null)
        {
            promptObj.SetActive(false);
        }

        if (!string.IsNullOrWhiteSpace(inspectMessage) && inspectBannerObj != null && inspectBannerText != null)
        {
            inspectBannerText.text = inspectMessage;
            inspectBannerObj.SetActive(true);
            bannerTimer = bannerDuration;
        }

        onInspected?.Invoke();
    }

    private bool CanInteractNow()
    {
        bool isNormalDialogueOpen = dialogueBox != null && dialogueBox.isOpen;
        if (IllustratedDialogueBox.IsPlaying || isNormalDialogueOpen) { return false; }

        if (!requireActiveObjective)
        {
            return true;
        }

        if (questTracker == null || string.IsNullOrWhiteSpace(objectiveId))
        {
            return false;
        }

        return questTracker.IsObjectiveActive(objectiveId);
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

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) { return; }

        playerInRange = true;

        if (!CanInteractNow())
        {
            if (promptObj != null)
            {
                promptObj.SetActive(false);
            }
            return;
        }

        if (triggerOnEnter)
        {
            if (!(completeOnce && alreadyCompleted))
            {
                Inspect();
            }
            return;
        }

        if (promptObj != null && !(completeOnce && alreadyCompleted))
        {
            promptObj.SetActive(true);
        }
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) { return; }

        playerInRange = true;

        if (triggerOnEnter && CanInteractNow() && !(completeOnce && alreadyCompleted))
        {
            Inspect();
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) { return; }

        playerInRange = false;
        if (promptObj != null)
        {
            promptObj.SetActive(false);
        }
    }
}