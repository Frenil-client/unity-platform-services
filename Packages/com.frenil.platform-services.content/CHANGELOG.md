# Changelog

## [0.1.0] - 미출시

### 추가
- `IContentService`: 원격 카탈로그 확인과 갱신(`CheckAsync`), 받아 둔 리소스로 시작 확인(`HasCachedAsync`), 라벨 크기와 다운로드(이어 받기), 캐시 지우기, 리소스 로드(`ContentHandle<T>`)와 화면 단위 묶음(`ContentHandleSet`), 다운로드 완료 알림
- `PlatformContent.Configure`(시작 라벨, 카탈로그 확인 앞뒤 처리 `IContentCatalogGuard`)
- `ContentCounters`: 보유 리소스, 인스턴스, 늦은 결과 반환 수
- `ByteFormat`(Core): 다운로드 크기와 진행 표시
- 공통 이벤트 `content_downloaded`
- 제공사 `addressables`(`AddressablesContentProvider`, Addressables가 있을 때만), `fake`(`FakeContentProvider`, `FakeContent` 시나리오: 실제 통과, 최신, 업데이트 있음, 오프라인 두 가지, 다운로드 끊김, 로드 실패와 지연)
- 설정 창 리소스 제공사 목록
- `com.frenil.addressables-delivery`의 실행 코드(패치 서비스, 모의 패치, 핸들 묶음, 리소스 카운터, 용량 표시)를 이 카테고리로 옮겼다

### 게임팀이 할 일
- 없음 (첫 버전)