using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// 청소총 파츠를 끼우는 소켓. 끼우거나 빼면 연결된 분사 기능에 파츠를 등록 · 해제한다
public class WashPartSocket : XRSocketInteractor
{
    [Tooltip("이 소켓에 끼울 수 있는 파츠 종류 (예: 총구 소켓 = 랜스, 노즐)")]
    [SerializeField] private WashPartType[] _acceptTypes;
    [Tooltip("총 본체의 소켓만 지정한다. 파츠 위의 소켓은 비워 두면 그 파츠가 장착될 때 자동으로 연결된다. 보관대 칸은 비워 두면 보관만 한다")]
    [SerializeField] private WaterSpray _spray;

    private readonly List<Collider> _ownerColliders = new List<Collider>();

    private WashPart _attachedPart;

    protected override void Awake()
    {
        base.Awake();
        CacheComponent();
    }

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && IsAcceptable(interactable.transform) && !IsHeldByOtherSocket(interactable);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && IsAcceptable(interactable.transform);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        _attachedPart = args.interactableObject.transform.GetComponent<WashPart>();
        SetIgnoreCollision(args.interactableObject.colliders, true);

        if(_spray != null) _attachedPart.Attach(_spray);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        SetIgnoreCollision(args.interactableObject.colliders, false);

        if(_spray != null) _attachedPart.Detach(_spray);

        _attachedPart = null;
    }

    // 이 소켓을 가진 파츠가 총에 장착됐을 때 호출된다
    public void Connect(WaterSpray spray)
    {
        _spray = spray;

        if(_attachedPart != null) _attachedPart.Attach(spray);
    }

    // 이 소켓을 가진 파츠가 총에서 빠졌을 때 호출된다
    public void Disconnect()
    {
        if(_attachedPart != null) _attachedPart.Detach(_spray);

        _spray = null;
    }

    private bool IsAcceptable(Transform target)
    {
        if(!target.TryGetComponent(out WashPart part)) return false;

        return Array.IndexOf(_acceptTypes, part.Type) >= 0;
    }

    // 옆 칸 · 총처럼 다른 소켓에 이미 꽂힌 파츠인지. 이 소켓 범위에 겹쳐 있어도 Hover 하지 않아,
    // 끼울 수 없다는 빨간 미리보기가 계속 뜨지 않게 한다. 손에 든 파츠는 그대로 Hover 한다
    private bool IsHeldByOtherSocket(IXRHoverInteractable interactable)
    {
        if(interactable is not IXRSelectInteractable selectable) return false;

        foreach (IXRSelectInteractor interactor in selectable.interactorsSelecting)
        {
            if(interactor is XRSocketInteractor && !ReferenceEquals(interactor, this)) return true;
        }

        return false;
    }

    // 끼운 파츠와 소켓 주인(총 · 랜스)의 충돌체가 서로 밀어내 떨리지 않게 한다
    private void SetIgnoreCollision(List<Collider> partColliders, bool ignore)
    {
        foreach (Collider partCollider in partColliders)
        {
            foreach (Collider ownerCollider in _ownerColliders)
            {
                Physics.IgnoreCollision(partCollider, ownerCollider, ignore);
            }
        }
    }

    private void CacheComponent()
    {
        // 허리 보관대처럼 Rigidbody 가 없는 주인은 밀어낼 충돌체가 없으므로 건너뛴다
        Rigidbody owner = GetComponentInParent<Rigidbody>();
        if(owner == null) return;

        foreach (Collider col in owner.GetComponentsInChildren<Collider>())
        {
            if(col.isTrigger) continue;

            _ownerColliders.Add(col);
        }
    }
}
