# AdMob (`admob`)

> 상태: 에디터 흐름, Android APK 빌드, BlueStacks 에뮬레이터 테스트 광고 표시 검증함
> (2026-11-22, Google Mobile Ads Unity 플러그인 11.7.0, Unity 6000.3.9f1). 실제 휴대폰 기기는 `[미검증]`.

## 지원 범위

- 플랫폼: Android (어댑터 asmdef의 대상은 Android와 Editor). iOS 값은 입력과 저장만 받는다.
- 형식: 보상형.
- 에디터 Play: 플러그인이 대체 광고(Placeholder) 화면을 띄운다. 닫기 버튼은 5초 뒤 활성화되고, 닫으면 보상이 지급된 것으로 처리된다. **검증함**

## 설치

검증한 경로: **.unitypackage** (플러그인 11.7.0).

1. [Google Mobile Ads Unity 플러그인 릴리스](https://github.com/googleads/googleads-mobile-unity/releases)에서 `GoogleMobileAds-v11.7.0.unitypackage`를 받아 임포트한다.
   `Assets/GoogleMobileAds/`, `Assets/Plugins/Android/`, `Assets/Plugins/iOS/`가 생긴다.
2. External Dependency Manager가 Unity 레지스트리 패키지로 함께 들어온다.

```json
"com.unity.external-dependency-manager": "2.1.1"
```

- 11.6.0부터 최소 Unity 2022.3, 최소 Android API 24다.
- OpenUPM(`com.google.ads.mobile`)으로 설치하는 경로는 `[미검증]`. 그 경우 심볼이 자동으로 잡힌다(아래 활성화).

## 계정과 키

- 계정 없이 Google 공개 테스트 값을 쓴다. 설정 창의 **테스트 ID 채우기**가 아래 값을 넣는다.

| 항목 | Android | iOS |
|---|---|---|
| 앱 ID | `ca-app-pub-3940256099942544~3347511713` | `ca-app-pub-3940256099942544~1458002511` |
| 보상형 광고 단위 | `ca-app-pub-3940256099942544/5224354917` | `ca-app-pub-3940256099942544/1712485313` |

- 앱 ID와 광고 단위 ID는 공개돼도 되는 값이라 설정 에셋에 저장해 커밋한다.
- 실제 앱 ID를 쓸 때도 `AdMobSettings`의 **Force Test Ad Units**를 켜 두면 광고 단위는 테스트 값이 쓰인다. 출시 빌드 전 끈다.

## 프로젝트 설정

- Android 앱 ID는 SDK 설정 파일 `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`의 `adMobAndroidAppId`에도 들어가야 한다. 플러그인이 빌드 때 이 값을 Android manifest에 넣는다.
- 설정 창의 AdMob 화면 > **SDK 설정 파일** 영역이 두 값을 비교한다. 다르면 **SDK 설정에 반영**을 누른다. 기준 값은 설정 창(`AdMobSettings`)이다.
- `GoogleMobileAdsSettings`는 플러그인 내부(internal) 타입이라 설정 창은 에셋 필드 이름(`adMobAndroidAppId`, `adMobIOSAppId`)으로 읽고 쓴다. 플러그인 버전이 바뀌어 필드를 못 찾으면 설정 창이 오류를 표시한다.

## 활성화

1. `.unitypackage`로 설치했으므로 `versionDefines`가 SDK를 감지하지 못한다. 설정 창 AdMob 화면에서 빌드 대상별로 **심볼 추가**를 누른다 (`PS_SDK_ADMOB`).
   - 에디터 Play에서 쓰려면 지금 에디터의 빌드 대상(예: Windows)에도 넣는다.
   - 실제 광고는 Android 빌드 대상에 넣는다.
2. 컴파일이 끝나면 상태가 "설치됨"이 된다.
3. 광고 화면에서 AdMob을 체크해 프로필에 적용한다. 설정 에셋(`Assets/PlatformServices/Settings/ads/admob.asset`)이 만들어진다.
4. AdMob 화면 > **테스트 ID 채우기** → **SDK 설정에 반영**. 검사가 "문제 없음"이면 된다.

## 동작 확인

에디터 (검증함):

1. `Assets/Sample/Scenes/PlatformServicesTest.unity`를 열고 Play.
2. 광고 > 불러오기 → 실행 기록에 "광고 불러오기 성공".
3. 보상형 표시 → 대체 광고 화면, 5초 뒤 닫기 → "광고 표시: admob · 끝까지 시청".

Android APK 빌드 (검증함, 2026-11-22):

- Development APK, IL2CPP, 최소 API 25. Unity 내장 Gradle 8.13 / Android Gradle Plugin 8.10.0.
- 별도 Gradle 템플릿 없이 EDM 2.1.1의 빌드 시 자동 해석(`autoResolveOnBuild`)으로 의존성이 들어갔다.
- APK 안에 `com/google/android/gms/ads/rewarded/RewardedAd`(SDK)와 manifest의 테스트 앱 ID가 들어간 것을 확인했다.

Android 표시 (검증함, 2026-11-22, BlueStacks 에뮬레이터): 위 APK를 설치해 광고 > 불러오기 > 보상형 표시 순서로 Google 테스트 광고가 표시되는 것을 확인했다.
실제 휴대폰 기기에서는 `[미검증]`.

## 함께 쓸 때

Yandex Mobile Ads(UPM, Google EDM 요구)와 함께 설치해 확인했다. **검증함 (2026-11-22)**

- "Change Dependency Manager?" 창에서 **Keep Unity's**를 고르면 Unity EDM 하나로 두 SDK의 의존성이 해석된다.
- 두 SDK를 함께 넣은 APK가 Gradle 중복 클래스나 의존성 충돌 없이 빌드됐다.
- BlueStacks에서 우선순위 대체를 양방향으로 확인했다: 순서 바꾸기, 1순위 실패시키기(테스트 씬의 실제 SDK 교차 검증), 1순위가 다시 불러오는 중일 때의 자연 대체.
- 다른 미디에이션 SDK의 AdMob 어댑터와 Google Mobile Ads를 함께 설치하는 조합은 확인하지 않았다.

## 문제 해결

| 증상 | 원인 | 해결 |
|---|---|---|
| 컴파일 경고 CS0618 `RaiseAdEventsOnUnityMainThread is obsolete` | 11.x에서 사용 중단 | 어댑터는 이 옵션을 쓰지 않고 SDK 콜백을 직접 메인 스레드로 넘긴다 (이미 반영) |
| 설정 창에서 AdMob이 "심볼 필요" | `.unitypackage` 설치는 versionDefines로 감지되지 않음 | 심볼 추가 |
| 표시 결과가 "광고 위치가 없음" (NotSupported) | `AdMobSettings`에 그 광고 위치가 없음 | 광고 위치를 추가하거나 테스트 ID 채우기 |

## 제거

1. 광고 화면에서 AdMob 체크를 끈다.
2. 빌드 대상별로 **심볼 제거**.
3. `Assets/GoogleMobileAds/`, `Assets/Plugins/Android/googlemobileads-unity.aar`, `Assets/Plugins/Android/GoogleMobileAdsPlugin.androidlib`, `Assets/Plugins/iOS/`의 GMA 파일을 지운다.
4. 필요 없으면 `Assets/PlatformServices/Settings/ads/admob.asset`을 지운다.
