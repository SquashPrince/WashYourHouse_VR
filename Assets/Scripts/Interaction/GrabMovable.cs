using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

// 잡고 당기거나 밀어 여닫는 문 · 서랍. 물리 힘 없이 잡은 손의 위치를 따라가므로 떨리거나 튀지 않고, 놓으면 그 자리에 멈춘다.
//  - Rotate : 기준점(경첩)을 지나는 축을 중심으로, 잡은 손이 축 둘레로 돈 각도만큼 회전 (문)
//  - Slide  : 축 방향으로 잡은 손이 움직인 거리만큼 이동 (서랍)
// 축은 닫힌 상태의 자기 로컬 방향이며, 시작 시 닫힌 상태(값 0)로 둔다. 가까이 잡기 · 레이로 잡기 모두 된다.
// 손잡이 영역(_grabArea, 꺼진 BoxCollider)이 있으면 레이로 잡을 때 레이 끝이 손잡이에 붙는다.
// _isHandleOnly 를 켜면 손 또는 레이 끝이 손잡이 영역 안에 있을 때만 잡히고, 끄면 문 어디를 잡아도 된다
public class GrabMovable : XRBaseInteractable
{
    private const float MIN_GRAB_RADIUS = 0.01f;
    private const float GRAB_AREA_TOLERANCE = 0.02f;

    private enum MoveMode
    {
        Rotate,
        Slide,
    }

    [Header("Movement")]
    [SerializeField] private MoveMode _mode = MoveMode.Rotate;
    [SerializeField] private Vector3 _localAxis = Vector3.up;
    // Rotate 는 각도(도), Slide 는 거리(m). 닫힌 상태가 0 이고, 열리는 방향에 맞춰 음수 범위를 써도 된다
    [SerializeField] private float _minValue = 0f;
    [SerializeField] private float _maxValue = 90f;
    // 손잡이 영역. 범위 표시용이라 콜라이더는 꺼 둔다. 비우면 어디를 잡아도 된다
    [SerializeField] private BoxCollider _grabArea;
    [SerializeField] private bool _isHandleOnly = true;

    private Quaternion _closedRotation;
    private Vector3 _closedPosition;
    private float _value;
    private Transform _handleAttach;

    private IXRSelectInteractor _grabber;
    private Vector3 _grabStartDirection;
    private Vector3 _grabStartPoint;
    private float _grabStartValue;

    protected override void Awake()
    {
        base.Awake();
        Init();
    }

    public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
    {
        base.ProcessInteractable(updatePhase);

        if(updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic || _grabber == null) return;

        FollowGrabber();
    }

    // 레이 끝이 손잡이에 붙어 보이도록, 잡는 기준점을 손잡이 영역 중심으로 돌려준다
    public override Transform GetAttachTransform(IXRInteractor interactor)
        => _handleAttach != null ? _handleAttach : base.GetAttachTransform(interactor);

    public override bool IsHoverableBy(IXRHoverInteractor interactor)
        => base.IsHoverableBy(interactor) && IsInGrabArea(interactor);

    public override bool IsSelectableBy(IXRSelectInteractor interactor)
        => base.IsSelectableBy(interactor) && (IsSelected(interactor) || IsInGrabArea(interactor));

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        _grabber = args.interactorObject;
        _grabStartValue = _value;
        _grabStartPoint = GetGrabPoint();
        _grabStartDirection = GetDirectionAroundAxis(_grabStartPoint);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        // 두 손으로 잡았다가 한 손을 놓은 경우 남은 손으로 이어서 움직인다
        _grabber = null;
        if(interactorsSelecting.Count > 0)
        {
            _grabber = interactorsSelecting[0];
            _grabStartValue = _value;
            _grabStartPoint = GetGrabPoint();
            _grabStartDirection = GetDirectionAroundAxis(_grabStartPoint);
        }
    }

    private void FollowGrabber()
    {
        Vector3 grabPoint = GetGrabPoint();
        float delta;

        if(_mode == MoveMode.Rotate)
        {
            Vector3 direction = GetDirectionAroundAxis(grabPoint);
            // 손이 축에 너무 가까우면 각도가 튀므로 움직이지 않는다
            if(direction == Vector3.zero || _grabStartDirection == Vector3.zero) return;

            delta = Vector3.SignedAngle(_grabStartDirection, direction, GetWorldAxis());
        }
        else
        {
            delta = Vector3.Dot(grabPoint - _grabStartPoint, GetWorldAxis());
        }

        SetValue(_grabStartValue + delta);
    }

    private void SetValue(float value)
    {
        _value = Mathf.Clamp(value, _minValue, _maxValue);

        if(_mode == MoveMode.Rotate) transform.localRotation = _closedRotation * Quaternion.AngleAxis(_value, _localAxis);
        else transform.localPosition = _closedPosition + _closedRotation * _localAxis.normalized * _value;
    }

    // 손(잡는 지점) 또는 레이 끝이 손잡이 영역 안에 있는지
    private bool IsInGrabArea(IXRInteractor interactor)
    {
        if(_grabArea == null || !_isHandleOnly) return true;

        if(IsInsideGrabArea(interactor.GetAttachTransform(this).position)) return true;

        return interactor is ICurveInteractionDataProvider curve
            && curve.TryGetCurveEndPoint(out Vector3 endPoint) == EndPointType.ValidCastHit
            && IsInsideGrabArea(endPoint);
    }

    private bool IsInsideGrabArea(Vector3 worldPoint)
    {
        Vector3 local = _grabArea.transform.InverseTransformPoint(worldPoint) - _grabArea.center;
        Vector3 half = _grabArea.size * 0.5f + Vector3.one * GRAB_AREA_TOLERANCE;
        return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
    }

    private Vector3 GetGrabPoint() => _grabber.GetAttachTransform(this).position;

    // 기준점에서 손까지의 방향을 축에 수직인 면에 눕힌다. 축에 너무 가까우면 zero
    private Vector3 GetDirectionAroundAxis(Vector3 grabPoint)
    {
        Vector3 direction = Vector3.ProjectOnPlane(grabPoint - transform.position, GetWorldAxis());
        return direction.magnitude < MIN_GRAB_RADIUS ? Vector3.zero : direction.normalized;
    }

    // 닫힌 상태 기준의 축을 월드 방향으로. 회전 중에도 축은 부모에 대해 고정이다
    private Vector3 GetWorldAxis()
    {
        Vector3 parentAxis = _closedRotation * _localAxis.normalized;
        return transform.parent != null ? transform.parent.TransformDirection(parentAxis) : parentAxis;
    }

    private void Init()
    {
        _closedRotation = transform.localRotation;
        _closedPosition = transform.localPosition;
        _value = 0f;

        if(_grabArea == null) return;

        _handleAttach = new GameObject("HandleAttach").transform;
        _handleAttach.SetParent(_grabArea.transform, false);
        _handleAttach.localPosition = _grabArea.center;
    }
}
