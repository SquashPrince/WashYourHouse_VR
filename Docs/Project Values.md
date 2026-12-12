# 프로젝트 값

Develrocket_VR은 개인 학습용 VR 프로젝트다. 현재 목표는 물대포로 표면의 오염을 씻어 내는 VR 청소 게임이며, UV 공간 RenderTexture 마스크 페인팅으로 구현한다.

| 항목 | 값 | 출처 |
|---|---|---|
| 프로젝트 형태 | 개인 학습 프로젝트 | 사용자 확인 (2026-12-11) |
| 대상 플랫폼 | VR 전용 (Meta Quest). AR 기능은 쓰지 않으며 패스스루는 허용 | 사용자 확인 (2026-12-11) |
| Unity 제품명, 제품 버전, 회사 설정값 | `Develrocket_VR`, `1.0`, `DefaultCompany` | `ProjectSettings/ProjectSettings.asset` |
| Unity Editor 버전 | `6000.3.9f1` | `ProjectSettings/ProjectVersion.txt` |
| 렌더 파이프라인 | URP `17.3.0`, 기본 에셋 `Assets/Settings/Project Configuration/Performance URP Config.asset` | `Packages/manifest.json`, `ProjectSettings/GraphicsSettings.asset` |
| 입력 시스템 | Input System `1.19.0`, Active Input Handling은 Input System Package | `Packages/manifest.json`, `ProjectSettings/ProjectSettings.asset` |
| XR 패키지 | 아래 목록 참고 | `Packages/manifest.json` |
| 빌드 씬 등록 | `Assets/Scenes/Study/SampleScene.unity` | `ProjectSettings/EditorBuildSettings.asset` |
| Android 최소 / 대상 SDK | `34` / `34` | `ProjectSettings/ProjectSettings.asset` |
| Android 스크립팅 백엔드 | IL2CPP | `ProjectSettings/ProjectSettings.asset` |
| namespace | 사용 안 함 | 사용자 확인 (2026-12-11) |
| 버전 관리 | Git 저장소 사용. 원격 `https://github.com/SquashPrince/WashYourHouse_VR`. Git 관련 규칙 적용 | `git remote -v`, 사용자 확인 (2026-12-11) |

XR 패키지 목록은 다음과 같다.

- XR Interaction Toolkit `3.5.1`
- XR Hands `1.8.1`
- OpenXR `1.17.1`
- Meta OpenXR `2.5.1`
- Android XR OpenXR `1.3.1`
- AR Foundation `6.5.0`
- XR Management `4.6.0`
- XR Core Utils `2.6.0`
- Composition Layers `2.5.0`

미확정 항목은 [프로젝트 설정](<Project Configuration.md>)에서 관리한다.
