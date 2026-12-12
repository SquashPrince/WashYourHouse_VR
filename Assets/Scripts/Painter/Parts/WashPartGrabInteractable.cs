using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// 청소총 파츠용 잡기. 손으로 잡을 때는 Attach Transform(손잡이 위치)을,
// 소켓에 끼울 때는 파츠의 원점(맞물리는 자리)을 기준으로 맞춘다
public class WashPartGrabInteractable : XRGrabInteractable
{
    public override Transform GetAttachTransform(IXRInteractor interactor)
    {
        if(interactor is XRSocketInteractor) return transform;

        return base.GetAttachTransform(interactor);
    }
}
