using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public enum GunParts
{
    None,
    Magazine,
    FrontAssault,
    Sight,
    Stock,
    Grip
}

public class GunPartSocket : XRSocketInteractor
{
    [SerializeField] private GunParts _socketType;

    private readonly List<Collider> _gunColliders = new List<Collider>();

    protected override void Awake()
    {
        base.Awake();
        CacheComponent();
    }

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && CheckSocketMatch(interactable.transform.GetComponent<ISnapableParts>());
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && CheckSocketMatch(interactable.transform.GetComponent<ISnapableParts>());
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

        SetIgnore(args.interactableObject.transform.GetComponent<ISnapableParts>(), true);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);

        SetIgnore(args.interactableObject.transform.GetComponent<ISnapableParts>(), false);
    }

    private bool CheckSocketMatch(ISnapableParts snapableParts)
    {
        if(snapableParts == null) return false;

        return snapableParts.SocketType == _socketType;
    }

    private void SetIgnore(ISnapableParts part, bool ignore)
    {
        foreach (Collider gunCollider in _gunColliders)
        {
            if(gunCollider == null) continue;
            Physics.IgnoreCollision(part.SocketCollider, gunCollider, ignore);
        }
    }

    private void CacheComponent()
    {
        Rigidbody gunRoot = GetComponentInParent<Rigidbody>();

        foreach (Collider col in gunRoot.GetComponentsInChildren<Collider>())
        {
            if(col.isTrigger) continue;
            _gunColliders.Add(col);
        }
    }
}
