using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs;

public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private InputActionProperty _toggleAction = new InputActionProperty(new InputAction("Toggle Settings", InputActionType.Button, "<XRController>{LeftHand}/menuButton"));
    [SerializeField] private GameObject _panel;
    [SerializeField] private Transform _head;

    [Header("UI")]
    [SerializeField] private Toggle _hapticToggle;
    [SerializeField] private Slider _volumeSlider;
    [SerializeField] private Toggle _smoothTurnToggle;
    [SerializeField] private Toggle _vignetteToggle;

    [Header("Placement")]
    [SerializeField] private float _distance = 0.8f;
    [SerializeField] private float _heightOffset = -0.1f;

    private void OnEnable()
    {
        BindToggleActionEvent();
        BindUIEvent();
    }

    private void OnDisable()
    {
        UnbindToggleActionEvent();
        UnbindUIEvent();
    }

    private void Start() => Init();

    private void OnToggleActionPerformed(InputAction.CallbackContext context)
    {
        if(_panel.activeSelf) Close();
        else Open();
    }

    private void Open()
    {
        PlaceInFrontOfHead();
        SyncUI();
        _panel.SetActive(true);
    }

    public void Close()
    {
        _panel.SetActive(false);
        GameSettings.Save();
    }

    private void PlaceInFrontOfHead()
    {
        Vector3 forward = Vector3.ProjectOnPlane(_head.forward, Vector3.up);
        if(forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(_head.up, Vector3.up);
        forward.Normalize();

        _panel.transform.position = _head.position + forward * _distance + Vector3.up * _heightOffset;
        _panel.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    private void SyncUI()
    {
        _hapticToggle.SetIsOnWithoutNotify(GameSettings.UseHaptic);
        _volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        _smoothTurnToggle.SetIsOnWithoutNotify(GameSettings.UseSmoothTurn);
        _vignetteToggle.SetIsOnWithoutNotify(GameSettings.UseVignette);
    }

    private void OnHapticChanged(bool isOn) => GameSettings.UseHaptic = isOn;

    private void OnVolumeChanged(float value) => GameSettings.MasterVolume = value;

    private void OnSmoothTurnChanged(bool isOn) => GameSettings.UseSmoothTurn = isOn;

    private void OnVignetteChanged(bool isOn) => GameSettings.UseVignette = isOn;

    private void Init()
    {
        _volumeSlider.minValue = 0f;
        _volumeSlider.maxValue = 1f;
        _panel.SetActive(false);
    }

    private void BindToggleActionEvent()
    {
        UnbindToggleActionEvent();
        _toggleAction.action.performed += OnToggleActionPerformed;
        _toggleAction.EnableDirectAction();
    }

    private void UnbindToggleActionEvent()
    {
        _toggleAction.action.performed -= OnToggleActionPerformed;
        _toggleAction.DisableDirectAction();
    }

    private void BindUIEvent()
    {
        UnbindUIEvent();
        _hapticToggle.onValueChanged.AddListener(OnHapticChanged);
        _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        _smoothTurnToggle.onValueChanged.AddListener(OnSmoothTurnChanged);
        _vignetteToggle.onValueChanged.AddListener(OnVignetteChanged);
    }

    private void UnbindUIEvent()
    {
        _hapticToggle.onValueChanged.RemoveListener(OnHapticChanged);
        _volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
        _smoothTurnToggle.onValueChanged.RemoveListener(OnSmoothTurnChanged);
        _vignetteToggle.onValueChanged.RemoveListener(OnVignetteChanged);
    }
}
