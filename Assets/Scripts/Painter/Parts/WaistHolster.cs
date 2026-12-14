using UnityEngine;

// 플레이어 허리 높이에서 몸을 따라다니는 보관대.
// 위치는 매 프레임 머리 아래로 맞추고, 방향은 고개의 좌우 방향만 천천히 따라 돈다 (위아래로 볼 때는 돌지 않음)
public class WaistHolster : MonoBehaviour
{
    // 거의 바로 아래를 볼 때는 좌우 방향을 알 수 없으므로 회전하지 않는 기준
    private const float MIN_FLAT_LENGTH = 0.1f;

    [Tooltip("XR Origin (바닥 높이 기준)")]
    [SerializeField] private Transform _origin;
    [Tooltip("Main Camera (머리)")]
    [SerializeField] private Transform _head;
    [Tooltip("바닥 ~ 머리 높이 중 허리가 있는 비율. 앉거나 숙이면 함께 내려온다")]
    [SerializeField, Range(0f, 1f)] private float _heightRatio = 0.6f;
    [Tooltip("몸 앞쪽으로 나오는 거리(m)")]
    [SerializeField] private float _forwardOffset = 0.15f;
    [Tooltip("고개 방향을 따라 도는 빠르기. 클수록 빨리 따라온다")]
    [SerializeField] private float _turnSpeed = 4f;

    private Quaternion _yaw = Quaternion.identity;

    private void LateUpdate() => Follow();

    // 실행 중에 생성(택배로 배달)될 때 씬의 기준 참조를 넘겨받는다
    public void Init(Transform origin, Transform head)
    {
        _origin = origin;
        _head = head;
    }

    private void Follow()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(_head.forward, Vector3.up);

        if(flatForward.magnitude > MIN_FLAT_LENGTH)
        {
            Quaternion target = Quaternion.LookRotation(flatForward.normalized, Vector3.up);
            _yaw = Quaternion.Slerp(_yaw, target, _turnSpeed * Time.deltaTime);
        }

        Vector3 position = _head.position;
        position.y = Mathf.Lerp(_origin.position.y, _head.position.y, _heightRatio);

        transform.SetPositionAndRotation(position + _yaw * Vector3.forward * _forwardOffset, _yaw);
    }
}
