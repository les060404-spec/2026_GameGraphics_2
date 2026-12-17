using UnityEngine;
using UnityEngine.InputSystem;

public class TopDownPlayer : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float frameTime = 0.15f;
    public Sprite[] downSprites;
    public Sprite[] upSprites;
    public Sprite[] leftSprites;
    public Sprite[] rightSprites;
    public DialogueBox dialogueBox;

    private Vector2 moveInput;
    private Vector2 facingDir = Vector2.down;
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Sprite[] currentSprites;
    private int frameIndex = 0;
    private float frameTimer = 0f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
    }

    private bool IsInputLocked()
    {
        bool isDialogueOpen = dialogueBox != null && dialogueBox.isOpen;
        bool isIllustratedDialogueOpen = IllustratedDialogueBox.IsPlaying;
        bool isMiniGameActive = AltarSocketMiniGame.IsPlaying
                             || AltarSocketMiniGame.IsBlockingInteraction
                             || SpaceMashMiniGame.IsPlaying
                             || TimingBarMiniGame.IsAnyPlaying;

        return isDialogueOpen || isIllustratedDialogueOpen || isMiniGameActive;
    }

    void OnMove(InputValue value)
    {
        if (!IsInputLocked())
        {
            moveInput = value.Get<Vector2>();
            if (moveInput != Vector2.zero) { facingDir = moveInput; }
        }
        else
        {
            moveInput = Vector2.zero;
        }
    }

    void Update()
    {
        // 대화창(일반/일러스트) 또는 미니게임/부족 안내 차단 중이면 입력값을 0으로 만들고 즉시 정지
        if (IsInputLocked())
        {
            moveInput = Vector2.zero;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
        else if (rb != null)
        {
            rb.linearVelocity = moveInput * moveSpeed;
        }

        if (facingDir.y > 0) { currentSprites = upSprites; }
        else if (facingDir.y < 0) { currentSprites = downSprites; }
        else if (facingDir.x < 0) { currentSprites = leftSprites; }
        else { currentSprites = rightSprites; }

        if (moveInput != Vector2.zero && currentSprites != null && currentSprites.Length > 0)
        {
            frameTimer -= Time.deltaTime;
            if (frameTimer <= 0f)
            {
                frameTimer = frameTime;
                frameIndex += 1;
                if (frameIndex >= currentSprites.Length) { frameIndex = 0; }
            }
        }
        else
        {
            frameIndex = 0;
        }

        if (sr != null && currentSprites != null && currentSprites.Length > 0)
        {
            sr.sprite = currentSprites[frameIndex];
        }
    }
}