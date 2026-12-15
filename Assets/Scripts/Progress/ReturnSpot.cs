using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ReturnSpot : XRSocketInteractor
{
    private const float SNAP_RADIUS = 0.08f;
    // 손에서 놓은 뒤 충돌을 다시 켜기까지 기다리는 시간(초). 그 사이 소켓이 물건을 잡아 Kinematic 이 된다
    private const float RESTORE_COLLISION_DELAY = 0.1f;

    // 손에 든 물건과 꽂혀 있는 물건 사이의 충돌을 끄고 켜기 위해 모든 원래 자리를 모아 둔다
    private static readonly List<ReturnSpot> _spots = new();

    private XRGrabInteractable _target;
    private Collider[] _targetColliders = Array.Empty<Collider>();
    private Coroutine _restoreCollisionRoutine;

    // B 길게 누르기 때 비어 있는 원래 자리에 보여 줄 물건 모양 (소켓의 빨간 미리보기 머티리얼 사용)
    private GameObject _ghost;
    private MeshRenderer _ghostRenderer;

    public bool IsFilled => hasSelection;
    public event Action<ReturnSpot> OnFilledChanged;

    protected override void OnEnable()
    {
        base.OnEnable();

        if(!_spots.Contains(this)) _spots.Add(this);
        BindTargetEvent();
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        _spots.Remove(this);
        UnbindTargetEvent();
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        HideGhost();
        OnFilledChanged?.Invoke(this);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        OnFilledChanged?.Invoke(this);
    }

    public static ReturnSpot Create(XRGrabInteractable target, Transform parent)
    {
        Transform pose = target.attachTransform != null ? target.attachTransform : target.transform;

        GameObject spotObject = new GameObject($"ReturnSpot_{target.name}");
        spotObject.transform.SetParent(parent, false);
        spotObject.transform.SetPositionAndRotation(pose.position, pose.rotation);
        spotObject.layer = LayerMask.NameToLayer("Ignore Raycast");

        SphereCollider trigger = spotObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = SNAP_RADIUS;

        ReturnSpot spot = spotObject.AddComponent<ReturnSpot>();
        spot._target = target;
        spot._targetColliders = GetSolidColliders(target);
        spot.startingSelectedInteractable = target;
        spot.CreateGhost(target);

        // AddComponent 때 OnEnable 이 먼저 불려 그때는 대상이 없었으므로, 대상을 정한 뒤 이벤트를 연결한다
        spot.BindTargetEvent();

        return spot;
    }

    // 원래 자리가 비어 있을 때만 물건 모양을 보여 준다
    public void ShowGhost()
    {
        if(_ghost == null || IsFilled) return;

        // 소켓은 Awake 에서 미리보기 머티리얼을 만들므로, 생성 때가 아니라 보여 줄 때 연결한다
        Material[] materials = _ghostRenderer.sharedMaterials;
        for(int i = 0; i < materials.Length; i++)
        {
            materials[i] = interactableCantHoverMeshMaterial;
        }

        _ghostRenderer.sharedMaterials = materials;
        _ghost.SetActive(true);
    }

    public void HideGhost()
    {
        if(_ghost != null) _ghost.SetActive(false);
    }

    // 물건이 원래 자리에 있는 지금의 메쉬, 위치, 회전, 크기를 꺼 둔 자식 오브젝트로 복사해 둔다
    private void CreateGhost(XRGrabInteractable target)
    {
        if(!target.TryGetComponent(out MeshFilter meshFilter) || meshFilter.sharedMesh == null) return;

        Transform source = target.transform;

        _ghost = new GameObject("Ghost");
        _ghost.layer = gameObject.layer;
        _ghost.SetActive(false);

        Transform ghostTransform = _ghost.transform;
        ghostTransform.SetParent(transform, false);
        ghostTransform.SetPositionAndRotation(source.position, source.rotation);

        // 부모(구역)의 크기가 1 이 아닐 수 있어 월드 크기가 같아지도록 나눈다
        Vector3 parentScale = transform.lossyScale;
        Vector3 sourceScale = source.lossyScale;
        ghostTransform.localScale = new Vector3(sourceScale.x / parentScale.x, sourceScale.y / parentScale.y, sourceScale.z / parentScale.z);

        _ghost.AddComponent<MeshFilter>().sharedMesh = meshFilter.sharedMesh;

        _ghostRenderer = _ghost.AddComponent<MeshRenderer>();
        _ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _ghostRenderer.receiveShadows = false;
        _ghostRenderer.sharedMaterials = new Material[meshFilter.sharedMesh.subMeshCount];
    }

    // 손(소켓이 아닌 인터랙터)으로 잡으면 꽂혀 있는 물건들과 부딪히지 않게 해, 빽빽한 칸에도 넣을 수 있게 한다
    private void OnTargetSelectEntered(SelectEnterEventArgs args)
    {
        if(args.interactorObject is XRSocketInteractor) return;

        StopRestoreCollision();
        SetCollisionWithPlaced(true);
    }

    // 놓은 직후 소켓이 잡기 전에 이웃과 겹친 채로 밀어내지 않도록 잠시 뒤에 충돌을 되돌린다
    private void OnTargetSelectExited(SelectExitEventArgs args)
    {
        if(args.interactorObject is XRSocketInteractor) return;

        StopRestoreCollision();
        _restoreCollisionRoutine = StartCoroutine(RestoreCollisionRoutine());
    }

    private IEnumerator RestoreCollisionRoutine()
    {
        yield return new WaitForSeconds(RESTORE_COLLISION_DELAY);

        _restoreCollisionRoutine = null;
        SetCollisionWithPlaced(false);
    }

    private void StopRestoreCollision()
    {
        if(_restoreCollisionRoutine != null) StopCoroutine(_restoreCollisionRoutine);

        _restoreCollisionRoutine = null;
    }

    // 끌 때는 지금 꽂혀 있는 자리만, 되돌릴 때는 그사이 빠졌을 수 있으므로 모든 자리를 대상으로 한다
    private void SetCollisionWithPlaced(bool ignore)
    {
        foreach (ReturnSpot spot in _spots)
        {
            if(spot == this) continue;
            if(ignore && !spot.IsFilled) continue;

            foreach (Collider mine in _targetColliders)
            {
                foreach (Collider other in spot._targetColliders)
                {
                    if(mine == null || other == null) continue;
                    Physics.IgnoreCollision(mine, other, ignore);
                }
            }
        }
    }

    // 물건의 실제 몸통 콜라이더만 모은다 (Trigger 제외)
    private static Collider[] GetSolidColliders(XRGrabInteractable target)
    {
        List<Collider> solids = new();

        foreach (Collider collider in target.GetComponentsInChildren<Collider>(true))
        {
            if(!collider.isTrigger) solids.Add(collider);
        }

        return solids.ToArray();
    }

    private void BindTargetEvent()
    {
        if(_target == null) return;

        UnbindTargetEvent();
        _target.selectEntered.AddListener(OnTargetSelectEntered);
        _target.selectExited.AddListener(OnTargetSelectExited);
    }

    private void UnbindTargetEvent()
    {
        if(_target == null) return;

        _target.selectEntered.RemoveListener(OnTargetSelectEntered);
        _target.selectExited.RemoveListener(OnTargetSelectExited);
    }

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && ReferenceEquals(interactable, _target);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && ReferenceEquals(interactable, _target);
    }
}
