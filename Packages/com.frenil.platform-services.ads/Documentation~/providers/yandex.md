# Yandex Mobile Ads (`yandex`)

> 상태: 설치, 컴파일, AdMob과 함께 Android APK 빌드, BlueStacks 데모 광고 표시 검증함 (2026-11-22, Yandex Mobile Ads Unity 플러그인 8.6.0, Unity 6000.3.9f1).
> 실제 SDK끼리의 우선순위 대체(AdMob ↔ Yandex)도 BlueStacks에서 검증함.

## 지원 범위

- 플랫폼: Android (어댑터 asmdef의 대상은 Android와 Editor). iOS 값은 입력과 저장만 받는다.
- 형식: 보상형.
- 에디터: 플러그인이 더미 클라이언트를 써서 불러오기는 성공하지만 표시 콜백(보상, 닫힘)이 오지 않는다. 그래서 어댑터는 에디터에서 초기화를 `NotSupported`로 끝내 제공사 목록에서 빠진다. 다른 제공사는 그대로 동작한다. **검증함 (플러그인 소스 확인)**

## 설치

검증한 경로: **OpenUPM scoped registry**.

`Packages/manifest.json`:

```json
"dependencies": {
  "com.yandex.mobileads": "8.6.0"
},
"scopedRegistries": [
  {
    "name": "OpenUPM",
    "url": "https://package.openupm.com",
    "scopes": [
      "com.yandex",
      "com.google.external-dependency-manager"
    ]
  }
]
```

- 의존성으로 `com.yandex.mobileads.appmetrica.adrevenue.adapter` 1.0.0과 Google EDM(`com.google.external-dependency-manager` 1.2.178)이 따라온다.
- 범위를 `com.google` 전체로 열지 않는다. OpenUPM의 Google Mobile Ads 패키지가 해석돼 `Assets/`에 설치된 AdMob과 겹칠 수 있다.
- **EDM:** 이 프로젝트는 Unity EDM(`com.unity.external-dependency-manager`)을 쓴다. Yandex가 요구하는 Google EDM 자리는 Unity가 꺼진 자리표시 패키지(`Packages/com.google.external-dependency-manager/`)로 채운다. "Change Dependency Manager?" 창이 뜨면 **Keep Unity's**를 누른다. 자리표시 패키지는 커밋한다.
- Yandex 문서는 Custom Main Gradle Template과 Gradle Properties Template 사용을 안내한다(Google EDM 기준). 이 프로젝트는 **템플릿 없이** Unity EDM의 빌드 시 자동 해석만으로 APK가 빌드됐다. **검증함**

## 계정과 키

- 앱 ID와 SDK 키가 없다. 초기화 단계도 없다.
- 테스트는 공개 데모 광고 단위 `demo-rewarded-yandex`를 쓴다. 설정 창의 **데모 ID 채우기**가 넣는다. 데모 광고 단위가 Yandex 계정이나 앱 등록 없이 동작하는지는 Android에서 확인한다 (아래).
- 실제 광고 단위(`R-M-XXXXXX-Y`)는 Yandex Boost 화면에서 받는다. 공개돼도 되는 값이라 설정 에셋에 저장해 커밋한다.

## 프로젝트 설정

- Android Target API 31 이상 (Yandex 요구). 설정 창 검사가 확인한다. "자동"이면 설치된 최고 API를 쓰므로 통과한다.

## 활성화

1. UPM 설치라 `PS_SDK_YANDEX` 심볼이 자동으로 잡힌다. 설정 창 상태가 "설치됨"이면 된다.
2. 광고 화면에서 Yandex를 체크해 Android 프로필에 적용한다. 설정 에셋(`Assets/PlatformServices/Settings/ads/yandex.asset`)이 만들어진다.
3. Yandex 화면 > **데모 ID 채우기**. 검사가 "문제 없음"이면 된다.
4. AdMob과 함께 쓸 때는 광고 화면에서 ▲▼로 우선순위를 정한다.

## 동작 확인

Android APK 빌드 (검증함, 2026-11-22):

- Development APK, IL2CPP. Unity 내장 Gradle 8.13 / Android Gradle Plugin 8.10.0.
- Android 프로필 광고 제공사 `yandex > admob`.
- APK 안에 `com/yandex/mobile/ads/rewarded/RewardedAd`(Yandex)와 `com/google/android/gms/ads/rewarded/RewardedAd`(AdMob)가 함께 들어갔다.

Android 표시 (검증함, 2026-11-22, BlueStacks): 광고 > 불러오기 > 보상형 표시에서 Yandex 데모 광고가 표시됐고, 결과의 "표시한 제공사"가 `yandex`였다. **Yandex 계정이나 앱 등록 없이** 데모 광고 단위가 동작한다. 데모 광고 소재는 Yandex 자사 앱 광고(러시아어)였다.

실제 SDK끼리의 우선순위 대체 (검증함, 2026-11-22, BlueStacks): 테스트 씬 광고 창의 **실제 SDK 교차 검증** 버튼으로 확인했다.

- 순서 바꾸기: `yandex > admob` ↔ `admob > yandex`로 바꾸면 1순위 제공사의 광고가 표시됐다.
- 1순위 실패시키기: 1순위의 실제 SDK 불러오기가 실패하고 2순위 광고가 표시됐다(양방향).
- 자연 대체: 1순위 AdMob 광고를 끝낸 직후 다시 보상형 표시를 누르면 AdMob은 다시 불러오는 중이라 준비 안 됨 상태였고, 같은 요청에서 Yandex 광고가 표시됐다. 일부러 실패시키지 않은 실제 SDK 상황의 대체다.

확인 순서:

1. "1순위 yandex 실패시키기" → Yandex 광고 단위가 실행 중에만 존재하지 않는 값(`ps-debug-invalid-ad-unit`)으로 바뀐다 (개발 빌드에서만, 저장 안 함).
2. 불러오기 → 실행 기록에 Yandex의 실제 불러오기 오류가 남고, 제공사별 상태에서 `admob`만 준비됨.
3. 보상형 표시 → AdMob 테스트 광고, "표시한 제공사" `admob`.
4. 복구 후 "2순위 admob 실패시키기"로 반대 방향도 확인한다. "순서 바꾸기"는 프로필 에셋을 바꾸지 않고 우선순위를 뒤집는다.

표시 단계 실패는 실제 SDK로 만들 수 없어 fake 시나리오로만 확인한다.

## 함께 쓸 때

AdMob(`Assets/`에 .unitypackage 설치, Unity EDM)과 함께 설치해 APK를 빌드했다. Gradle 중복 클래스나 의존성 충돌은 없었다. **검증함 (빌드)**

- 두 SDK가 서로 다른 설치 방식(AdMob은 `Assets/`, Yandex는 UPM)과 서로 다른 EDM 요구(AdMob은 Unity EDM, Yandex는 Google EDM)를 가졌지만, Unity EDM 하나로 정리됐다.

## 문제 해결

| 증상 | 원인 | 해결 |
|---|---|---|
| "Change Dependency Manager?" 창 | Yandex 패키지가 Google EDM을 요구 | Keep Unity's |
| 에디터에서 Yandex가 제공사 목록에 없음 | 에디터는 광고 표시 미지원이라 초기화에서 뺐다 | 기기·에뮬레이터에서 확인 |

## 제거

1. 광고 화면에서 Yandex 체크를 끈다.
2. `manifest.json`에서 `com.yandex.mobileads` 줄과 OpenUPM 레지스트리를 지운다 (다른 패키지가 OpenUPM을 쓰지 않을 때).
3. `Packages/com.google.external-dependency-manager/`(자리표시)를 지운다.
4. 필요 없으면 `Assets/PlatformServices/Settings/ads/yandex.asset`을 지운다.
