using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

// XR Origin 에 붙여 GameSettings 값을 음량 · 회전 방식 · 비네트에 적용한다. 햅틱은 청소총(XRWashGun)이 직접 확인한다.
// 활성화될 때 한 번 적용하고, 이후에는 값이 바뀔 때마다 다시 적용한다
public class GameSettingsApplier : MonoBehaviour
{
    // 회전을 담당하는 손의 입력 관리자만 넣는다 (기본 구성은 오른손). 왼손은 이동 담당이라 넣지 않는다
    [SerializeField] private ControllerInputActionManager[] _turnInputManagers;
    // 카메라 아래에 둔 TunnelingVignette 오브젝트
    [SerializeField] private GameObject _vignette;

    private void OnEnable()
    {
        BindSettingsEvent();
        Apply();
    }

    private void OnDisable() => UnbindSettingsEvent();

    private void Apply()
    {
        AudioListener.volume = GameSettings.MasterVolume;

        foreach (ControllerInputActionManager manager in _turnInputManagers)
        {
            manager.smoothTurnEnabled = GameSettings.UseSmoothTurn;
        }

        _vignette.SetActive(GameSettings.UseVignette);
    }

    private void BindSettingsEvent()
    {
        UnbindSettingsEvent();
        GameSettings.OnChanged += Apply;
    }

    private void UnbindSettingsEvent() => GameSettings.OnChanged -= Apply;
}
