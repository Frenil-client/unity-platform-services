using System;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Purchase.WebSim;
using Frenil.PlatformServices.Testing.Purchase;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Tests
{
    /// <summary>
    /// 웹 결제 흉내 (SPEC 6.4 WebGL 흐름, 8장 웹 결제 항목). 게임은 결제 페이지의 결과를 받지 못하고 폴링으로만 안다.
    /// 기다림이 시계를 앞으로 돌리는 지연이라, 120초 대기도 바로 끝난다.
    /// </summary>
    public sealed class WebSimPurchaseTests
    {
        private DateTime _start;
        private DateTime _now;
        private FakePurchaseBackend _server;
        private MemoryPendingPurchaseStore _disk;

        [SetUp]
        public void SetUp()
        {
            WebPaymentSim.Reset();
            _start = _now = new DateTime(2026, 11, 24, 0, 0, 0, DateTimeKind.Utc);
            _server = new FakePurchaseBackend { Delay = AwaitableUtil.ImmediateDelay };
            _disk = new MemoryPendingPurchaseStore();
        }

        [TearDown]
        public void TearDown() => WebPaymentSim.Reset();

        private double Elapsed => (_now - _start).TotalSeconds;

        private Awaitable Advance(float seconds)
        {
            _now = _now.AddSeconds(seconds);
            return AwaitableUtil.CompletedVoid();
        }

        private (IPurchaseService service, WebSimPurchaseProvider web) Launch(PollingPolicy policy = null)
        {
            var web = new WebSimPurchaseProvider(new ProviderContext(PurchaseCategory.Id, WebSimPurchaseProvider.Id, null, new PlayerContext()))
            {
                UtcNow = () => _now,
                Delay = Advance,
                Policy = policy ?? PollingPolicy.Default,
            };
            var service = new PurchaseService(web, new PurchaseDependencies
            {
                Backend = () => _server,
                Store = () => _disk,
                PlayerId = () => "p1",
                UtcNow = () => _now,
                Delay = Advance,
                PlayerChanges = () => null,
            });
            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);
            return (service, web);
        }

        private Result<PurchaseResult> Buy(IPurchaseService service)
        {
            _now = _now.AddSeconds(2);
            _start = _now;
            return Run(service.PurchaseAsync("gem_100"));
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "시계를 돌리는 지연이라 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        [Test]
        public void PaidAndReturned_PolledOnReturn_Granted()
        {
            var (service, web) = Launch();

            var result = Buy(service);

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsTrue(result.Value.Confirmed);
            Assert.AreEqual(1, _server.GrantCount);
            Assert.IsTrue(web.LastReturned);
            Assert.AreEqual(2, web.LastPollCount, "2초 정기 조회(아직 결제 전) + 3초 탭 복귀 조회");
            Assert.AreEqual(3, Elapsed, 0.3);
            Assert.AreEqual(0, WebPaymentSim.PaidUnconfirmedCount);
        }

        [Test]
        public void PaidButNeverReturned_FoundByPolling()
        {
            var (service, web) = Launch();
            WebPaymentSim.ReturnAfterPay = false;

            var result = Buy(service);

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsFalse(web.LastReturned, "앱은 결제 페이지의 결과를 받지 못했다");
            Assert.AreEqual(2, web.LastPollCount, "2초, 5초 정기 조회");
            Assert.AreEqual(5, Elapsed, 0.3);
        }

        [Test]
        public void SlowPayment_PollingIntervalsGrow()
        {
            var (service, web) = Launch();
            WebPaymentSim.PayAfterSeconds = 20;
            WebPaymentSim.ReturnAfterPay = false;

            Assert.IsTrue(Buy(service).IsSuccess);

            // 2, 5, 9.5, 16.25, 26.25초 (2초에서 1.5배씩)
            Assert.AreEqual(5, web.LastPollCount);
            Assert.AreEqual(26.25, Elapsed, 0.3);
        }

        [Test]
        public void PageClosed_CancelledOnReturn_NoGrantRequest()
        {
            var (service, _) = Launch();
            WebPaymentSim.CloseAfterSeconds = 1;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Cancelled, result.Error.Kind);
            Assert.AreEqual(1, Elapsed, 0.3, "돌아온 즉시 조회한다");
            Assert.AreEqual(0, _server.GrantRequestCount);
            Assert.AreEqual(0, service.Pending.Count);
        }

        [Test]
        public void NotPaidIn120s_Pending_ThenLatePaymentRecoveredOnce()
        {
            var (service, _) = Launch();
            WebPaymentSim.PayAfterSeconds = 150;
            WebPaymentSim.ReturnAfterPay = false;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Pending, result.Error.Kind);
            Assert.AreEqual("WEB_TIMEOUT", result.Error.SdkCode);
            Assert.AreEqual(120, Elapsed, 0.3, "최대 대기 120초에 기다림을 푼다");
            Assert.AreEqual(0, _server.GrantRequestCount);

            Assert.AreEqual(0, Run(service.RecoverAsync()), "아직 결제 전이면 복구할 것이 없다");

            _now = _now.AddSeconds(40); // 150초: 사용자가 늦게 결제했다

            // 앱 재시작: 결제사 주문은 남아 있다. 초기화 뒤 자동 복구가 결제됨·미확정 주문을 찾아 지급한다.
            var (restarted, _) = Launch();
            Assert.AreEqual(1, _server.GrantCount, "게임이 부르지 않아도 자동 복구가 지급한다");
            Assert.AreEqual(0, Run(restarted.RecoverAsync()), "다시 복구해도 두 번 지급하지 않는다");
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, WebPaymentSim.PaidUnconfirmedCount);
        }

        [Test]
        public void ShorterPolicy_GivesUpEarlier()
        {
            var (service, _) = Launch(new PollingPolicy(maxWaitSeconds: 10));
            WebPaymentSim.PayAfterSeconds = 15;
            WebPaymentSim.ReturnAfterPay = false;

            Assert.AreEqual(ErrorKind.Pending, Buy(service).Error.Kind);
            Assert.AreEqual(10, Elapsed, 0.3);
        }

        [Test]
        public void SoldOut_NoPaymentPageOpened()
        {
            var (service, _) = Launch();
            _server.SetStock("gem_100", 0);

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Backend, result.Error.Kind);
            Assert.AreEqual(0, WebPaymentSim.OpenCount, "품절이면 결제 페이지를 열지 않는다");
        }
    }
}
