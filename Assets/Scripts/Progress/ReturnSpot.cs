using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ReturnSpot : XRSocketInteractor
{
    private const float SNAP_RADIUS = 0.08f;

    private XRGrabInteractable _target;

    // B 길게 누르기 때 비어 있는 원래 자리에 보여 줄 물건 모양 (소켓의 빨간 미리보기 머티리얼 사용)
    private GameObject _ghost;
    private MeshRenderer _ghostRenderer;

    public bool IsFilled => hasSelection;
    public event Action<ReturnSpot> OnFilledChanged;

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
        spot.startingSelectedInteractable = target;
        spot.CreateGhost(target);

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

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && ReferenceEquals(interactable, _target);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && ReferenceEquals(interactable, _target);
    }
}
