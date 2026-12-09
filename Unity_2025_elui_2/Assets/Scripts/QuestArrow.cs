using UnityEngine;

public class QuestArrow : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform player;
    public Transform[] npcTargets; // NPC 1, NPC 2, NPC 3, NPC 4 순서대로 등록

    [Header("화살표 UI")]
    public RectTransform arrowUI;
    public float hideDistance = 2.0f; // NPC에 충분히 가까워지면 화살표 숨김

    private int currentIndex = 0;

    void Update()
    {
        if (player == null || arrowUI == null || npcTargets == null || npcTargets.Length == 0)
        {
            return;
        }

        // 현재 목표가 이미 비활성화(대화 완료)되었으면 다음 목표로 자동 이동
        while (currentIndex < npcTargets.Length &&
               (npcTargets[currentIndex] == null || !npcTargets[currentIndex].gameObject.activeInHierarchy))
        {
            currentIndex++;
        }

        // 모든 NPC를 다 만났으면 화살표 숨김
        if (currentIndex >= npcTargets.Length)
        {
            if (arrowUI.gameObject.activeSelf)
            {
                arrowUI.gameObject.SetActive(false);
            }
            return;
        }

        Transform target = npcTargets[currentIndex];
        Vector2 direction = (Vector2)target.position - (Vector2)player.position;
        float distance = direction.magnitude;

        // NPC 바로 옆에 도착하면 가리지 않게 잠깐 숨김
        if (distance <= hideDistance)
        {
            if (arrowUI.gameObject.activeSelf)
            {
                arrowUI.gameObject.SetActive(false);
            }
            return;
        }

        if (!arrowUI.gameObject.activeSelf)
        {
            arrowUI.gameObject.SetActive(true);
        }

        // 화살표 이미지가 기본으로 '위(↑)'를 향하고 있을 때 기준 각도 계산
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        arrowUI.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // 대화 종료나 선택지 이벤트에서 수동으로 다음 NPC로 넘기고 싶을 때 호출
    public void AdvanceTarget()
    {
        currentIndex++;
    }
}