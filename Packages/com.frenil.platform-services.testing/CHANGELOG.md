# Changelog

## [0.1.0] - 미출시

### 추가
- `FakeAdRewardBackend`: 광고 보상 가짜 서버 (멱등 지급, 처리 전 실패, 응답 유실, 지연, 한도, 거절 주입)
- `FakePurchaseBackend`: 결제 가짜 서버 (주문 수량 확보, 거래 ID 멱등 지급, 영수증 검증 흉내, 주문·지급 실패, 응답 유실, 지연 주입)
- `FakeAuthBackend`: 로그인 검증 가짜 서버 (제공사 사용자 → 게임 사용자 ID, 토큰 위조·만료 검사, 정지 계정, 오프라인, 처리 전 실패, 응답 유실, 지연 주입)
- 샘플 `Platform Services Test`(Package Manager ▸ Samples ▸ Import): 여섯 카테고리 엣지케이스 테스트 씬. 샘플 프로필(fake 제공사), UISystem 부팅 설정이 없을 때 자동 생성, WebGL 한글 글꼴(나눔고딕, OFL)

### 게임팀이 할 일
- 없음 (첫 버전)
