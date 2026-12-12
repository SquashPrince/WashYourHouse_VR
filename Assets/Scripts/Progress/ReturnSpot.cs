using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class ReturnSpot : XRSocketInteractor
{
    private const float SNAP_RADIUS = 0.08f;

    private XRGrabInteractable _target;

    public bool IsFilled => hasSelection;
    public event Action<ReturnSpot> OnFilledChanged;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);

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

        return spot;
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
