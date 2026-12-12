using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using static PaintShaderProperty;

// 오른손 B 버튼을 누르면 총으로 조준하고 있는 대상의 덜 닦인 오염 자국을 일정 시간 빛나게 한다.
// 빛나는 동안(켜짐 → 유지 → 꺼짐)에는 다른 대상을 조준해 눌러도 반응하지 않는다 (한 번에 하나, 재사용 대기 시간 없음).
// 조준한 대상이 없으면(총을 들지 않았거나 허공) 아무 일도 일어나지 않는다
public class DirtGlow : MonoBehaviour
{
    [SerializeField] private InputActionProperty _glowAction = new InputActionProperty(new InputAction("Dirt Glow", InputActionType.Button, "<XRController>{RightHand}/secondaryButton"));
    [SerializeField] private GunProgressDisplay _gunDisplay;
    [SerializeField, ColorUsage(false, true)] private Color _glowColor = new Color(1f, 0.2f, 0f);
    [SerializeField] private float _holdTime = 3f;
    [SerializeField] private float _fadeTime = 0.3f;

    private Coroutine _glowRoutine;
    private Paintable _glowTarget;

    private void OnEnable() => BindGlowActionEvent();

    private void OnDisable()
    {
        UnbindGlowActionEvent();
        StopGlow();
    }

    private void Start() => Init();

    private void OnGlowActionPerformed(InputAction.CallbackContext context)
    {
        if(_glowRoutine != null) return;

        Paintable target = _gunDisplay.CurrentTarget;
        if(target == null) return;

        _glowTarget = target;
        _glowRoutine = StartCoroutine(GlowRoutine());
    }

    private IEnumerator GlowRoutine()
    {
        yield return FadeRoutine(0f, 1f);
        SetIntensity(1f);
        yield return new WaitForSeconds(_holdTime);
        yield return FadeRoutine(1f, 0f);

        StopGlow();
    }

    private IEnumerator FadeRoutine(float from, float to)
    {
        for (float time = 0f; time < _fadeTime; time += Time.deltaTime)
        {
            SetIntensity(Mathf.Lerp(from, to, time / _fadeTime));
            yield return null;
        }
    }

    private void StopGlow()
    {
        if(_glowRoutine != null) StopCoroutine(_glowRoutine);

        SetIntensity(0f);
        _glowRoutine = null;
        _glowTarget = null;
    }

    // 빛나는 중에 대상이 사라질 수 있다 (먹는 물건 등)
    private void SetIntensity(float intensity)
    {
        if(_glowTarget != null) _glowTarget.SetGlowIntensity(intensity);
    }

    private void Init() => Shader.SetGlobalColor(DIRT_GLOW_COLOR_ID, _glowColor);

    private void BindGlowActionEvent()
    {
        UnbindGlowActionEvent();
        _glowAction.action.performed += OnGlowActionPerformed;
        _glowAction.EnableDirectAction();
    }

    private void UnbindGlowActionEvent()
    {
        _glowAction.action.performed -= OnGlowActionPerformed;
        _glowAction.DisableDirectAction();
    }
}
