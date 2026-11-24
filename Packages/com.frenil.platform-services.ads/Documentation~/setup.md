# 광고 세팅 매뉴얼

게임 프로젝트에 보상형 광고를 붙이는 순서. 처음부터 끝까지 이 문서만 따라가면 된다. SDK별 자세한 내용은 제공사 매뉴얼([admob.md](providers/admob.md), [yandex.md](providers/yandex.md))을, 동작 규칙과 엣지케이스 값은 [index.md](index.md)를 본다.

> 검증 환경: Unity 6000.3.9f1, Google Mobile Ads 11.7.0, Yandex Mobile Ads 8.6.0, External Dependency Manager(Unity) 2.1.1. 실제 광고 표시는 Android 에뮬레이터(BlueStacks)에서 확인했고 실제 휴대폰은 확인하지 않았다.

## 한눈에 보기

| 단계 | 할 일 | 결과 |
|---|---|---|
| 1 | 패키지 설치 | 공통·광고 패키지가 프로젝트에 들어온다 |
| 2 | 설정 에셋과 프로필 만들기 | 빌드 대상별로 쓸 제공사를 고를 수 있다 |
| 3 | 광고 SDK 설치 | 제공사 상태가 "설치됨"이 된다 |
| 4 | 제공사 적용과 설정 | 제공사 상태가 "적용됨", 검사 "문제 없음" |
| 5 | 게임 코드 연결 | 불러오기, 보상형 표시, 보상 지급 |
| 6 | 서버 연결 | 서버가 지급을 확인한 뒤에만 보상 |
| 7 | 테스트 | 에디터, 테스트 씬, Android |
| 8 | 출시 전 확인 | 테스트 값과 테스트용 제공사 제거 |

## 1. 패키지 설치

`Packages/manifest.json`의 `dependencies`에 **공통 패키지와 광고 패키지를 함께** 적는다. 카테고리 패키지는 공통 패키지를 자동으로 끌어오지 못한다(UPM은 Git URL 의존을 지원하지 않는다).

```json
"com.frenil.platform-services": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#v0.1.0",
"com.frenil.platform-services.ads": "https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.ads#v0.1.0"
```

- 개발·테스트용 가짜 서버(`FakeAdRewardBackend`)가 필요하면 `com.frenil.platform-services.testing`도 같은 형식으로 추가한다. 출시 빌드에는 넣지 않는다.
- 공통 패키지를 먼저 설치했다면, 설정 창(`Window > Frenil > Platform Services`) 첫 화면에서 **광고**를 눌러 같은 태그의 광고 패키지를 설치할 수도 있다.

**게임 asmdef 참조**: `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Ads.Core`, `Frenil.PlatformServices.Ads`. 결과 타입과 보상 대기열 타입이 Core 어셈블리에 있어 넷 다 필요하다.

## 2. 설정 에셋과 프로필 만들기

`Window > Frenil > Platform Services`를 연다.

1. **설정 에셋 만들기** → `Assets/PlatformServices/Resources/PlatformServicesConfig.asset`이 생긴다. 실행 때 `Resources`에서 읽으므로 위치를 바꾸지 않는다.
2. 위쪽 빌드 대상(Android / Windows / WebGL)을 고르고 **프로필 만들기** → `Assets/PlatformServices/Profiles/<대상>.asset`.
3. 광고를 쓰는 빌드 대상마다 반복한다. 프로필이 없는 빌드 대상에서는 광고가 `IsSupported == false`가 된다.

## 3. 광고 SDK 설치

쓸 SDK만 설치한다. 둘 다 설치해 우선순위로 함께 쓸 수도 있다.

| 제공사 | 설치 | 심볼 | 계정 |
|---|---|---|---|
| AdMob | Google Mobile Ads `.unitypackage` 11.7.0을 임포트 (`Assets/`) | `PS_SDK_ADMOB`를 설정 창에서 **직접 추가** | 테스트는 필요 없음 |
| Yandex | `manifest.json`에 OpenUPM 레지스트리와 `com.yandex.mobileads` 8.6.0 | 자동 (UPM) | 테스트는 필요 없음 |

자세한 순서는 [admob.md](providers/admob.md) "설치", [yandex.md](providers/yandex.md) "설치".

**EDM(External Dependency Manager) 정리**: AdMob은 Unity EDM(`com.unity.external-dependency-manager`)을, Yandex는 Google EDM을 요구한다. 함께 설치하면 "Change Dependency Manager?" 창이 뜬다. **Keep Unity's**를 누른다. Unity가 Google EDM 자리를 꺼진 자리표시 패키지(`Packages/com.google.external-dependency-manager/`)로 채우고 Unity EDM 하나만 동작한다. 이 상태로 두 SDK를 함께 넣은 APK가 Gradle 충돌 없이 빌드됐다. Custom Gradle 템플릿은 필요 없었다.

설치가 끝나면 설정 창 광고 화면에서 제공사 상태가 **설치됨**이어야 한다.

| 상태 | 뜻 | 할 일 |
|---|---|---|
| SDK 없음 | SDK가 감지되지 않음 | SDK 설치 |
| 심볼 필요 | SDK는 `Assets/`에 있지만 심볼이 없음 (AdMob) | 제공사 화면에서 **심볼 추가** (Android와, 에디터에서 쓸 빌드 대상) |
| 설치됨 | 컴파일됨, 프로필에는 없음 | 4단계 |

## 4. 제공사 적용과 설정

설정 창 광고 화면에서 빌드 대상을 고른 뒤:

1. 제공사를 **체크**해 프로필에 적용한다. 설정 에셋(`Assets/PlatformServices/Settings/ads/<제공사>.asset`)이 자동으로 만들어진다.
2. 여러 개면 ▲▼로 **우선순위**를 정한다. 위가 먼저 표시된다.
3. 제공사 이름을 눌러 제공사 화면으로 가서 설정한다.

| 제공사 | 설정 |
|---|---|
| AdMob | **테스트 ID 채우기** → **SDK 설정에 반영** (`GoogleMobileAdsSettings`의 앱 ID를 맞춘다) |
| Yandex | **데모 ID 채우기**. 앱 ID, SDK 키, 설정 파일이 없다. Android Target API 31 이상 |

4. 검사가 **문제 없음**이고 상태가 **적용됨**이면 된다.

**광고 위치(placement)**: 게임 코드는 공통 이름(예: `reward_daily`)으로 광고를 요청한다. 제공사마다 설정 에셋의 광고 위치 목록에 같은 이름과 그 제공사의 광고 단위 ID를 넣는다. 어떤 제공사에 그 위치가 없으면 그 위치에서만 건너뛴다.

## 5. 게임 코드 연결

```csharp
// 앱 시작 때 한 번
PlatformServices.Player.SetPlayerId(userId);                   // 계정 카테고리가 없으면 게임이 채운다
var rewards = PlatformAds.ConfigureRewards(myRewardBackend);   // 6단계의 IAdRewardBackend 구현
rewards.Granted += grant => GiveReward(grant);                 // 나중에 확인된 보상 (재시도, 앱 재시작). 연결한 바로 뒤에 건다
await PlatformServices.InitializeAsync();                      // 로그인하면 지난 실행에서 확인 못 받은 보상을 스스로 다시 보낸다

// 광고 버튼
var ads = PlatformAds.Service;
if (!ads.IsSupported) { HideAdButton(); return; }              // 이 플랫폼·프로필에 쓸 제공사 없음

await ads.LoadAsync("reward_daily");                           // 미리 불러 두면 좋다
var shown = await ads.ShowRewardedAsync("reward_daily");
if (!shown.IsSuccess) { ShowToast("광고를 불러오지 못했습니다"); return; }
if (shown.Value.Outcome != AdShowOutcome.Completed) return;    // 중간에 닫음: 보상 없음, 안내 없음

var claim = await PlatformAds.ClaimRewardAsync(shown.Value);   // 서버 확인 뒤에만 보상
if (claim.IsSuccess) GiveReward(claim.Value);
else if (claim.Error.Kind == ErrorKind.Pending) ShowToast("확인 중입니다. 확인되면 지급됩니다.");
```

- 버튼 활성화는 `ads.IsReady("reward_daily")`로 정한다.
- 결과는 예외 대신 `Result`로 온다. 실패 범주(`ErrorKind`)별 안내는 SPEC 5.2를 따른다.
- 게임 코드는 AdMob, Yandex를 이름으로 알 필요가 없다. 어느 제공사가 표시했는지는 `shown.Value.ProviderId`에 있다.

## 6. 서버 연결 (`IAdRewardBackend`)

게임 서버의 보상 지급 API를 이 인터페이스로 감싼다.

```csharp
public sealed class MyRewardBackend : IAdRewardBackend
{
    public async Awaitable<Result<AdRewardGrant>> GrantAsync(AdRewardClaim claim)
    {
        // claim.WatchId, claim.Placement, claim.ProviderId, claim.PlayerId를 서버로 보낸다.
        // 성공: new AdRewardGrant(watchId, placement, amount, alreadyGranted)
        // 서버 거절(한도 초과 등): Result.Fail(ErrorKind.Backend, ...)  → 다시 보내지 않는다
        // 통신 실패: Result.Fail(ErrorKind.Network, ...)               → 같은 시청 ID로 재시도한다
    }
}
```

서버가 지켜야 할 것:

- **같은 `WatchId`는 한 번만 지급한다.** 다시 오면 거절하지 말고 "이미 지급됨"(`alreadyGranted: true`)과 지급 내역을 성공으로 돌려준다. 클라이언트는 응답이 유실되면 같은 시청 ID로 다시 보낸다.
- 거절은 `Backend`, 통신 문제는 `Network`로 구분한다. 클라이언트는 `Backend`만 재시도하지 않는다.

클라이언트 쪽 동작(바꿀 필요 없음): 요청을 디스크에 먼저 저장 → 서버 요청(10초 시간 제한) → 응답 없으면 3회 자동 재시도(2초, 4초 대기) → 그래도 안 되면 `Pending`과 대기열 유지 → 다음 로그인 때(앱 재시작 포함) 스스로 다시 보냄. 유저가 재시도를 고르면 `ProcessPendingAsync`.

## 7. 테스트

| 어디서 | 무엇을 | 방법 |
|---|---|---|
| 에디터 | 흐름 전체를 SDK 없이 | 프로필에 `fake-a`, `fake`를 적용 |
| 에디터 | AdMob | AdMob 플러그인의 대체 광고. 닫기는 5초 뒤 활성화 |
| 에디터 | Yandex | 표시 미지원이라 초기화에서 빠진다(다른 제공사는 정상) |
| 테스트 씬 | 엣지케이스 20개 | `Assets/Sample/Scenes/PlatformServicesTest.unity` > 광고 > 시나리오 목록 (1순위가 fake일 때) |
| 테스트 씬 | 실제 SDK 교차 검증 | 광고 창의 **1·2순위 실패시키기**, **순서 바꾸기** (개발 빌드, 실제 SDK 오류로 대체 확인) |
| Android | 실제 테스트 광고 | Development APK를 기기·에뮬레이터에 설치 |

Android 확인 순서 (BlueStacks에서 검증함):

1. 광고 > 불러오기 > 보상형 표시 → 1순위 제공사 광고, 결과 "표시한 제공사"
2. **순서 바꾸기** → 다른 제공사가 먼저 표시
3. **1순위 실패시키기** → 불러오기 때 1순위가 실제 SDK 오류, 2순위가 표시
4. 1순위 광고를 끝낸 직후 다시 표시 → 1순위가 다시 불러오는 중이면 2순위가 표시 (자연 대체)

실제 휴대폰 확인 순서 `[미검증]` (계정 없이 테스트 광고만 쓴다):

1. 휴대폰 ▸ 설정 ▸ 휴대전화 정보 ▸ 빌드 번호를 일곱 번 눌러 개발자 옵션을 켜고, 개발자 옵션 ▸ USB 디버깅을 켠다.
2. USB로 연결하고 PC의 `adb devices`에 기기가 `device`로 보이는지 본다(휴대폰의 디버깅 허용 창에서 허용).
3. 테스트 앱 APK를 설치한다: Jenkins **APP=platform-test**, 또는 에디터 빌드 뒤 `adb install -r Builds/Android/PlatformTest.apk`.
4. 위 BlueStacks 순서 1~4를 그대로 한다. AdMob은 "Test Ad" 표시가 붙은 광고, Yandex는 데모 광고여야 한다.
5. 광고를 보는 중 홈 버튼으로 나갔다가 1분 뒤 돌아온다. 광고 시간 제한에 걸리지 않고 보상과 닫힘이 정상으로 와야 한다(멈춘 시간은 시간 제한에서 뺀다, SPEC 5.5).
6. 비행기 모드에서 보상형 표시 → 불러오기 실패. 비행기 모드를 끄고 보상을 받은 뒤 서버 응답 전에 앱을 끝내고 다시 켜면, 로그인 때 보상을 스스로 다시 보낸다.
7. 확인한 기기 이름, Android 버전, 날짜를 `admob.md`, `yandex.md`의 상태 줄에 적고 `[미검증]`을 지운다.

## 8. 출시 전 확인

- [ ] AdMob 설정의 **Force Test Ad Units**, Yandex 설정의 **Force Demo Ad Units**를 끈다.
- [ ] 실제 앱 ID(AdMob)와 실제 광고 단위 ID를 넣고, AdMob은 **SDK 설정에 반영**한다.
- [ ] 출시 빌드 대상 프로필에서 `fake`, `fake-a`, `fake-b`를 뺀다.
- [ ] `com.frenil.platform-services.testing`을 출시 빌드에서 뺀다(가짜 서버는 실제 지급을 하지 않는다).
- [ ] 실제 서버의 `IAdRewardBackend`가 연결됐는지, 같은 시청 ID를 한 번만 지급하는지 확인한다.
- [ ] 진단용 덮어쓰기(1·2순위 실패시키기)는 개발 빌드에서만 동작하므로 따로 끌 필요는 없다.
- [ ] 실제 휴대폰에서 한 번 이상 확인한다(이 매뉴얼은 에뮬레이터까지만 검증했다).

## 아직 하지 않은 것

- 광고 동의(GDPR, UMP). 하지 않기로 했다. EEA 사용자에게 출시하려면 광고를 불러오기 전에 AdMob UMP SDK로 동의를 받아야 한다.
- 전면, 배너 광고 (보상형만)
- iOS
