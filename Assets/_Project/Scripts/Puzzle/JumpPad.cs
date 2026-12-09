using UnityEngine;

// 루트 = Interaction 트리거, 자식 Body = World 콜라이더(얇은 판).
// PlayerInteractionSensor 조회로 잡히면 PlayerController가 착지 상태에서 위로 튀어 오르게 한다(2D는 다른 깊이 포함).
public class JumpPad : MonoBehaviour
{
    [Tooltip("튀어 오르는 높이 (m). 점프대마다 다르게 둘 수 있다")]
    [SerializeField] private float height = 4.5f;

    public float Height => height;
}
