// 이 카테고리 패키지가 있을 때만 컴파일한다(asmdef versionDefines). 없으면 테스트 화면의 버튼이 꺼진다.
#if PS_SAMPLE_HAS_PURCHASE
using System;
using System.Collections.Generic;
using Frenil.PlatformServices;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Purchase.Fake;
using Frenil.PlatformServices.Purchase.WebSim;
using Frenil.PlatformServices.Testing.Purchase;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>결제 엣지케이스 하나. 적용하면 가짜 스토어, 가짜 서버, 사용자 ID가 그 상황이 된다.</summary>
    public sealed class PurchaseEdgeCaseScenario
    {
        public string Code;
        public string Title;
        public string Steps;
        public string Expected;
        public bool ClearPlayerId;
        public Action<FakePurchaseProvider, FakePurchaseBackend> Apply;

        /// <summary>있으면 웹 결제 시나리오다. 결제 제공사를 web-sim으로 바꾸고 결제 페이지 동작(WebPaymentSim)을 정한다.</summary>
        public Action<WebSimPurchaseProvider> Web;
    }

    /// <summary>
    /// 샘플 씬의 결제 엣지케이스 시나리오 (SPEC 6.4, 8장). 모두 모의 실패다. 실결제 없음.
    /// </summary>
    public static class PurchaseEdgeCaseScenarios
    {
        public static readonly IReadOnlyList<PurchaseEdgeCaseScenario> All = new[]
        {
            new PurchaseEdgeCaseScenario
            {
                Code = "기본", Title = "모두 정상",
                Steps = "보석 100개 구매",
                Expected = "서버 지급 확인 → 스토어 구매 확정. 대기 0건",
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "결제", Title = "결제 창을 닫음 (취소)",
                Steps = "보석 100개 구매",
                Expected = "Cancelled, 안내 없음. 서버 지급 요청 없음",
                Apply = (store, _) => store.CancelPurchase = true,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "결제", Title = "스토어 결제 실패",
                Steps = "보석 100개 구매",
                Expected = "Sdk 오류(FAKE_PAY). 결제 안 됨, 대기 0건",
                Apply = (store, _) => store.FailPurchase = true,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "주문", Title = "서버 주문 실패",
                Steps = "보석 100개 구매",
                Expected = "Network 오류. 스토어 결제를 시작하지 않음(결제 수 그대로)",
                Apply = (_, server) => server.FailOrderCount = 1,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "지급", Title = "지급 응답 유실 1회",
                Steps = "보석 100개 구매 → 약 10초 기다림",
                Expected = "재시도에서 '이미 지급됨'. 서버 지급 수는 1만 늘어남, 구매 확정됨",
                Apply = (_, server) => server.LoseResponseCount = 1,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "지급", Title = "서버에 닿지 않음 3회 → 확인 중",
                Steps = "보석 100개 구매 → '확인 중' 팝업에서 다시 시도",
                Expected = "팝업 표시(구매 확정 안 함, 대기 1건). 다시 시도하면 지급·구매 확정, 대기 0건",
                Apply = (_, server) => server.FailBeforeProcessCount = 3,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "지급", Title = "영수증 검증 실패",
                Steps = "보석 100개 구매",
                Expected = "서버 거절 INVALID_RECEIPT. 지급·구매 확정 안 함(스토어 미확정 1건 남음)",
                Apply = (_, server) => server.RejectReceipts = true,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "종료", Title = "결제 직후 앱 종료",
                Steps = "보석 100개 구매(결과 안 옴) → '앱 재시작 흉내'",
                Expected = "재시작 뒤 복구가 스토어 미확정 거래를 찾아 한 번만 지급·구매 확정",
                Apply = (store, _) => store.PaidButNoCallback = true,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "확정", Title = "지급 뒤 구매 확정 실패",
                Steps = "보석 100개 구매 → '앱 재시작 흉내'",
                Expected = "구매는 성공(확정 안 됨, 대기 1건). 재시작 뒤 복구는 지급 요청 없이 구매 확정만",
                Apply = (store, _) => store.FailConfirm = true,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "한정", Title = "한정 상품 남은 수량 1",
                Steps = "스타터 팩 구매 → 스타터 팩 구매",
                Expected = "첫 구매는 지급, 두 번째는 SOLD_OUT. 품절이면 스토어 결제를 시작하지 않음",
                Apply = (_, server) => server.SetStock("starter_pack", 1),
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "입력", Title = "결제 창이 3초 열려 있는 동안 연타",
                Steps = "'같은 상품 2번 연속'",
                Expected = "두 번째 요청 NotReady(in progress). 결제는 한 번",
                Apply = (store, _) => store.PurchaseDelaySeconds = 3f,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "입력", Title = "1초 안에 다시 누름",
                Steps = "보석 100개 구매 → 바로 다시 구매",
                Expected = "두 번째 요청 NotReady(too fast)",
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "설정", Title = "사용자 ID 없음", ClearPlayerId = true,
                Steps = "보석 100개 구매",
                Expected = "NotReady(No player id). 주문·결제 시작 안 함",
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "웹", Title = "웹 결제: 3초 뒤 결제하고 탭으로 돌아옴",
                Steps = "보석 100개 구매 → 약 3초 기다림",
                Expected = "돌아온 즉시 조회해 지급·구매 확정. 조회 2번(2초 정기, 3초 복귀)",
                Web = _ => { },
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "웹", Title = "웹 결제: 결제하고 탭을 열어 둔 채 돌아오지 않음",
                Steps = "보석 100개 구매 → 약 5초 기다림",
                Expected = "게임은 결과를 받지 못하지만 폴링(2초, 5초)으로 찾아 지급",
                Web = _ => WebPaymentSim.ReturnAfterPay = false,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "웹", Title = "웹 결제: 결제하지 않고 페이지를 닫음",
                Steps = "보석 100개 구매 → 약 2초 기다림",
                Expected = "돌아온 즉시 조회해 Cancelled. 안내 없음, 서버 지급 요청 없음",
                Web = _ => WebPaymentSim.CloseAfterSeconds = 2f,
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "웹", Title = "웹 결제: 20초 뒤 결제(돌아오지 않음)",
                Steps = "보석 100개 구매 → 약 26초 기다림",
                Expected = "조회 간격이 2→3→4.5→6.75→10초로 늘어나고, 다섯 번째 조회(약 26초)에서 찾아 지급",
                Web = _ =>
                {
                    WebPaymentSim.PayAfterSeconds = 20f;
                    WebPaymentSim.ReturnAfterPay = false;
                },
            },
            new PurchaseEdgeCaseScenario
            {
                Code = "웹", Title = "웹 결제: 최대 대기 초과 (흉내는 10초로 줄임)",
                Steps = "보석 100개 구매 → 10초 뒤 '확인 중' 팝업에서 나중에 → 15초 지나서 '앱 재시작 흉내'",
                Expected = "10초에 Pending(WEB_TIMEOUT), 대기 해제. 15초에 결제됨 → 재시작 뒤 자동 복구가 찾아 한 번만 지급",
                Web = provider =>
                {
                    provider.Policy = new PollingPolicy(maxWaitSeconds: 10);
                    WebPaymentSim.PayAfterSeconds = 15f;
                    WebPaymentSim.ReturnAfterPay = false;
                },
            },
        };

        /// <summary>
        /// 시나리오를 적용한다. 서비스를 다시 만들고 초기화 전에 가짜 스토어를 설정한다.
        /// 가짜 서버의 지급 기록과 가짜 스토어의 미확정 거래는 지우지 않는다(서버와 스토어는 살아 있다).
        /// </summary>
        public static async Awaitable<string> ApplyAsync(PurchaseEdgeCaseScenario scenario)
        {
            var server = SampleBackend.Purchases;
            server.ResetScenario();
            server.SetStock("starter_pack", int.MaxValue);
            PlatformPurchase.Configure(server);

            if (scenario.Web != null) return await ApplyWebAsync(scenario);

            // Build가 결제 fake를 새로 만들었을 때만 그 인스턴스를 쓴다. 프로필에 fake가 없으면 Latest는 이전 인스턴스 그대로다.
            var before = FakePurchaseProvider.Latest;
            PlatformServices.Build();
            var store = FakePurchaseProvider.Latest;
            if (store == null || ReferenceEquals(store, before))
            {
                await PlatformServices.InitializeAsync();
                SampleBackend.ApplyPlayerId(scenario.ClearPlayerId);
                return "<color=#ffb74d>결제 제공사가 fake가 아니라 시나리오를 적용할 수 없습니다.</color> 설정 창에서 결제에 fake를 적용하세요.";
            }

            store.ResetScenario();
            scenario.Apply?.Invoke(store, server);

            var init = await PlatformServices.InitializeAsync();
            // 계정 서비스가 초기화 때 로그인 결과로 사용자 ID를 채운다. 그 뒤에 시나리오의 사용자 ID 설정을 적용한다.
            SampleBackend.ApplyPlayerId(scenario.ClearPlayerId);
            return init.IsSuccess ? string.Empty : $"초기화: {init.Error}";
        }

        /// <summary>
        /// 웹 결제 시나리오. 지금 프로필을 복사해 결제만 web-sim으로 바꾼 프로필로 서비스를 다시 만든다(원본 프로필은 그대로).
        /// 다른 시나리오를 고르면 원래 프로필로 돌아간다.
        /// </summary>
        private static async Awaitable<string> ApplyWebAsync(PurchaseEdgeCaseScenario scenario)
        {
            PlatformServices.Build(WebProfile());
            var provider = WebSimPurchaseProvider.Latest;
            WebPaymentSim.ResetScenario();
            scenario.Web(provider);

            var init = await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId(scenario.ClearPlayerId);
            return init.IsSuccess ? "결제 제공사를 <b>web-sim</b>으로 바꿨습니다." : $"초기화: {init.Error}";
        }

        private static PlatformServicesProfile s_webProfile;

        private static PlatformServicesProfile WebProfile()
        {
            if (s_webProfile != null) return s_webProfile;
            var source = PlatformServicesConfig.LoadActiveProfile();
            s_webProfile = source != null ? UnityEngine.Object.Instantiate(source) : ScriptableObject.CreateInstance<PlatformServicesProfile>();
            s_webProfile.name = "WebSim (테스트 씬)";
            s_webProfile.hideFlags = HideFlags.DontSave;
            s_webProfile.SetProviders(PurchaseCategory.Id, new[] { new ProviderEntry(WebSimPurchaseProvider.Id) });
            return s_webProfile;
        }

        /// <summary>
        /// 앱 재시작 흉내. 서비스를 다시 만들어 디스크 대기열을 다시 읽고, 복구로 스토어 미확정 거래까지 합쳐 처리한다.
        /// 가짜 서버와 가짜 스토어는 그대로 둔다. 시나리오의 실패 설정은 끈다(새로 켜진 앱).
        /// </summary>
        public static async Awaitable<int> SimulateRestartAsync(Action<IPurchaseService> beforeRecover)
        {
            SampleBackend.Purchases.ResetScenario();
            PlatformPurchase.Configure(SampleBackend.Purchases);
            // 지금 쓰는 프로필(웹 결제 흉내로 바꾼 것 포함) 그대로 다시 만든다.
            PlatformServices.Build(PlatformServices.ActiveProfile);
            FakePurchaseProvider.Latest?.ResetScenario();

            // 복구는 초기화(로그인) 안에서 서비스가 스스로 시작한다. 알림을 초기화 전에 건다.
            var service = PlatformPurchase.Service;
            var granted = 0;
            service.Granted += _ => granted++;
            beforeRecover?.Invoke(service);
            SampleLog.Info($"앱 재시작 흉내: 스토어 미확정 {FakeStore.Unconfirmed.Count}건, 웹 결제 미확정 {WebPaymentSim.PaidUnconfirmedCount}건");

            await PlatformServices.InitializeAsync();
            SampleBackend.ApplyPlayerId();
            // 자동 복구가 아직 돌고 있으면 끝날 때까지 기다리고, 끝났으면 남은 것만 한 번 더 확인한다.
            await service.RecoverAsync();
            return granted;
        }
    }
}
#endif
