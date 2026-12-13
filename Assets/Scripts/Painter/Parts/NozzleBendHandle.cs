using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 꺾임 노즐의 꺾이는 부분을 잡고 손 쪽으로 끌어 방향을 바꾼다.
// 꺾는 각도는 일정 단위(기본 45도)로 끊어 최대 90도까지, 돌리는 방향은 360도 자유라 앞쪽 반구 전체를 향할 수 있다
public class NozzleBendHandle : XRBaseInteractable
{
    [Tooltip("실제로 꺾이는 부분 (꺾인 관 · 물 나가는 끝의 부모). 이 오브젝트(팔꿈치) 기준으로 돈다")]
    [SerializeField] private Transform _bend;
    [SerializeField, Range(0f, 90f)] private float _maxBendAngle = 90f;
    [Tooltip("꺾는 각도의 단위. 0 이면 끊지 않는다")]
    [SerializeField, Min(0f)] private float _bendStep = 45f;
    [Tooltip("돌리는 각도의 단위. 0 이면 끊지 않는다")]
    [SerializeField, Min(0f)] private float _spinStep = 30f;

    public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
    {
        base.ProcessInteractable(updatePhase);

        if(updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || !isSelected) return;

        FollowInteractor();
    }

    // 잡은 손이 팔꿈치에서 어느 쪽에 있는지로 꺾는 방향을 정한다
    private void FollowInteractor()
    {
        Vector3 handPosition = firstInteractorSelecting.GetAttachTransform(this).position;
        Vector3 localDirection = transform.InverseTransformPoint(handPosition);
        if(localDirection.sqrMagnitude < 1e-6f) return;

        float bendAngle = Mathf.Min(Vector3.Angle(Vector3.forward, localDirection), _maxBendAngle);
        if(_bendStep > 0f) bendAngle = Mathf.Round(bendAngle / _bendStep) * _bendStep;

        float spinAngle = Mathf.Atan2(localDirection.y, localDirection.x) * Mathf.Rad2Deg;
        if(_spinStep > 0f) spinAngle = Mathf.Round(spinAngle / _spinStep) * _spinStep;

        // 앞(Z)을 기준으로 먼저 오른쪽(+X)으로 꺾고, 그 꺾은 방향을 앞 축을 중심으로 돌린다
        _bend.localRotation = Quaternion.AngleAxis(spinAngle, Vector3.forward) * Quaternion.AngleAxis(bendAngle, Vector3.up);
    }
}
