using UnityEngine;

// 설정창 · 상점 · 튜토리얼처럼 머리 앞에 띄우는 패널의 배치 식을 한 곳에 모은다
public static class PanelPlacement
{
    private const float MIN_FORWARD_SQR = 0.0001f;

    // 머리가 보는 수평 방향 앞 distance(m), 머리 높이 + heightOffset(m) 에 패널을 놓고 머리 쪽을 보게 한다
    public static void PlaceInFrontOfHead(Transform panel, Transform head, float distance, float heightOffset)
    {
        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);

        // 바로 위나 아래를 보고 있으면 수평 방향이 없으므로 머리 위쪽 방향으로 대신한다
        if(forward.sqrMagnitude < MIN_FORWARD_SQR) forward = Vector3.ProjectOnPlane(head.up, Vector3.up);
        forward.Normalize();

        panel.position = head.position + forward * distance + Vector3.up * heightOffset;
        panel.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }
}
