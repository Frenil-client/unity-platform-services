# Platform Services Test (샘플)

여섯 카테고리의 엣지케이스를 골라 재현하는 테스트 씬이다. 카테고리를 누르면 그 기능의 테스트 창이 열리고, 시나리오 버튼 하나로 fake 제공사, 가짜 서버, 시간 값을 그 상황으로 바꾼다.

## 필요한 것

| 패키지 | 이유 |
|---|---|
| 카테고리 여섯 개 (`auth`, `analytics`, `ads`, `purchase`, `cloudsave`, `achievements`) | 창마다 그 카테고리의 fake 제공사를 직접 다룬다 |
| `com.frenil.uisystem` | 창과 팝업을 여는 UI 스택. Package Manager ▸ Install package from git URL: `https://github.com/Frenil-client/unity-ui-system.git?path=/Assets/UISystem#v0.3.1` |
| Input System (선택) | 있으면 `InputSystemUIInputModule`, 없으면 기본 입력 모듈을 쓴다 |

## 가져오기

1. Package Manager ▸ `Frenil Platform Services - Testing` ▸ **Samples** ▸ `Platform Services Test` ▸ **Import**.
2. 가져온 폴더의 `Scenes/PlatformServicesTest.unity`를 열고 Play.

가져올 때 자동으로 하는 일

- 프로젝트에 UISystem 부팅 설정(`Resources/UIBootstrap`)이 없으면 샘플 폴더 `Resources/UIBootstrap.asset`을 만든다. 이미 UISystem을 쓰는 프로젝트는 자기 부팅 설정을 두고, 그 프리팹 공급원에 `Generated/SampleUIPrefabTable`을 넣는다.

## 프로필

- 프로젝트에 설정 에셋(`Resources/PlatformServicesConfig`)이 없거나 현재 빌드 대상 칸이 비었으면 샘플의 `Profiles/PlatformServicesTest` 프로필을 쓴다. 화면 위에 "(샘플 기본)"이 붙는다.
- 프로젝트 프로필이 있으면 그것을 쓴다. 시나리오는 fake 제공사를 전제로 하고, 일부는 2순위 제공사가 필요하다(광고 `fake-a` > `fake`, 분석 `fake` + `fake-b`). 게임 프로필로는 "fake가 아니라 시나리오를 적용할 수 없습니다"가 나오거나 2순위 시나리오를 쓸 수 없다. 그때는 설정 에셋의 Editor Override에 `PlatformServicesTest` 프로필을 넣는다.

## 들어 있는 것

| 폴더 | 내용 |
|---|---|
| `Scenes` | 테스트 씬 |
| `Runtime` | 화면, 카테고리별 창과 시나리오(광고 20, 결제 18, 계정 15, 분석 12, 저장 11, 업적 8), 샘플 서버 묶음 |
| `Generated` | 창 프리팹, UI 층 설정, 프리팹 표 |
| `Profiles`, `Settings` | 샘플 프로필, 가짜 광고 설정, UI 부팅 설정 원본 |
| `Fonts` | 나눔고딕(WebGL 한글 표시용, SIL OFL 1.1, `OFL.txt`) |
| `Editor` | 부팅 설정 확인(**Tools ▸ Platform Services ▸ 테스트 씬 UI 부팅 설정 확인**) |
