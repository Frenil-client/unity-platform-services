# 사용법 차트 편집

`platform-services-usage.drawio`에 11개 차트를 페이지별로 보관합니다. SVG는 각 문서에서 표시하는 이미지입니다.

1. [draw.io](https://app.diagrams.net/)에서 **기기(Device)** 저장을 선택하고 **File → Open From → Device**로 원본을 엽니다. 데스크톱 앱에서도 같은 파일을 열 수 있습니다.
2. 아래쪽 페이지 탭에서 수정할 차트를 선택합니다. 모든 상자, 글자, 연결선은 개별 편집 가능한 기본 도형입니다.
3. 수정한 원본을 저장한 뒤 **File → Export as → SVG**로 현재 페이지를 내보냅니다. 페이지 전체를 포함하고 흰 배경을 유지합니다. 이미지로 편집 원본까지 보관하려면 내보내기의 다이어그램 데이터 포함 옵션도 켭니다.
4. 아래 대응 파일을 교체하고 원본과 SVG를 함께 커밋합니다. Markdown에는 자동으로 새 이미지가 표시됩니다.

| draw.io 페이지 | SVG |
|---|---|
| 공통 초기화 | initialization.svg |
| 공통 이벤트와 분석 | events.svg |
| 계정 사용 | auth.svg |
| 보상형 광고 사용 | ads.svg |
| 결제 사용 | purchase.svg |
| 웹 결제 대기 | web-purchase.svg |
| 분석 사용 | analytics.svg |
| 저장 사용 | cloudsave.svg |
| 업적 사용 | achievements.svg |
| 시작 콘텐츠 패치 | content-boot.svg |
| 화면 리소스 수명 | content-screen.svg |

청록색은 게임 코드의 호출과 처리, 회색은 자동 처리 또는 종료 경로입니다. 정상 흐름은 왼쪽에서 아래로, 예외와 별도 경로는 오른쪽에 둡니다. 도형 위치는 수동으로 정해져 있습니다. 자동 배치를 적용하면 연결선과 분기 라벨도 다시 확인하세요.

차트는 권장 적용 순서입니다. ShowError, RefreshWalletFromServerAsync 등 예제의 게임 함수는 외부 프로젝트에서 구현합니다. 기존 함수만으로 직접 화면 필드를 공유하는 예제에서는 화면 중복 열기를 막아야 합니다.
