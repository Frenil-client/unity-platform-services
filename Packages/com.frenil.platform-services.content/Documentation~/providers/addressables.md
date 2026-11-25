# Addressables 제공사 (`addressables`)

## 1. 무엇을 하나

원격 카탈로그 확인과 갱신, 라벨 다운로드, 리소스 로드를 Addressables로 한다. 리소스 카테고리의 실제 제공사다.

## 2. SDK 설치

Package Manager ▸ Unity Registry ▸ **Addressables** 2.8.1 이상. UPM 패키지라 심볼(`PS_SDK_ADDRESSABLES`)은 자동으로 잡힌다. 설정 창(Window ▸ Frenil ▸ Platform Services ▸ 리소스)의 **SDK 설치**로도 설치한다.

## 3. 프로필 연결

설정 창 ▸ 리소스 ▸ `addressables` **적용**. 설정 에셋은 없다.

## 4. 그룹과 라벨

- 시작할 때 받아야 하는 원격 그룹에 라벨을 하나 붙이고 그 이름을 `PlatformContent.Configure("boot")`에 넣는다.
- 들어갈 때 받는 콘텐츠(챕터 등)는 라벨을 따로 둔다. 게임은 `GetDownloadSizeAsync(label)`로 받을 것이 있는지 보고 `DownloadAsync(label)`로 받는다.
- 원격 그룹은 Remote 빌드/로드 경로를 쓰고, 카탈로그 업데이트(Build Remote Catalog)를 켠다.

## 5. 빌드와 업로드

`com.frenil.addressables-delivery`의 빌드 창(전체 빌드, 콘텐츠 업데이트 빌드), CCD 업로드, 로컬 콘텐츠 서버를 쓴다. 원격 주소에 CCD 배지를 쓰면 `IContentCatalogGuard`로 확인 앞뒤를 감싼다(배지는 카탈로그 확인 때만 바꾸고 실패하면 되돌린다).

## 6. 동작 확인

1. 로컬 콘텐츠 서버를 켜고 원격 빌드를 올린다.
2. 앱을 처음 실행 → `CheckAsync`가 시작 라벨 크기를 돌려주고 `DownloadAsync`가 받는다.
3. 다시 실행 → 받을 것 0.
4. 서버를 끄고 실행 → `CheckAsync`가 Network, `HasCachedAsync`가 true.

## 7. 알려진 것

- 지금 로드돼 있는 번들은 `ClearCache`로 지워지지 않는다. 쓰는 화면을 모두 닫고 부른다.
- Addressables 작업은 중간에 멈출 수 없어 끝날 때까지 기다린다.