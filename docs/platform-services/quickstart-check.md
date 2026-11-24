# 빈 프로젝트에 붙여 보기 (직접 확인 시나리오)

새 Unity 프로젝트에 플랫폼 서비스 여섯 카테고리를 처음부터 붙여 보는 순서다. 단계마다 **기대 결과**가 있고, 다르면 그 단계에서 멈추고 콘솔 로그를 남긴다.

- 걸리는 시간: 30분 안팎(패키지 받는 시간 포함)
- 필요한 것: Unity 6000.3.9f1, Git. 외부 계정과 SDK는 필요 없다.
- 앞서 같은 과정을 자동으로 돌린 결과는 [readme-material.md](readme-material.md) 3절에 있다. 이번에는 **설정 창으로 카테고리를 설치하고 제공사를 고르는 길**도 함께 확인한다. 자동 검증 때는 이 부분을 손으로 쓴 manifest와 에셋으로 대신했다.

---

## 0. 준비

1. Unity Hub에서 **New project ▸ Universal 3D**(또는 빈 템플릿)로 새 프로젝트를 만든다. 위치는 이 저장소 **밖**이다(예: `E:\Git\Potpolio_Repos\ps-try`).
2. 저장소가 비공개라 Unity가 쓰는 Git이 GitHub 계정으로 접근할 수 있어야 한다. 터미널에서 아래가 해시 한 줄을 돌려주면 된다.

```powershell
git ls-remote https://github.com/Frenil-client/unity-platform-services.git main
```

> 원격 `main`에 올라간 커밋만 설치된다. 커밋하지 않았거나 푸시하지 않은 변경은 들어가지 않는다.

## 1. 공통 패키지만 설치 (Package Manager, Git URL)

1. **Window ▸ Package Management ▸ Package Manager**를 연다.
2. 왼쪽 위 **+ ▸ Install package from git URL...**을 누르고 아래 주소를 넣은 뒤 **Install**을 누른다.

```
https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services#main
```

3. 같은 방법으로 가짜 서버 패키지를 설치한다.

```
https://github.com/Frenil-client/unity-platform-services.git?path=Packages/com.frenil.platform-services.testing#main
```

주소 읽는 법

| 부분 | 뜻 |
|---|---|
| `https://github.com/…/unity-platform-services.git` | 원격 저장소 |
| `?path=Packages/…` | 저장소 안 패키지 폴더. 한 저장소에 패키지가 여럿이라 필요하다 |
| `#main` | 받을 브랜치(또는 커밋 해시, 태그). 태그 `v0.1.0`을 만든 뒤에는 `#v0.1.0` |

> Package Manager는 `#main`을 설치 시점 커밋으로 고정해 `packages-lock.json`에 적는다. 나중에 푸시한 변경을 받으려면 패키지 화면에서 **Update**를 누른다.

> `?path=`가 `#`보다 앞에 와야 한다. Package Manager는 설치한 주소를 `Packages/manifest.json`에 그대로 적는다. manifest에 직접 적어도 결과는 같다(이때 BOM 없이 저장한다).

**기대 결과**
- [ ] Package Manager ▸ In Project에 `Platform Services`와 `Platform Services Testing`이 보인다.
- [ ] 콘솔에 빨간 오류가 없다. `testing`은 카테고리가 아직 없어 자기 어셈블리 대부분이 꺼진 상태다(정상).

## 2. 설정 창에서 카테고리 설치

**Window ▸ Frenil ▸ Platform Services**를 연다.

1. 첫 화면 "카테고리" 목록에서 체크가 꺼진 카테고리를 누른다. "카테고리 설치" 창에 설치 주소가 보인다.
2. 주소가 1단계 주소에서 `path=`만 바뀐 형태인지 본다(같은 저장소, 같은 커밋). **설치**를 누른다.
3. 계정, 분석, 광고, 결제, 저장, 업적 여섯 개를 모두 같은 방법으로 설치한다.

**기대 결과**
- [ ] 여섯 카테고리 모두 체크가 켜진다.
- [ ] `manifest.json`에 여섯 줄이 같은 `#<커밋>`으로 추가돼 있다.
- [ ] 콘솔에 오류가 없다. SDK가 없는 제공사(AdMob, Steam, Firebase 등)는 조용히 컴파일에서 빠진다.

## 3. 설정 에셋과 프로필 만들기

같은 창의 "현재 빌드 대상" 절에서 진행한다.

1. **설정 에셋 만들기**를 누른다. `Assets/PlatformServices/Resources/PlatformServicesConfig.asset`이 생긴다.
2. 현재 빌드 대상(Windows) 프로필 옆 **만들기**를 누른다. `Assets/PlatformServices/Profiles/Windows.asset`이 생기고 설정 에셋의 Windows 칸에 연결된다.

**기대 결과**
- [ ] 두 에셋이 위 경로에 생기고, 창의 "Windows 프로필" 칸이 채워진다.

## 4. 제공사 고르기

창에서 카테고리를 누르면 제공사 목록이 나온다. 아래처럼 **적용**한다.

| 카테고리 | 적용할 제공사 | 창에서 고를 수 있나 |
|---|---|---|
| 계정 | `fake` | 예 |
| 분석 | `local-log` | 예 |
| 결제 | `fake` | 예 |
| 저장 | `local-file` | 예 |
| 업적 | `fake` | 예 |
| 광고 | `fake` | **아니오.** 광고 목록에는 AdMob과 Yandex만 있다 |

광고는 `Windows.asset`을 선택해 인스펙터에서 직접 넣는다. `categories`에 항목을 하나 추가하고 `categoryId`를 `ads`, `providers`에 `providerId`를 `fake`로 적는다. 설정(`settings`)은 비워 둔다.

**기대 결과**
- [ ] 창에서 적용한 제공사 옆에 적용 표시가 나오고, 다시 누르면 "적용 해제"로 바뀐다.
- [ ] `Windows.asset` 인스펙터에 카테고리 여섯 개가 보인다.
- [ ] 광고만 손으로 적어야 하는 것이 불편한지 메모한다(README 반영 후보).

## 5. 게임 코드 붙이기

1. `Assets/Game/QuickstartGame.cs`를 만든다. 내용은 자동 검증 때 쓴 `E:\Git\Potpolio_Repos\platform-services-quickstart\Assets\Game\QuickstartGame.cs`를 그대로 복사하거나, 각 패키지 README의 "사용" 절을 보고 직접 쓴다.
2. asmdef는 만들지 않아도 된다. 패키지 어셈블리가 모두 자동 참조라 `Assembly-CSharp`에서 바로 보인다.
   - asmdef를 만들고 싶으면 참조 17개가 필요하다(카테고리마다 `*.Core`와 본 어셈블리, 공통 둘, `Testing.Auth`, `Testing.Ads`, `Testing.Purchase`).
3. 씬에 빈 GameObject를 만들고 `QuickstartGame`을 붙인다.

**기대 결과**
- [ ] 컴파일 오류가 없다.

> README만 보고 직접 쓸 때 막히는 곳이 있으면 그 줄을 적어 둔다. 그게 README에서 고칠 곳이다.

## 6. 실행

Play를 누르고 콘솔을 `[Quickstart]`로 거른다.

**기대 결과** (순서대로 여덟 줄)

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

- [ ] 여덟 줄이 모두 나온다. 프로필 이름은 3단계에서 만든 이름(`Windows`)이다.
- [ ] 노란 경고가 없다.

## 7. 파일로 남은 것 확인

에디터의 `persistentDataPath`는 `%USERPROFILE%\AppData\LocalLow\<회사 이름>\<프로젝트 이름>`이다(Project Settings ▸ Player에서 회사 이름 확인, 기본 `DefaultCompany`).

```powershell
Get-Content "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\ps-try\PlatformServices\analytics\events.jsonl"
```

```powershell
Get-ChildItem "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\ps-try\PlatformServices\cloudsave" -Recurse
```

**기대 결과**
- [ ] `events.jsonl`에 `login`, `ad_reward_granted`, `purchase_completed`, `achievement_unlocked`, `stage_cleared`가 한 줄씩 있다. `stage_cleared` 말고는 게임 코드가 보내지 않은 이벤트다.
- [ ] `cloudsave\<사용자 ID>\main.sav`가 있다.

## 8. 테스트 씬 샘플 가져오기

testing 패키지에 엣지케이스 테스트 씬(`PlatformServicesTest`)이 샘플로 들어 있다.

1. Package Manager ▸ **+ ▸ Install package from git URL...**로 UISystem을 설치한다. 테스트 씬의 창과 팝업이 이 패키지로 열린다.

```
https://github.com/Frenil-client/unity-ui-system.git?path=/Assets/UISystem#v0.3.1
```

2. Package Manager에서 `Frenil Platform Services - Testing`을 고르고 **Samples** 탭 ▸ `Platform Services Test` ▸ **Import**.
3. `Assets/Samples/Frenil Platform Services - Testing/0.1.0/Platform Services Test/Scenes/PlatformServicesTest.unity`를 열고 Play.

**기대 결과**
- [ ] 가져온 직후 콘솔에 `[PlatformServicesTest] UISystem 부팅 설정이 없어 …/Resources/UIBootstrap.asset을 만들었습니다.`가 한 번 나온다.
- [ ] 화면 제목이 "프로필 Windows"(3단계에서 만든 프로필)다. 프로필이 없는 프로젝트면 "프로필 PlatformServicesTest (샘플 기본)"이 나온다.
- [ ] 카테고리 여섯 개를 차례로 누르면 각 테스트 창이 열린다.
- [ ] 4단계 프로필은 광고 제공사가 `fake` 하나뿐이라, 광고 창에서 2순위가 필요한 시나리오(1순위 초기화 실패 등)는 쓸 수 없다. 모두 해 보려면 `Assets/PlatformServices/Resources/PlatformServicesConfig`의 **Editor Override**에 샘플의 `Profiles/PlatformServicesTest`를 넣고 다시 Play한다.

> 이 저장소의 원본은 `Packages/com.frenil.platform-services.testing/Samples~/PlatformServicesTest`다. 가져오기는 원본을 복사할 뿐이라 가져온 사본을 고쳐도 패키지는 바뀌지 않는다.
## 9. 바꿔 보기 (선택)

| 해 볼 것 | 방법 | 기대 결과 |
|---|---|---|
| 저장이 다시 실행해도 남는다 | 코드의 `SaveAsync` 줄을 주석 처리하고 Play | 불러오기가 여전히 `{"gems":100}` |
| 제공사를 빼면 건너뛴다 | 프로필의 업적 `fake`를 지우고 Play | 초기화는 끝나고, 업적 줄이 실패 사유(`NotSupported` 등)로 나온다 |
| 서버 없이 붙이면 | `Configure(new Fake…Backend())` 세 줄을 주석 처리 | 로그인, 광고 보상, 결제가 `NotSupported`로 끝난다(README에 "개발 중에는 testing을 함께"를 적을 근거) |
| 카테고리 하나만 쓴다 | 새 프로젝트에 공통 + 광고만 설치 | 컴파일 오류 없음(`ci/package-combos.ps1`이 자동으로 하는 것과 같다) |

## 10. 결과 남기기

- 각 단계 체크 결과와 다르게 나온 점
- 설정 창에서 헷갈린 곳, README만으로 막힌 곳
- 화면 캡처 후보: 설정 창 카테고리 목록(체크 여섯 개), 제공사 목록, 콘솔 여덟 줄, `events.jsonl`, Package Manager Samples 탭, 테스트 씬 첫 화면

끝나면 시험 프로젝트 폴더는 지워도 된다. 이 저장소에는 아무것도 바뀌지 않는다.
