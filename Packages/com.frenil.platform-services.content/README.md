# Frenil Platform Services - Content

리소스 카테고리. 원격 카탈로그 확인, 라벨 단위 다운로드, 리소스 로드와 반환을 다른 카테고리처럼 서비스 하나(`IContentService`)로 쓴다. 공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.

> 진행 상태: 서비스, Addressables 제공사, fake 제공사(패치 시나리오 흉내), EditMode 테스트, 테스트 씬 리소스 창, 로비 게임 연결(시작 패치, 챕터 다운로드, 미리보기 로드).

## 제공사

| ID | SDK | 플랫폼 | 상태 |
|---|---|---|---|
| `addressables` | Addressables (`com.unity.addressables`) | 전체 | 구현. 원격 카탈로그 확인과 갱신, 라벨 다운로드(이어 받기), 로드. [매뉴얼](Documentation~/providers/addressables.md) |
| `fake` | 없음(있으면 Addressables를 그대로 씀) | 전체 | 기본은 실제 Addressables 통과. 시나리오: 최신, 업데이트 있음, 오프라인(받아 둠), 오프라인(첫 실행), 다운로드 끊김, 로드 실패와 지연 |

리소스 시스템은 하나만 쓰므로 단일 제공사다.

## 흐름

```
시작 패치 (로그인보다 먼저 해도 된다)
 1. CheckAsync()             원격 카탈로그 확인과 갱신 → 시작 라벨의 남은 크기
    실패(Network)             HasCachedAsync()가 true면 받아 둔 리소스로 시작, 아니면 재시도 안내
 2. DownloadAsync(label)     받은 만큼 진행률. 끊기면 Network, 다시 부르면 받은 부분부터
 3. 끝                        Downloaded 알림과 공통 이벤트 content_downloaded

화면 리소스
 CreateHandleSet(owner)      화면 하나의 리소스 묶음. Dispose 한 번으로 모두 반환
 LoadAsync<T>(address)       핸들 하나. Release 한 곳에서만 반환
 ContentCounters             보유 리소스, 인스턴스, 늦게 도착해 반환한 결과 수(반복 뒤 시작 값으로 돌아오는지 본다)
```

- 다른 카테고리와 달리 `PlatformServices.InitializeAsync` 전에 불러도 된다. 첫 호출이 이 서비스만 먼저 초기화한다. 초기화 단계도 계정보다 앞(`Vendors`)이다.
- 원격 주소 일부를 확인 때만 바꾸는 경우(예: CCD 배지)는 `IContentCatalogGuard`로 확인 앞뒤를 감싼다. 실패하면 받아 둔 카탈로그에 맞게 되돌린다.
- fake가 흉내 낸 실패는 `SdkCode == ContentErrors.Simulated`라 실제 장애와 구분해 기록할 수 있다.

## 사용

게임 asmdef는 `Frenil.PlatformServices.Core`, `Frenil.PlatformServices`, `Frenil.PlatformServices.Content.Core`, `Frenil.PlatformServices.Content`를 참조한다.

```csharp
PlatformContent.Configure("boot");                      // 시작할 때 받아야 하는 라벨

var check = await PlatformContent.Service.CheckAsync();
if (!check.IsSuccess)
{
    if (!await PlatformContent.Service.HasCachedAsync()) { /* 재시도 안내 */ }
}
else if (check.Value.HasUpdate)
{
    await PlatformContent.Service.DownloadAsync("boot", p => bar.value = p.Ratio);
}

using var assets = PlatformContent.Service.CreateHandleSet("Lobby");
var icon = await assets.LoadAsync<Sprite>("icons/chapter-1");   // 화면이 닫히면 Dispose
```

용량 표시는 `ByteFormat.Format(bytes)`, `ByteFormat.FormatProgress(done, total)`(전체 크기의 단위로 맞춤).

분석 스키마에 `AddPlatformEvents()`를 넣었으면 다운로드 완료가 `content_downloaded`(`label`, `provider`, `bytes`)로 따로 코드 없이 기록된다.

## 빌드와 배포

번들 빌드, CCD 업로드, 로컬 콘텐츠 서버, CI 템플릿은 `com.frenil.addressables-delivery`(에디터 도구)가 맡는다. 이 카테고리는 실행 중 확인, 다운로드, 로드만 한다.