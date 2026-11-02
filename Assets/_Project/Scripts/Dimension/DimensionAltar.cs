using UnityEngine;

// Interaction 레이어 트리거(윗면 바로 위)에 붙인다. 위에 설 수 있는 World 콜라이더는 자식에 둔다.
// 전환할 때 플레이어 Z를 이 제단의 중심 Z로 맞춘다.
public class DimensionAltar : MonoBehaviour
{
    public float CenterZ => transform.position.z;
}
