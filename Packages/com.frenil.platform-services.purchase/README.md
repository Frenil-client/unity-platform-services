# Frenil Platform Services - Purchase

결제 카테고리. **뼈대 단계**: 서비스 인터페이스와 어셈블리만 있고, 카테고리 모듈과 제공사는 M1(미지급 대기열, 폴링 정책)과 M2에서 추가한다. 그 전까지 `PlatformServices.Get<IPurchaseService>()`는 카테고리 모듈이 없다는 예외를 던진다.

공통 패키지 `com.frenil.platform-services`가 함께 설치돼 있어야 한다.
