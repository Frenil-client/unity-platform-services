# Platform Services Test (샘플)

일곱 카테고리의 엣지케이스를 골라 재현하는 테스트 씬이다. 카테고리를 누르면 그 기능의 테스트 창이 열리고, 시나리오 버튼 하나로 fake 제공사, 가짜 서버, 시간 값을 그 상황으로 바꾼다.

## 필요한 것

| 패키지 | 이유 |
|---|---|
| 카테고리 패키지 (`auth`, `analytics`, `ads`, `purchase`, `cloudsave`, `achievements`, `content`) | 설치된 카테고리의 창만 켜진다. 창마다 그 카테고리의 fake 제공사를 직접 다룬다 |
| `com.frenil.uisystem` (필수) | 창과 팝업을 여는 UI 스택. 없으면 샘플 코드를 컴파일하지 않는다. Package Manager ▸ Install package from git URL: `https://github.com/Frenil-client/unity-ui-system.git?path=/Assets/UISystem#v0.3.1` |
| Input System (선택) | 있으면 `InputSystemUIInputModule`, 없으면 기본 입력 모듈을 쓴다 |

## 가져오기

1. Package Manager ▸ `Frenil Platform Services - Testing` ▸ **Samples** ▸ `Platform Services Test` ▸ **Import**.
2. 가져온 폴더의 `Scenes/PlatformServicesTest.unity`를 열고 Play.

가져올 때 자동으로 하는 일

- 카테고리는 설치된 것만 컴파일한다(asmdef `versionDefines`의 `PS_SAMPLE_HAS_*`). 없는 카테고리는 테스트 화면에서 버튼이 꺼지고 "미설치 · 카테고리 적용 필요"로 나오며, 실행 기록에 적용할 패키지 이름을 알린다. 나중에 카테고리를 설치하면 다시 컴파일되어 버튼이 켜진다.
- UISystem이 없으면 샘플 코드를 컴파일하지 않고(컴파일 오류 없음) 콘솔에 알린다. 그동안 씬의 화면 컴포넌트는 Missing Script로 보인다.
- **Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 설치**가 빠진 UISystem과 카테고리를 한꺼번에 설치한다(카테고리는 testing 패키지와 같은 Git 주소, 같은 리비전).
- 프로젝트에 UISystem 부팅 설정(`Resources/UIBootstrap`)이 없으면 샘플 폴더 `Resources/UIBootstrap.asset`을 만든다. 이미 UISystem을 쓰는 프로젝트는 자기 부팅 설정을 두고, 그 프리팹 공급원에 `Generated/SampleUIPrefabTable`을 넣는다.

## 프로필

- 프로젝트에 설정 에셋(`Resources/PlatformServicesConfig`)이 없거나 현재 빌드 대상 칸이 비었으면 샘플의 `Profiles/PlatformServicesTest` 프로필을 쓴다. 화면 위에 "(샘플 기본)"이 붙는다.
- 프로젝트 프로필이 있으면 그것을 쓴다. 시나리오는 fake 제공사를 전제로 하고, 일부는 2순위 제공사가 필요하다(광고 `fake-a` > `fake`, 분석 `fake` + `fake-b`). 게임 프로필로는 "fake가 아니라 시나리오를 적용할 수 없습니다"가 나오거나 2순위 시나리오를 쓸 수 없다. 그때는 설정 에셋의 Editor Override에 `PlatformServicesTest` 프로필을 넣는다.

## 들어 있는 것

| 폴더 | 내용 |
|---|---|
| `Scenes` | 테스트 씬 |
| `Runtime` | 화면, 카테고리별 창과 시나리오(광고 20, 결제 18, 계정 15, 분석 12, 저장 11, 업적 8, 리소스 9), 샘플 서버 묶음 |
| `Generated` | 창 프리팹, UI 층 설정, 프리팹 표 |
| `Profiles`, `Settings` | 샘플 프로필, 가짜 광고 설정, UI 부팅 설정 원본 |
| `Fonts` | 나눔고딕(WebGL 한글 표시용, SIL OFL 1.1, `OFL.txt`) |
| `Editor` | 부팅 설정 확인(**Tools ▸ Platform Services ▸ 테스트 씬 UI 부팅 설정 확인**). UISystem이 있을 때만 컴파일 |
| `Requirements` | 필요 패키지 확인과 설치(**Tools ▸ Platform Services ▸ 테스트 씬 필요 패키지 확인 / 설치**). 아무것도 참조하지 않아 항상 컴파일 |
