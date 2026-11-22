# AdMob (`admob`)

> 상태: 틀만 있음. 각 절은 직접 따라 해 성공한 뒤 "검증함(날짜, SDK 버전)"으로 바꾼다.

## 지원 범위
`[미검증]` Android, 보상형. 검증한 SDK 버전과 Unity 버전.

## 설치
`[미검증]` OpenUPM 우선(`com.google.ads.mobile`), 안 되면 .unitypackage. 그대로 붙여 넣을 manifest 줄.

## 계정과 키
`[미검증]` 계정 없이 Google 공개 테스트 앱 ID와 테스트 광고 단위 ID.

## 프로젝트 설정
`[미검증]` Android manifest의 앱 ID 메타데이터, External Dependency Manager 설정.

## 활성화
- UPM으로 설치했으면 `PS_SDK_ADMOB` 심볼이 자동으로 잡힌다.
- `.unitypackage`로 `Assets/`에 설치했으면 Scripting Define Symbols에 `PS_SDK_ADMOB`을 넣는다.
- 프로필의 광고 제공사 목록에 `admob`을 넣는다.

## 동작 확인
`[미검증]` 테스트 광고 표시까지의 단계와 기대 로그.

## 함께 쓸 때
`[미검증]`

## 문제 해결
`[미검증]`

## 제거
`[미검증]` 지울 패키지, 심볼, 설정.
