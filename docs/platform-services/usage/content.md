# 리소스 (content)

[← 카테고리 사용법](README.md) · 패키지 `com.frenil.platform-services.content` · 서비스 `IContentService` · 제공사 addressables, fake

Addressables 원격 콘텐츠의 시작 패치, 들어갈 때 받는 콘텐츠, 화면 단위 리소스 소유를 다룹니다. 로드한 리소스는 화면마다 묶음(`ContentHandleSet`)이 소유하고 화면이 닫힐 때 한 번에 반환합니다. 제공사는 하나만 씁니다. 빌드와 CCD 업로드는 에디터 도구 `com.frenil.addressables-delivery`가 맡습니다.

## 연결

```csharp
PlatformContent.Configure("patch_boot");                     // 시작할 때 받아야 하는 라벨
PlatformContent.Configure("patch_boot", new MyBadgeGuard()); // 카탈로그 확인 앞뒤에 할 일이 있으면(CCD 배지 등)
```

## 시작 패치

![시작 콘텐츠 패치](diagrams/content-boot.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「시작 콘텐츠 패치」 페이지

## 들어갈 때 받기와 화면 단위 로드

![화면 리소스 수명](diagrams/content-screen.svg)

[draw.io 편집 원본](diagrams/platform-services-usage.drawio) — 「화면 리소스 수명」 페이지

## 사용

```csharp
var content = PlatformContent.Service;

var check = await content.CheckAsync();
if (!check.IsSuccess)
{
    if (check.Error.Kind == ErrorKind.Network && await content.HasCachedAsync()) EnterLobby();
    else ShowError(check.Error);
    return;
}
if (check.Value.HasUpdate)
{
    var downloaded = await content.DownloadAsync(content.BootLabel, p => bar.value = p.Ratio);
    if (!downloaded.IsSuccess) { ShowError(downloaded.Error); return; }
}
EnterLobby();
```

화면 수명에 맞춰 보관하고 반환합니다.

```csharp
private ContentHandleSet _assets;  // 화면이 소유

private async Awaitable OpenAsync()
{
    _assets = PlatformContent.Service.CreateHandleSet("Lobby");
    var assets = _assets;
    var banner = await assets.LoadAsync<Sprite>("ui/banner_winter");
    if (assets.IsDisposed || banner == null) return;
    bannerImage.sprite = banner;
}

private void Close()
{
    bannerImage.sprite = null; // 사용을 끝낸 뒤 반환
    _assets?.Dispose();
    _assets = null;
}
```

- `ContentHandle<T>`를 직접 받으려면 `content.LoadAsync<T>(주소)`를 부르고 다 쓰면 `Release()`합니다. 화면 단위로 묶을 때는 `ContentHandleSet`이 편합니다.
- `ContentCounters`가 지금 소유 중인 리소스 수를 셉니다. 반복 계측에서 누수를 확인할 때 씁니다.
- 개발용 `fake` 제공사는 기본으로 실제 Addressables를 그대로 통과시키고, 테스트 씬 시나리오가 오프라인, 끊김, 늦은 결과를 흉내 냅니다.

로비 데모의 실제 적용: [Lobby Flow 콘텐츠 업데이트](../../lobby-flow/content-update.md) · 테스트 씬 시나리오 9개: [테스트 씬](../test-scene.md#카테고리별-창)
