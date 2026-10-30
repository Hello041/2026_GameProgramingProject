using UnityEngine;

// Interaction 레이어 트리거. PlayerInteractionSensor 조회로 닿으면 클리어한다.
public class ExitPortal : MonoBehaviour
{
    public void Reach() => GameRoot.Instance.ClearGame();
}
