# 외부 프로젝트에 패키지 적용하기 (직접 확인 시나리오)

이 저장소 밖의 새 Unity 프로젝트에 플랫폼 서비스를 처음부터 붙여 **카테고리가 제대로 적용되는지 확인하는** 순서다. 확인용 가짜 서버(`testing`)를 쓴다.

> **실제 게임에 붙일 때(최소 경로)**는 확인용 패키지가 필요 없다.
> 1. 공통 패키지를 Git 주소로 설치하고, 설정 창(**Window ▸ Frenil ▸ Platform Services**)에서 쓸 카테고리만 설치한다.
> 2. 설정 창에서 설정 에셋과 빌드 대상 프로필을 만들고 카테고리마다 실제 제공사를 적용한다.
> 3. 계정, 광고 보상, 결제를 쓰면 게임 서버 API를 연결한다(`IAuthBackend`, `IAdRewardBackend`, `IPurchaseBackend`). 공통 README "게임이 연결할 서버".
> 4. 게임 asmdef가 있으면 설정 창 **게임 어셈블리 참조**로 참조를 넣고, `PlatformServices.InitializeAsync()`를 부른다.

- 걸리는 시간: 40분 안팎(패키지 받는 시간 포함)
- 필요한 것: Unity 6000.3.9f1, Git(GitHub 로그인된 상태). 외부 SDK와 계정은 필요 없다.
- 단계마다 **기대 결과**가 있다. 다르면 그 단계에서 멈추고 콘솔 로그와 화면을 남긴다.

| 부 | 단계 | 확인하는 것 |
|---|---|---|
| 1. 설치 | 0~2 | Git 주소 설치, 설정 창의 카테고리 설치 |
| 2. 설정 | 3~4 | 설정 에셋과 프로필, 제공사 적용 |
| 3. 게임 코드 | 5~7 | README 예제만으로 여섯 카테고리 동작, 자동 이벤트와 저장 파일 |
| 4. 테스트 씬 | 8~9 | testing 패키지 샘플 가져오기, 엣지케이스 창 |
| 덧붙임 | 10~12 | 바꿔 보기, 막힐 때, 결과 남기기 |

---

## 1부. 설치

### 0. 준비

1. Unity Hub ▸ **New project** ▸ **Universal 3D**(또는 빈 템플릿)로 새 프로젝트를 만든다. 위치는 이 저장소 **밖**이다. 아래 예는 프로젝트 이름을 `ps-try`로 둔다.
2. 저장소가 비공개라 Unity가 쓰는 Git이 GitHub에 접근할 수 있어야 한다. 아래가 해시 한 줄을 돌려주면 된다.

```powershell
git ls-remote https://github.com/Frenil-client/unity-platform-services.git main
```

> 원격 `main`에 푸시된 커밋만 설치된다. 로컬에서만 고친 내용은 들어가지 않는다.

### 1. 공통 패키지와 가짜 서버 설치

1. **Window ▸ Package Management ▸ Package Manager**를 연다.
2. 왼쪽 위 **+ ▸ Install package from git URL...**에 아래 주소를 넣고 **Install**.

```
https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#main
```

3. 같은 방법으로 가짜 서버 패키지(`testing`)를 설치한다. 실제 서버 대신 로그인 검증, 광고 보상 지급, 영수증 검증을 흉내 낸다.

```
https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.testing#main
```

| 주소 부분 | 뜻 |
|---|---|
| `https://github.com/…/unity-platform-services.git` | 저장소 |
| `?path=Packages/…` | 저장소 안 패키지 폴더. `#`보다 앞에 온다 |
| `#main` | 받을 브랜치(또는 커밋, 태그). 태그 `v0.1.0`을 만든 뒤에는 `#v0.1.0` |

**기대 결과**
- [ ] Package Manager ▸ In Project에 `Frenil Platform Services`와 `Frenil Platform Services - Testing`이 보인다.
- [ ] 콘솔에 빨간 오류가 없다. `testing`은 카테고리가 없어 대부분 꺼져 있다(정상).
- [ ] 메뉴에 **Window ▸ Frenil ▸ Platform Services**가 생긴다.

### 2. 설정 창에서 카테고리 설치

**Window ▸ Frenil ▸ Platform Services**를 연다.

1. 첫 화면 "카테고리" 목록에서 체크가 꺼진 카테고리를 누른다.
2. "카테고리 설치" 창의 주소가 1단계 주소에서 `path=`만 바뀐 형태(같은 저장소, 같은 `#main`)인지 보고 **설치**.
3. 계정, 분석, 광고, 결제, 저장, 업적, 리소스 일곱 개를 모두 설치한다. 하나씩 끝난 뒤 다음을 누른다.

**기대 결과**
- [ ] 일곱 카테고리 모두 체크가 켜진다.
- [ ] `Packages/manifest.json`에 카테고리 일곱 줄이 1단계와 같은 저장소 주소로 들어 있다.
- [ ] 콘솔에 오류가 없다. SDK가 없는 제공사(AdMob, Yandex, Unity IAP, Steam, Firebase, Addressables)는 조용히 컴파일에서 빠진다.

---

## 2부. 설정

### 3. 설정 에셋과 프로필 만들기

같은 창 아래쪽 "현재 빌드 대상" 절에서 한다.

1. **설정 에셋 만들기** → `Assets/PlatformServices/Resources/PlatformServicesConfig.asset`
2. "Windows 프로필" 옆 **만들기** → `Assets/PlatformServices/Profiles/Windows.asset`, 설정 에셋의 Windows 칸에 연결된다.

**기대 결과**
- [ ] 두 에셋이 위 경로에 생기고 창의 "Windows 프로필" 칸이 채워진다.

### 4. 제공사 고르기

창에서 카테고리를 누르면 제공사 목록이 나온다. 아래처럼 **적용**한다.

| 카테고리 | 적용할 제공사 | 창에서 |
|---|---|---|
| 계정 | `fake` | 적용 |
| 분석 | `local-log` | 적용 |
| 결제 | `fake` | 적용 |
| 저장 | `local-file` | 적용 |
| 업적 | `fake` | 적용 |
| 리소스 | `fake` | 적용 (Addressables가 없으면 받을 것 없는 최신 상태로 돈다) |
| 광고 | `fake` | 적용 |

fake 제공사는 카테고리 화면 아래 "테스트용" 절에 있다.

**기대 결과**
- [ ] 적용한 제공사 버튼이 "적용 해제"로 바뀐다.
- [ ] `Windows.asset` 인스펙터에 카테고리 일곱 개가 보인다.

---

## 3부. 게임 코드

### 5. 게임 코드 붙이기

1. `Assets/Game/QuickstartGame.cs`를 만들고 아래를 붙여 넣는다. 각 패키지 README의 "사용" 절을 이어 붙인 것이다. README만 보고 직접 써 봐도 된다(막힌 곳은 10단계에 적는다).
2. asmdef는 만들지 않는다. 패키지 어셈블리가 모두 자동 참조라 `Assembly-CSharp`에서 바로 보인다. (asmdef를 쓰면 설정 창 첫 화면 **게임 어셈블리 참조**에서 asmdef를 고르고 카테고리를 체크한 뒤 **참조 넣기**. 가짜 서버를 쓰는 이 코드는 "가짜 서버(testing)도 참조"를 켠다.)
3. 씬에 빈 GameObject를 만들고 `QuickstartGame`을 붙인다.

```csharp
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Achievements;
using Frenil.PlatformServices.Ads;
using Frenil.PlatformServices.Analytics;
using Frenil.PlatformServices.Auth;
using Frenil.PlatformServices.CloudSave;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Testing.Ads;
using Frenil.PlatformServices.Testing.Auth;
using Frenil.PlatformServices.Testing.Purchase;
using UnityEngine;

public sealed class QuickstartGame : MonoBehaviour
{
    private async void Start()
    {
        // 1. 초기화 전에: 서버 연결(여기서는 testing의 가짜 서버), 분석 스키마, 저장 형식, 업적 정의
        PlatformAuth.Configure(new FakeAuthBackend());
        PlatformAds.ConfigureRewards(new FakeAdRewardBackend());
        PlatformPurchase.Configure(new FakePurchaseBackend());
        PlatformAnalytics.Configure(new AnalyticsSchema()
            .AddPlatformEvents()
            .Define("stage_cleared", new ParamDefinition("stage", ParamType.Int, required: true)));
        PlatformCloudSave.Configure(new SaveFormat(1));
        PlatformAchievements.Configure(new[] { new AchievementDefinition("first_purchase") });

        // 2. 수집 동의(처음 한 번, 답은 저장된다)
        if (PlatformAnalytics.Service.Consent == ConsentState.Unknown) PlatformAnalytics.Service.SetConsent(ConsentState.Granted);

        // 3. 초기화: 계정이 먼저 되고 자동 로그인까지 한다
        var init = await PlatformServices.InitializeAsync();
        Log($"초기화: {init}, 프로필 {PlatformServices.ActiveProfile?.name}");
        Log($"계정: {PlatformAuth.Service.CurrentUser}");

        // 4. 광고: 불러오기 → 보상형 표시 → 서버 지급 확인
        await PlatformAds.Service.LoadAsync("reward_daily");
        var shown = await PlatformAds.Service.ShowRewardedAsync("reward_daily");
        Log($"광고 표시: {(shown.IsSuccess ? shown.Value.Outcome.ToString() : shown.Error.ToString())}");
        if (shown.IsSuccess && shown.Value.Outcome == AdShowOutcome.Completed)
        {
            var claim = await PlatformAds.ClaimRewardAsync(shown.Value);
            Log($"광고 보상: {(claim.IsSuccess ? "지급 확인" : claim.Error.ToString())}");
        }

        // 5. 결제
        var bought = await PlatformPurchase.Service.PurchaseAsync("gem_100");
        Log($"구매: {(bought.IsSuccess ? bought.Value.ProductId + " 지급" : bought.Error.ToString())}");

        // 6. 업적
        var unlocked = await PlatformAchievements.Service.UnlockAsync("first_purchase");
        Log($"업적: {(unlocked.IsSuccess ? "first_purchase 달성" : unlocked.Error.ToString())}");

        // 7. 분석
        var tracked = await PlatformAnalytics.Service.TrackAsync("stage_cleared", new Dictionary<string, object> { { "stage", 3 } });
        Log($"분석: {tracked}");

        // 8. 저장 → 불러오기
        var saved = await PlatformCloudSave.Service.SaveAsync("main", "{\"gems\":100}");
        var loaded = await PlatformCloudSave.Service.LoadAsync("main");
        Log($"저장: {(saved.IsSuccess ? "성공" : saved.Error.ToString())}, 불러오기: {(loaded.IsSuccess ? loaded.Value?.Payload : loaded.Error.ToString())}");
    }

    private static void Log(string line) => Debug.Log("[Quickstart] " + line);
}
```

**기대 결과**
- [ ] 컴파일 오류가 없다.

### 6. 실행

Play를 누르고 콘솔 검색창에 `[Quickstart]`를 넣는다.

```
초기화: Success, 프로필 Windows
계정: player-0001 (fake:anon-…, anonymous)
광고 표시: Completed
광고 보상: 지급 확인
구매: gem_100 지급
업적: first_purchase 달성
분석: stage_cleared: local-log: Sent …
저장: 성공, 불러오기: {"gems":100}
```

**기대 결과**
- [ ] 여덟 줄이 이 순서로 나온다.
- [ ] 노란 경고와 빨간 오류가 없다.

### 7. 파일로 남은 것 확인

에디터의 `persistentDataPath`는 `%USERPROFILE%\AppData\LocalLow\<회사 이름>\<프로젝트 이름>`이다. 회사 이름은 Project Settings ▸ Player에 있다(기본 `DefaultCompany`).

```powershell
Get-Content "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\ps-try\PlatformServices\analytics\events.jsonl"
```

```powershell
Get-ChildItem "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\ps-try\PlatformServices\cloudsave" -Recurse
```

**기대 결과**
- [ ] `events.jsonl`에 `login`, `ad_reward_granted`, `purchase_completed`, `achievement_unlocked`, `stage_cleared`가 있다. `stage_cleared` 말고는 게임 코드가 보내지 않았는데 패키지가 스스로 기록한 것이다.
- [ ] `cloudsave\player-0001\main.sav`가 있다.

---

## 4부. 테스트 씬

### 8. 샘플 가져오기

테스트 씬은 testing 패키지의 샘플이다. 패키지를 받아도 저절로 들어오지 않고, 가져오기를 눌러야 `Assets/Samples/`에 복사된다. 샘플 코드는 UISystem(창과 팝업을 여는 UI 패키지)이 있어야 컴파일되고, 카테고리는 설치된 것만 쓴다.

1. Package Manager(In Project)에서 `Frenil Platform Services - Testing`을 고르고 상세 화면의 **Samples** 탭 ▸ `Platform Services Test` ▸ **Import**.
2. UISystem이 없으면 콘솔에 `[PlatformServicesTest] UISystem 패키지가 없어 테스트 씬 코드를 컴파일하지 않았습니다. …`가 나온다. **Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 설치** ▸ **설치**.
   - 메뉴 대신 직접 설치해도 된다: `https://github.com/Frenil-client/unity-ui-system.git?path=/Assets/UISystem#v0.3.1`

**기대 결과**
- [ ] `Assets/Samples/Frenil Platform Services - Testing/0.1.0/Platform Services Test/`가 생긴다.
- [ ] UISystem이 빠진 동안에도 빨간 컴파일 오류가 없다(노란 안내 경고 한 줄).
- [ ] UISystem 설치 뒤 콘솔에 `[PlatformServicesTest] UISystem 부팅 설정이 없어 …/Resources/UIBootstrap.asset을 만들었습니다.`가 한 번 나온다.

### 9. 테스트 씬 돌려 보기

카테고리를 나중에 적용하는 흐름을 보려면, 이 단계를 2단계에서 광고만 설치한 상태로 먼저 해 본다(이미 여섯 개를 설치했다면 3번부터).

1. 가져온 폴더의 `Scenes/PlatformServicesTest.unity`를 열고 Play.
2. 카테고리를 나중에 적용해 본다: Play를 멈추고 **Window ▸ Frenil ▸ Platform Services**에서 빠진 카테고리(예: 결제)를 설치한 뒤 다시 Play.
3. 켜진 카테고리를 차례로 눌러 창을 열어 본다.
4. 모든 시나리오를 쓰려면 프로필을 샘플 것으로 바꾼다: `Assets/PlatformServices/Resources/PlatformServicesConfig`의 **Editor Override**에 샘플의 `Profiles/PlatformServicesTest`를 넣고 다시 Play. 4단계 프로필은 광고 제공사가 하나뿐이라 2순위가 필요한 시나리오(1순위 초기화 실패 등)를 쓸 수 없다.
5. 광고 창 ▸ 시나리오 하나(예: "1순위 표시 실패 → 같은 요청에서 2순위")를 적용하고 화면의 순서대로 눌러 본다.

**기대 결과**
- [ ] 설치하지 않은 카테고리 버튼은 꺼져 있고(눌리지 않음) "미설치 · 카테고리 적용 필요 (Window ▸ Frenil ▸ Platform Services)"로 나온다.
- [ ] 실행 기록에 주황색으로 "카테고리 적용 필요: 결제(com.frenil.platform-services.purchase), …"가 나온다.
- [ ] 2번에서 설치한 카테고리는 다시 Play했을 때 버튼이 켜지고 "지원 · Ready · fake"로 나온다.
- [ ] 제목이 "프로필 Windows"(Editor Override 전), "프로필 PlatformServicesTest"(바꾼 뒤)다. 설정 에셋이 없는 프로젝트라면 "(샘플 기본)"이 붙고 샘플 프로필을 쓴다.
- [ ] 계정 카테고리가 있으면 실행 기록에 "초기화 시작 → 로그인 사용자: player-… → 초기화 완료". 없으면 고정 사용자 `sample-player`를 쓴다.
- [ ] 켜진 카테고리 창이 모두 열린다. 한글이 깨지지 않는다.
- [ ] 시나리오의 기대 결과 문구와 실제 결과가 같다.
- [ ] 확인이 끝나면 Editor Override를 비운다(5단계 게임 코드는 4단계 프로필로 돈다).
> 가져온 샘플은 복사본이다. 고쳐도 패키지는 바뀌지 않고, Package Manager에서 다시 Import하면 덮어쓴다.

---

## 덧붙임

### 10. 바꿔 보기 (선택)

| 해 볼 것 | 방법 | 기대 결과 |
|---|---|---|
| 저장이 다시 실행해도 남는다 | 5단계 코드의 `SaveAsync` 줄을 주석 처리하고 Play | 불러오기가 여전히 `{"gems":100}` |
| 서버 없이 붙이면 | `Configure(new Fake…Backend())` 세 줄을 주석 처리 | 로그인, 광고 보상, 결제가 `NotSupported`로 끝난다 |
| 제공사를 빼면 | 프로필에서 업적 `fake`를 지우고 Play | 초기화는 끝나고 업적 줄만 실패 사유가 나온다 |
| 카테고리 하나만 | 다른 새 프로젝트에 공통 + 광고만 설치 | 컴파일 오류 없음 |
| 패키지 갱신 | 저장소에 새 커밋을 푸시한 뒤, Unity를 닫고 `Packages/packages-lock.json`에서 `com.frenil.` 항목을 지우고 다시 연다 | `packages-lock.json`의 `com.frenil.*` 해시가 모두 새 커밋으로 바뀐다 |

### 11. 막힐 때

| 증상 | 원인과 해결 |
|---|---|
| 설치 중 `git` 인증 오류, 저장소를 찾을 수 없음 | 저장소가 비공개다. 0단계 `git ls-remote`가 되는지 본다 |
| manifest를 직접 고친 뒤 Unity가 읽지 못함 | BOM이 붙었다. BOM 없는 UTF-8로 저장한다(메모장 기본은 괜찮다) |
| 설정 창 "카테고리 설치"가 주소를 만들지 못함 | 공통 패키지를 Git 주소로 설치했는지 본다(임베디드, 로컬 폴더는 직접 설치) |
| 5단계 코드에서 `Testing` 네임스페이스가 없다 | `testing` 패키지가 없거나, 해당 카테고리(계정, 광고, 결제)가 설치 전이다 |
| 6단계 로그인, 광고 보상, 결제가 `NotSupported` | 서버 연결(`Configure`)이 초기화보다 늦거나 빠졌다 |
| 테스트 씬 화면이 Missing Script로 보인다 | UISystem이 없어 샘플 코드가 컴파일되지 않았다. **Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 설치** |
| 테스트 씬의 카테고리 버튼이 꺼져 있다 | 그 카테고리 패키지가 없다. **Window ▸ Frenil ▸ Platform Services**에서 설치하면 다시 컴파일되어 켜진다 |
| 패키지를 다시 받았는데 테스트 씬이 없다 | 샘플은 가져오기를 눌러야 들어온다(8단계 1번) |
| 테스트 씬에서 "UIManager가 없습니다" | `Resources/UIBootstrap`이 없다. **Tools ▸ Platform Services ▸ 테스트 씬 UI 부팅 설정 확인** |

### 12. 결과 남기기

- 단계별 체크 결과와 다르게 나온 점
- 설정 창에서 헷갈린 곳, README만으로 막힌 곳
- 화면 캡처 후보: 설정 창 카테고리 목록(체크 여섯 개), 제공사 목록, 콘솔 여덟 줄, `events.jsonl`, Package Manager Samples 탭, 테스트 씬 첫 화면과 시나리오 결과

끝나면 시험 프로젝트 폴더를 지워도 된다. 이 저장소에는 아무것도 바뀌지 않는다.
