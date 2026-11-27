using UnityEngine;

// 플레이어 스프라이트를 카메라 쪽으로 세우고(Y축만), 바라보는 방향(Visual)이 화면 왼쪽이면 flipX로 뒤집는다.
// PlayerFacing이 Visual을 돌린 뒤에 덮어써야 하므로 늦게 실행한다.
[DefaultExecutionOrder(100)]
public class PlayerSpriteBillboard : MonoBehaviour
{
    [SerializeField] private Transform viewCamera;
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        if (viewCamera == null || visual == null || spriteRenderer == null)
            Debug.LogError("PlayerSpriteBillboard: 인스펙터 참조가 비어 있습니다.", this);
    }

    private void LateUpdate()
    {
        Vector3 forward = viewCamera.forward;
        forward.y = 0f;
        if (forward != Vector3.zero) transform.rotation = Quaternion.LookRotation(forward);

        // 그림 원본은 오른쪽을 본다. 정확히 화면 안쪽·바깥쪽을 보면(2D 사다리) 지금 좌우를 유지한다.
        float side = Vector3.Dot(visual.forward, viewCamera.right);
        if (side != 0f) spriteRenderer.flipX = side < 0f;
    }
}
