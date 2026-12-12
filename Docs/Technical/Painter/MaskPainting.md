# 오염 마스크 페인팅 (물로 닦아 내는 원리)

## 1. 개요

오염이 덮인 표면을 물줄기로 맞히면 맞은 자리의 오염이 노이즈 모양으로 깎여 나가고, 닦인 자국은 그대로 남는다. 오브젝트마다 닦인 비율을 계산해, 기준을 넘으면 표면 전체가 깨끗해지며 번쩍이는 완료 연출이 나온다. 원래 텍스처는 살린 채 그 위에 오염을 덮어 표현하며, 물대포의 포물선 물줄기가 맞힌 지점을 입력으로 받는다.

## 2. 구성 요소

- Paintable : 오브젝트마다 오염 마스크를 만들고, 맞은 지점을 마스크에서 지우며, 닦인 비율을 계산해 완료 연출을 낸다.
- Paint/Brush 셰이더 : 모델을 UV 공간에 펼쳐 그리면서, 맞은 지점 주변의 마스크 값을 낮춘다.
- Paint Surface Shader Graph : 마스크 · 노이즈 · 원래 재질을 합성해 표면에 오염을 그린다.

## 3. 동작 원리

오브젝트마다 **오염 마스크**(한 채널 RenderTexture)를 하나씩 둔다. 마스크 값 `1` 은 오염, `0` 은 깨끗한 상태다. 닦기는 이 마스크의 값을 낮추는 일이고, 표면은 매 프레임 마스크를 읽어 오염을 그린다.

```mermaid
flowchart TD
    A[시작] --> B[마스크 생성 후 0으로 비움]
    B --> C[모델 전체를 1로 칠함<br>시작 평균값 읽기 요청]
    C --> D[표면 재질에 마스크 연결<br>노이즈 섞기 · 위치를 오브젝트마다 무작위로]
    D --> E{물줄기가 맞혔나?}
    E -- 아니오 --> E
    E -- 예 --> F[모델을 UV 공간에 펼쳐 그림<br>맞은 지점과의 실제 거리로 지울 양 계산]
    F --> G[마스크 값 낮춤<br>닦인 자국 누적]
    G --> H[표면이 마스크 · 노이즈로 오염 경계를 그림]
    G --> I{확인 주기가 됐고<br>새로 칠한 적이 있나?}
    I -- 아니오 --> E
    I -- 예 --> J[밉맵 생성<br>가장 작은 단계 = 전체 평균]
    J --> K[평균값 비동기 읽기<br>진행도 계산]
    K --> L{진행도가 기준 이상?}
    L -- 아니오 --> E
    L -- 예 --> M[마스크 전체를 0으로 비움]
    M --> N[번쩍임 켜고 서서히 줄임<br>닦기 갱신 종료]
```

### 3-1. 마스크에 쓰기 : 브러시

브러시는 화면이 아닌 **마스크 텍스처를 그리기 대상으로** 모델을 한 번 그린다.

1. **UV 공간에 펼치기** : 정점 단계에서 정점의 UV(`0~1`)를 클립 공간(`-1~1`)으로 옮겨 출력 위치로 쓴다. 그러면 모델이 텍스처 위에 펼쳐진 모양으로 그려지고, 각 픽셀이 마스크의 텍셀 하나에 대응한다. 플랫폼에 따라 텍스처 상하가 뒤집히는 경우는 세로축을 반전해 맞춘다.

    ```
    clipPos.xy = uv * 2 - 1      (UV_STARTS_AT_TOP 플랫폼은 y 반전)
    ```

2. **실제 위치 넘기기** : 화면 위치와 별개로, 그 정점의 실제 월드 위치와 월드 법선을 픽셀 단계로 넘긴다. 그래서 펼쳐진 텍셀 하나하나가 "이 텍셀은 실제 공간의 어디인가"를 알고 있다.

3. **지울 양 계산** : 텍셀의 월드 위치와 맞은 지점 사이의 실제 거리로 지울 양을 정한다. 가장자리는 `hardness` 로 부드럽게 줄어든다.

    ```
    dist    = distance(positionWS, HitPoint)
    amount  = 1 - smoothstep(radius * hardness, radius, dist)
    facing  = saturate(dot(normalWS, HitNormal) * 4)
    amount  = amount * lerp(1, facing, BackfaceCull)
    alpha   = amount * strength
    ```

    ![브러시가 지우는 양](Images/MaskPaintingBrushFalloff.svg)

    - **실제 거리로 판정하는 이유** : UV는 조각(아일랜드)으로 나뉘어 있어서, 실제로 붙어 있는 두 점이 UV에서는 멀리 떨어져 있을 수 있다. 실제 거리로 판정하면 UV 조각 경계에서도 자국이 끊기지 않는다.

    ![UV 공간에 펼쳐 그리고 실제 거리로 지우기](Images/MaskPaintingUVSpace.svg)

    - **면 방향 계수(`facing`)** : 맞은 면과 반대쪽을 보는 면은 지우지 않는다. 얇은 벽 앞면을 맞혔을 때, 거리 안에 들어오는 뒷면까지 닦이는 관통을 막는다.

    ![얇은 벽 뒷면은 지우지 않기](Images/MaskPaintingBackface.svg)

4. **누적 (알파 블렌드)** : 브러시 색은 깨끗한 값(`0`)이고 `alpha` 로 섞는다. 그래서 맞힐 때마다 마스크 값이 일정 비율씩 줄어든다.

    ```
    mask' = mask * (1 - alpha) + CleanValue * alpha
          = mask * (1 - alpha)            (CleanValue = 0)
    ```

    - `strength` 는 초당 세기에 프레임 시간을 곱한 값이라, 프레임레이트와 무관하게 같은 시간 동안 같은 양이 닦인다.
    - 깊이 비교와 컬링을 끄고 그린다. 펼쳐진 메쉬에서는 앞뒤 · 깊이 개념이 의미 없기 때문이다.

5. **처음 오염 채우기** : 시작할 때 마스크를 `0` 으로 비운 뒤, 아주 큰 반경 · 면 방향 거르기 꺼짐 · 오염 값(`1`)으로 같은 브러시를 한 번 그린다. UV가 덮는 텍셀만 `1` 이 되고, UV가 없는 빈 영역은 `0` 으로 남는다. 이 상태의 평균값이 진행도 계산의 기준(시작 평균)이 된다.

### 3-2. 마스크 읽기 : 표면 Shader Graph

표면 Shader Graph는 그룹 8개로 나뉜다. 데이터 흐름은 다음과 같다.

```mermaid
flowchart LR
    UV[UV<br>UV 채널 선택] --> Dirt
    UV --> Paint
    Base[Base<br>원래 색] --> Paint[Paint<br>칠하기 층 - 미사용]
    Dirt[Dirt<br>오염 덮임 A · 오염색] --> Mix[최종 합성<br>Base Color]
    Paint --> Mix
    Dirt --> Metalic[Metalic<br>Metallic · Smoothness]
    Dirt --> Normal[Normal<br>Normal 세기]
    Occlusion[Occlusion<br>AO]
    Flash[Flash<br>완료 번쩍임] --> Emission[Emission]
```

#### UV 그룹 : UV 채널 선택

- 노드 흐름 : `UV(UV0)` · `UV(UV1)` → Keyword `UseUV2` (`Off` / `On`)
- 마스크 · 노이즈 · 칠하기 텍스처가 모두 이 UV를 쓴다. 브러시 셰이더도 같은 Keyword로 같은 채널을 고르므로, **쓰는 쪽과 읽는 쪽의 UV가 항상 같다.**

```
uv = UseUV2 ? UV1 : UV0
```

- 칠하기 대상은 기본으로 라이트맵 UV(UV1)를 쓴다. 외부 에셋 모델의 UV0는 텍스처 반복용이라 겹치거나 `0~1` 범위를 벗어나는 경우가 많다. 그러면 맞힌 곳과 다른 텍셀이 칠해져 엉뚱한 위치가 닦인다. 라이트맵 UV는 겹치지 않고 `0~1` 안에 들어가도록 만들어진다.
- 대상 모델은 Import 설정의 `Generate Lightmap UVs` 를 켜서 UV2를 만들어 둔다. UV2가 없으면 모든 정점의 UV가 `(0, 0)` 으로 읽혀 메쉬 전체가 마스크의 한 점에 몰리고, 오류 없이 칠하기가 실패한다. 그래서 UV2 사용이 켜져 있는데 메쉬에 UV2가 없으면 에디터에서 경고를 띄운다.
- UV0가 겹치지 않는 메쉬는 오브젝트별로 UV2 사용을 끄고 UV0를 쓸 수 있다.

#### Dirt 그룹 : 오염 덮임 계산 (핵심)

마스크 값을 노이즈와 비교할 **기준선**으로 바꿔, 닦인 정도에 따라 노이즈가 어두운 곳부터 오염이 깎여 나가게 한다.

- **기준선** : "이 값보다 밝으면 오염을 남기고, 어두우면 지운다"를 가르는 값이다. 픽셀마다 노이즈 값을 기준선과 비교한다. 닦을수록 기준선이 올라가, 노이즈가 어두운(값이 낮은) 픽셀부터 차례로 지워진다. 그래서 오염이 한꺼번에 옅어지지 않고 노이즈 모양으로 구멍이 뚫리듯 깎여 나간다.
- **값과 색** : 텍스처 값은 검정이 `0`, 흰색이 `1` 이다.
    - 오염 마스크 : 흰색(`1`)이 오염, 검정(`0`)이 깨끗한 상태다. 처음에 흰색으로 채우고, 닦을수록 검게 칠해진다.
    - 노이즈 : 밝은 곳일수록 오염이 오래 남고, 어두운 곳부터 먼저 닦인다.
- **부드러운 경계** : `DirtSoftness` 는 기준선을 딱 잘린 선 대신 폭이 있는 띠로 만들어, 오염 경계가 부드럽게 흐려지게 한다.

- 노드 흐름
    1. `Sample Texture 2D LOD (DirtMask, uv, LOD 0)` → `R` → `One Minus`
    2. `DirtSoftness` → `Multiply(×2)` → `Add(+1)` → 1과 `Multiply` → `Subtract(DirtSoftness)` = 기준선 `c`
    3. `c - DirtSoftness`, `c + DirtSoftness` → `Smoothstep` 의 `Edge1`, `Edge2`
    4. `Tiling And Offset (uv, DirtTiling, DirtOffset)` → `Sample Texture 2D (DirtNoise)` → `R` = `n1` <br>
       `Tiling And Offset (uv, DirtTiling2, DirtOffset2)` → `Sample Texture 2D (DirtNoise2)` → `R` = `n2` <br>
       `Lerp (n1, n2, NoiseBlend)` = `n` → `Smoothstep` 의 `In`
    5. `Lerp (DirtMinOpacity, 1, n)` 과 `Smoothstep` 결과를 `Multiply` = 오염 덮임 `A`
    6. `Lerp (DirtColor, DirtColor2, n)` = 오염색

- 수식

    ```
    m = DirtMask(uv, LOD 0).r                       // 1 = 오염, 0 = 깨끗
    s = DirtSoftness
    n = lerp( DirtNoise (uv * DirtTiling  + DirtOffset ).r,
              DirtNoise2(uv * DirtTiling2 + DirtOffset2).r,
              NoiseBlend )

    c = (1 - m) * (1 + 2s) - s                      // 기준선
    D = smoothstep(c - s, c + s, n)                 // 기준선과 비교한 오염 덮임
    A = D * lerp(DirtMinOpacity, 1, n)              // 최종 오염 덮임
    DirtCol = lerp(DirtColor, DirtColor2, n)
    ```

    ![노이즈와 기준선으로 오염이 깎여 나가는 원리](Images/MaskPaintingNoiseThreshold.svg)

    - 그림 읽는 법 : 왼쪽 노이즈 텍스처의 빨간 줄 한 줄을 잘라, 픽셀 밝기를 높이로 펼친 것이 파란 곡선이다. 곡선 바로 아래 회색 띠가 같은 줄의 실제 밝기이고, 맨 아래 막대가 그 줄이 화면에 보이는 모습이다.

- 양 끝 확인
    - `m = 1` (닦기 전) : `c = -s`, 경계는 `[-2s, 0]`. 노이즈 `n ≥ 0` 이므로 `D = 1`, 전체가 오염으로 덮인다.
    - `m = 0` (다 닦음) : `c = 1 + s`, 경계는 `[1, 1 + 2s]`. 노이즈 `n ≤ 1` 이므로 `D = 0`, 오염이 완전히 사라진다.
    - 그 사이 : 기준선이 `-s` 에서 `1 + s` 로 올라가며, 노이즈 값이 기준선보다 낮은 곳부터 오염이 사라진다. `(1 + 2s)` 를 곱하는 이유는 부드러운 경계 폭(`±s`)까지 포함해 기준선이 노이즈 범위 `0~1` 을 완전히 벗어나게 하기 위해서다. 그래야 양 끝에서 오염이 남거나 덜 덮이는 일이 없다.
- 노이즈 두 장을 서로 다른 반복 크기로 겹쳐 반복 무늬가 덜 보이게 한다. 시작할 때 오브젝트마다 `NoiseBlend` 와 두 `Offset` 을 무작위로 정해, 같은 재질이라도 오염 모양이 다르게 보인다.
- 노이즈 값 `n` 은 기준선 비교 · 불투명도 · 오염색에 모두 쓰인다. 노이즈가 높은 곳일수록 오래 남고, 진하고, 두 번째 오염색에 가깝다.
- **`Sample Texture 2D LOD` 를 쓰는 이유** : 마스크는 진행도 계산을 위해 밉맵을 가진다. 일반 샘플링은 거리에 따라 흐린 밉 단계를 읽어 오염 경계가 뭉개지므로, 항상 가장 선명한 `LOD 0` 을 읽는다.

#### Base 그룹 : 원래 색

```
BaseCol = BaseMap(UV0) * BaseColor
```

- 기존 에셋 재질의 텍스처를 그대로 살리기 위한 그룹이다.

#### Paint 그룹 : 칠하기 층 (현재 미사용)

```
PaintCol = lerp(BaseCol, PaintMask.rgb, PaintMask.a)
```

- 처음 스플래툰처럼 표면을 칠하는 표현이나 데칼 셰이더를 구상하면서 남겨 둔 그룹이다.
- 지금은 텍스처를 넣지 않는다. 비어 있으면 기본값이 검정(`a = 0`)이라 `PaintCol = BaseCol` 로 지나간다.

#### 최종 합성 : 오염 덮임 `A` 로 재질 전체를 바꾸기

오염 덮임 `A` 하나로 색뿐 아니라 재질 성질까지 함께 바꾼다. 오염은 금속광 · 광택 · 표면 굴곡을 덮는 진흙층처럼 보인다.

```
Base Color = lerp(PaintCol, DirtCol, A)
Metallic   = lerp(M, 0, A)
Smoothness = lerp(S, DirtSmoothness, A)
Normal     = NormalStrength(NormalMap(UV0), NormalScale * (1 - A))
```

#### Metalic 그룹 : 금속도 · 광택

```
M = UseMatalic ? MetallicMap.r                : Metallic
S = UseMatalic ? MetallicMap.a * Smoothness   : Smoothness
```

- 원래 에셋의 Metallic 맵 사용 여부를 Keyword로 고른다. 결과는 위 최종 합성에서 오염 덮임만큼 `0` 과 `DirtSmoothness` 쪽으로 끌려간다.

#### Normal 그룹 : 표면 굴곡

- `Normal Strength` 의 세기에 `(1 - A)` 를 곱한다. 오염이 덮인 곳은 굴곡이 평평해지고, 닦이면 원래 굴곡이 드러난다.

#### Occlusion 그룹 : 주변광 차폐

```
Occlusion = lerp(1, OcclusionMap(UV0).g, OcclusionStrength)
```

- 오염과 무관하게 원래 재질 표현을 유지한다.

#### Flash 그룹 : 완료 번쩍임

```
Emission = UseFlash ? FlashEmission * FlashAmount * Fresnel(N, V, 1) : 0
```

- 완료 순간에만 Keyword를 켜고, `FlashAmount` 를 `1` 에서 `0` 으로 줄인다. `Fresnel Effect` 를 곱해 가장자리부터 빛나는 느낌을 준다. 평소에는 Keyword가 꺼져 있어 계산하지 않는다.

### 3-3. 진행도와 완료

1. **평균 구하기** : 마스크의 밉맵을 생성하면 가장 작은 단계(1×1)가 마스크 전체의 평균값이 된다. GPU가 평균을 대신 계산하므로 텍셀을 하나씩 읽지 않는다.
2. **비동기 읽기** : 그 한 텍셀만 `AsyncGPUReadback` 으로 요청한다. 결과가 몇 프레임 뒤에 도착하므로 렌더링이 멈추지 않는다.
3. **진행도** : UV가 없는 빈 영역은 처음부터 `0` 이라, 시작 평균으로 나눠 실제 표면 기준 비율로 바꾼다.

    ```
    Progress = saturate(1 - avg / avgStart)
    ```

    ![밉맵으로 마스크 전체 평균 구하기](Images/MaskPaintingMipAverage.svg)

4. **확인 주기** : 정해진 간격마다, 그 사이 새로 칠한 적이 있을 때만 읽는다.
5. **완료** : 진행도가 기준 이상이 되면 완료 이벤트를 보낸다. 마스크 전체를 `0` 으로 비워 남은 얼룩을 없애고, Flash Keyword를 켜 일정 시간 동안 번쩍임을 줄인 뒤 끈다. 이후 해당 오브젝트는 닦기 갱신을 멈춘다.

## 4. 구현 과정

- 활용한 기능 : `RenderTexture`(단일 채널 · 밉맵 수동 생성), `CommandBuffer`(`SetRenderTarget` · `DrawRenderer` · `ClearRenderTarget` · `GenerateMips` · `RequestAsyncReadback`), `AsyncGPUReadback`, URP HLSL 셰이더(정점 UV → 클립 공간 변환, 블렌드 상태), Shader Graph(Keyword · `Sample Texture 2D LOD` · `Tiling And Offset` · `Smoothstep` · `Normal Strength` · `Fresnel Effect`), 머티리얼 인스턴스
- 구현 과정 :
    1. **기록 방식 선택** : 닦은 자국을 모델 UV 공간의 RenderTexture 마스크에 기록했다. 메쉬 모양과 무관하게 벽 · 소품 어디에나 같은 방식으로 붙일 수 있고, 칠하기와 진행도 계산을 모두 GPU에서 처리해 Quest에서도 가볍다. 자국은 텍스처에 누적되어 사라지지 않는다.
    2. **오브젝트별 마스크** : 오브젝트마다 마스크와 표면 재질 인스턴스를 만들어, 같은 재질을 쓰는 오브젝트끼리도 닦인 상태 · 오염 모양이 따로 관리된다.
    3. **UV 공간 브러시** : 모델을 UV 좌표대로 마스크 위에 펼쳐 그리는 셰이더를 만들었다. 칠할 때마다 그리기 명령을 바로 실행한다.
    4. **판정 방식** : 지울 범위를 UV 거리 대신 실제 월드 거리로 판정하고, 반대쪽을 보는 면은 거르게 했다. UV 조각 경계에서 자국이 끊기는 문제와 얇은 벽 뒷면까지 닦이는 관통을 막기 위해서다.
    5. **노이즈 마스킹 표면** : 원래 텍스처 위에 노이즈와 기준선으로 오염을 덮는 Shader Graph를 만들었다. 오염이 단순한 색 변화로 보이지 않고, 닦을수록 노이즈 모양으로 깎여 나간다. 오염 덮임 하나로 색 · 광택 · 금속도 · 굴곡을 함께 바꿨다.
    6. **UV 채널 선택** : 브러시와 표면이 같은 Keyword로 라이트맵 UV를 함께 쓰도록 했다. 처음에는 필요한 모델만 켜는 선택 기능이었다. 맵의 외부 에셋 구조물에서 맞힌 곳은 안 닦이고 다른 곳이 닦이는 문제가 생겼는데, 원인은 텍스처 반복용 UV0였다. 그래서 라이트맵 UV를 기본값으로 바꾸고, 대상 모델에서 `Generate Lightmap UVs` 를 켰다. UV2가 없는 메쉬는 에디터 경고로 알리게 해, 설정을 빠뜨려도 바로 알 수 있게 했다.
    7. **진행도** : 밉맵 최소 단계의 평균을 비동기로 읽어 진행도를 계산했다. 빈 UV 영역의 영향을 없애려고 시작 평균을 기준으로 삼았다.
    8. **완료 연출** : 기준을 넘으면 마스크를 비우고 Fresnel 번쩍임을 서서히 줄이는 연출을 넣었다.

## 5. 기존 방식과 비교

- 기존 방식 :
    1. **데칼 프로젝터** : 닦은 자리에 데칼 프로젝터 오브젝트를 생성해 뿌렸다. 오브젝트가 계속 늘어나는 방식이라 VR 환경에 어울리지 않는다고 판단했다.
    2. **서피스 데칼** : 표면에 데칼을 입히는 방식으로 바꿨으나, 오염 표현이 색 바꾸기에 그쳐 기존 텍스처를 살리지 못했다. 그래서 원래 텍스처 위에 노이즈 마스킹으로 오염을 덮는 방식으로 정했다.
    3. **UV 반경 지우기 → 파티클 충돌** : 지우기는 처음부터 UV 마스크에 반경으로 지우는 방식이었다. 이후 파티클이 표면에 충돌한 지점을 같은 방식으로 지우는 형태로 바꿨는데, 동작은 잘 됐지만 지금 쓰려는 포물선 물줄기에 파티클을 적용할 수 없었고 이펙트도 보기 좋지 않았다.
- 달라진 점 : 다시 맞은 지점 기준의 UV 반경 지우기로 돌아왔고, 맞은 지점은 물대포가 계산한 포물선의 충돌 지점에서 받는다. 포물선은 보이는 물줄기 이펙트에만 쓰인다.
- 개선된 점 :
    - 오브젝트를 생성하지 않고 텍스처 하나에 자국을 누적한다.
    - 원래 텍스처 · 재질 표현을 살린 채, 노이즈 모양으로 오염이 깎여 나가는 표현을 얻었다.
    - 보이는 물줄기의 착탄 지점과 닦이는 위치가 같은 계산에서 나온다.
    - 오브젝트마다 닦인 비율을 계산해 완료 판정 · 연출에 쓸 수 있다.
