using System;
using Frenil.PlatformServices.Purchase;
using Frenil.PlatformServices.Purchase.Fake;
using Frenil.PlatformServices.Testing.Purchase;
using NUnit.Framework;
using UnityEngine;

namespace Frenil.PlatformServices.Testing.Tests
{
    /// <summary>
    /// 결제 흐름 엣지케이스 (SPEC 6.4, 8장). 가짜 스토어와 가짜 서버, 직접 움직이는 시계, 즉시 지연으로 재현한다.
    /// "앱 재시작"은 같은 디스크 저장소와 같은 가짜 스토어를 두고 서비스만 새로 만들어 재현한다.
    /// </summary>
    public sealed class PurchaseFlowTests
    {
        private DateTime _now;
        private FakePurchaseBackend _server;
        private MemoryPendingPurchaseStore _disk;
        private string _playerId;

        [SetUp]
        public void SetUp()
        {
            FakeStore.Reset();
            _now = new DateTime(2026, 11, 23, 0, 0, 0, DateTimeKind.Utc);
            _server = new FakePurchaseBackend { Delay = AwaitableUtil.ImmediateDelay };
            _disk = new MemoryPendingPurchaseStore();
            _playerId = "p1";
        }

        [TearDown]
        public void TearDown() => FakeStore.Reset();

        private (IPurchaseService service, FakePurchaseProvider store) Launch(IPurchaseBackend backend = null, bool noBackend = false,
            bool autoRecover = false, PlayerContext player = null)
        {
            var store = new FakePurchaseProvider(new ProviderContext(PurchaseCategory.Id, "fake", null, new PlayerContext()))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
            var deps = new PurchaseDependencies
            {
                Backend = () => noBackend ? null : backend ?? _server,
                Store = () => _disk,
                PlayerId = () => _playerId,
                UtcNow = () => _now,
                Delay = AwaitableUtil.ImmediateDelay,
                RetryPolicy = new GrantRetryPolicy(maxAutoAttempts: 3),
                AutoRecover = autoRecover,
                PlayerChanges = () => player,
            };
            var service = new PurchaseService(store, deps);
            Assert.IsTrue(Run(service.InitializeAsync()).IsSuccess);
            return (service, store);
        }

        /// <summary>1초 재입력 제한에 걸리지 않게 시계를 앞으로 돌리고 구매한다.</summary>
        private Result<PurchaseResult> Buy(IPurchaseService service, string productId = "gem_100")
        {
            _now = _now.AddSeconds(2);
            return Run(service.PurchaseAsync(productId));
        }

        private static T Run<T>(Awaitable<T> task)
        {
            var awaiter = task.GetAwaiter();
            Assert.IsTrue(awaiter.IsCompleted, "가짜 흐름은 즉시 끝나야 한다");
            return awaiter.GetResult();
        }

        // ---------------------------------------------------------------- 정상

        [Test]
        public void Purchase_GrantsThenConfirms()
        {
            var (service, _) = Launch();

            var result = Buy(service);

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsTrue(result.Value.Confirmed);
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(1, FakeStore.ConfirmCount(result.Value.TransactionId), "지급 뒤 구매 확정 한 번");
            Assert.AreEqual(0, service.Pending.Count);
            Assert.AreEqual(0, FakeStore.Unconfirmed.Count);
        }

        [Test]
        public void Cancel_NoGrantNoRecord()
        {
            var (service, store) = Launch();
            store.CancelPurchase = true;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Cancelled, result.Error.Kind);
            Assert.AreEqual(0, _server.GrantRequestCount);
            Assert.AreEqual(0, service.Pending.Count);
        }

        // ---------------------------------------------------------------- 지급 응답

        [Test]
        public void GrantResponseLost_RetryGetsAlreadyGranted_GrantedOnce()
        {
            var (service, _) = Launch();
            _server.LoseResponseCount = 1;

            var result = Buy(service);

            Assert.IsTrue(result.IsSuccess, result.ToString());
            Assert.IsTrue(result.Value.AlreadyGranted);
            Assert.AreEqual(2, _server.GrantRequestCount);
            Assert.AreEqual(1, _server.GrantCount, "중복 지급 없음");
            Assert.IsTrue(result.Value.Confirmed);
        }

        [Test]
        public void ServerDownThreeTimes_Pending_NotConfirmed_RecoverGrants()
        {
            var (service, _) = Launch();
            _server.FailBeforeProcessCount = 3;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Pending, result.Error.Kind, "결제는 됐을 수 있으나 지급 확인 전");
            Assert.AreEqual(1, service.Pending.Count);
            Assert.AreEqual(1, FakeStore.Unconfirmed.Count, "지급 확인 전에는 구매 확정하지 않는다");

            PurchaseResult recovered = null;
            service.Granted += r => recovered = r;
            Assert.AreEqual(1, Run(service.RecoverAsync()));

            Assert.IsNotNull(recovered);
            Assert.IsTrue(recovered.Recovered);
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, service.Pending.Count);
            Assert.AreEqual(0, FakeStore.Unconfirmed.Count);
        }

        [Test]
        public void InvalidReceipt_Rejected_NotGrantedNotConfirmed()
        {
            var (service, _) = Launch();
            _server.RejectReceipts = true;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Backend, result.Error.Kind);
            Assert.AreEqual("INVALID_RECEIPT", result.Error.SdkCode);
            Assert.AreEqual(0, _server.GrantCount);
            Assert.AreEqual(0, service.Pending.Count, "거절은 대기열에서 뺀다");
            Assert.AreEqual(1, FakeStore.Unconfirmed.Count, "구매 확정하지 않는다(스토어가 환불 처리)");
        }

        // ---------------------------------------------------------------- 앱 종료와 복구

        [Test]
        public void PaidThenAppKilledBeforeResult_RestartRecoverGrantsOnce()
        {
            var (first, store) = Launch();
            store.PaidButNoCallback = true;
            _now = _now.AddSeconds(2);
            var pending = first.PurchaseAsync("gem_100");
            Assert.IsFalse(pending.GetAwaiter().IsCompleted, "결제 결과를 받기 전에 앱이 꺼졌다");
            Assert.AreEqual(1, FakeStore.Unconfirmed.Count, "스토어에는 결제가 남아 있다");

            // 앱 재시작: 디스크와 스토어는 그대로, 서비스만 새로 만든다.
            var (restarted, _) = Launch();
            Assert.AreEqual(1, Run(restarted.RecoverAsync()));

            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, FakeStore.Unconfirmed.Count);
            Assert.AreEqual(0, restarted.Pending.Count);
        }

        [Test]
        public void PendingOnDisk_RestartRecoverGrantsOnce()
        {
            var (first, _) = Launch();
            _server.FailBeforeProcessCount = 3;
            Assert.AreEqual(ErrorKind.Pending, Buy(first).Error.Kind);

            var (restarted, _) = Launch();
            Assert.AreEqual(1, restarted.Pending.Count, "디스크 대기열에서 복원");
            Assert.AreEqual(1, Run(restarted.RecoverAsync()));
            Assert.AreEqual(1, _server.GrantCount, "디스크 대기열과 스토어 미확정 목록을 합쳐도 한 번만");
        }

        [Test]
        public void GrantedButConfirmFailed_RecoverConfirmsWithoutRegrant()
        {
            var (first, store) = Launch();
            store.FailConfirm = true;

            var result = Buy(first);
            Assert.IsTrue(result.IsSuccess, "지급은 됐다");
            Assert.IsFalse(result.Value.Confirmed);
            Assert.AreEqual(1, first.Pending.Count);
            Assert.IsTrue(first.Pending[0].Granted);
            var grantRequests = _server.GrantRequestCount;

            var (restarted, _) = Launch();
            Assert.AreEqual(1, Run(restarted.RecoverAsync()));

            Assert.AreEqual(grantRequests, _server.GrantRequestCount, "지급 요청을 다시 보내지 않는다");
            Assert.AreEqual(1, FakeStore.ConfirmCount(result.Value.TransactionId));
            Assert.AreEqual(0, restarted.Pending.Count);
        }

        [Test]
        public void AutoRecover_OnReady_GrantsWithoutGameCall()
        {
            var (first, _) = Launch();
            _server.FailBeforeProcessCount = 3;
            Assert.AreEqual(ErrorKind.Pending, Buy(first).Error.Kind);

            // 앱 재시작: 게임은 RecoverAsync를 부르지 않는다. 초기화가 끝나면 서비스가 스스로 복구한다.
            var store = new FakePurchaseProvider(new ProviderContext(PurchaseCategory.Id, "fake", null, new PlayerContext()))
            {
                Delay = AwaitableUtil.ImmediateDelay,
            };
            var restarted = new PurchaseService(store, new PurchaseDependencies
            {
                Backend = () => _server,
                Store = () => _disk,
                PlayerId = () => _playerId,
                UtcNow = () => _now,
                Delay = AwaitableUtil.ImmediateDelay,
                PlayerChanges = () => null,
            });
            var granted = 0;
            restarted.Granted += _ => granted++;
            Assert.IsTrue(Run(restarted.InitializeAsync()).IsSuccess);

            Assert.AreEqual(1, granted, "초기화 전에 건 구독으로 알림을 받는다");
            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, restarted.Pending.Count);
            Assert.AreEqual(0, Run(restarted.RecoverAsync()), "다시 불러도 새로 지급하지 않는다(대기 0건)");
            Assert.AreEqual(1, _server.GrantCount);
        }

        [Test]
        public void AutoRecover_NoPlayerAtReady_RecoversWhenSignedIn()
        {
            var (first, _) = Launch();
            _server.FailBeforeProcessCount = 3;
            Assert.AreEqual(ErrorKind.Pending, Buy(first).Error.Kind);

            var player = new PlayerContext();
            _playerId = null;
            var (restarted, _) = Launch(autoRecover: true, player: player);
            Assert.AreEqual(0, _server.GrantCount, "로그인 전에는 복구하지 않는다");

            _playerId = "p1";
            player.SetPlayerId("p1");

            Assert.AreEqual(1, _server.GrantCount);
            Assert.AreEqual(0, restarted.Pending.Count);

            ((IDisposable)restarted).Dispose();
            player.SetPlayerId("p2");
            Assert.AreEqual(1, _server.GrantCount, "버린 서비스는 사용자 변경에 반응하지 않는다");
        }

        // ---------------------------------------------------------------- 한정 상품과 입력

        [Test]
        public void LimitedProduct_SecondPurchaseSoldOut_NoStoreCharge()
        {
            var (service, _) = Launch();
            _server.SetStock("starter_pack", 1);

            Assert.IsTrue(Buy(service, "starter_pack").IsSuccess);
            var second = Buy(service, "starter_pack");

            Assert.AreEqual(ErrorKind.Backend, second.Error.Kind);
            Assert.AreEqual("SOLD_OUT", second.Error.SdkCode);
            Assert.AreEqual(1, FakeStore.PaidCount, "품절이면 스토어 결제를 시작하지 않는다");
        }

        [Test]
        public void LimitedProduct_ConcurrentOrders_ServerAllowsOnlyStock()
        {
            // 같은 결제 페이지를 여러 번 연 경우처럼 주문이 동시에 와도 서버 수량 검사로 막힌다.
            _server.SetStock("starter_pack", 1);

            var a = Run(_server.CreateOrderAsync("starter_pack", "p1"));
            var b = Run(_server.CreateOrderAsync("starter_pack", "p1"));

            Assert.IsTrue(a.IsSuccess);
            Assert.AreEqual("SOLD_OUT", b.Error.SdkCode);
        }

        [Test]
        public void PurchaseWhilePurchasing_Rejected()
        {
            var (service, store) = Launch();
            store.PurchaseDelaySeconds = 5f;
            store.Delay = _ => new AwaitableCompletionSource().Awaitable;

            _now = _now.AddSeconds(2);
            var first = service.PurchaseAsync("gem_100");
            Assert.IsTrue(service.IsPurchasing);

            _now = _now.AddSeconds(2);
            var second = Run(service.PurchaseAsync("gem_100"));

            Assert.AreEqual(ErrorKind.NotReady, second.Error.Kind);
            Assert.IsFalse(first.GetAwaiter().IsCompleted);
        }

        [Test]
        public void DoubleTapWithinOneSecond_Rejected()
        {
            var (service, _) = Launch();
            Assert.IsTrue(Buy(service).IsSuccess);

            _now = _now.AddSeconds(0.5);
            var again = Run(service.PurchaseAsync("gem_100"));

            Assert.AreEqual(ErrorKind.NotReady, again.Error.Kind);
            StringAssert.Contains("too fast", again.Error.Message);
        }

        // ---------------------------------------------------------------- 설정

        [Test]
        public void NoBackend_NotSupported()
        {
            var (service, _) = Launch(noBackend: true);

            Assert.AreEqual(ErrorKind.NotSupported, Buy(service).Error.Kind);
        }

        [Test]
        public void NoPlayer_NotReady()
        {
            var (service, _) = Launch();
            _playerId = null;

            Assert.AreEqual(ErrorKind.NotReady, Buy(service).Error.Kind);
            Assert.AreEqual(0, FakeStore.PaidCount);
        }

        [Test]
        public void UnknownProduct_NotSupported()
        {
            var (service, _) = Launch();

            Assert.AreEqual(ErrorKind.NotSupported, Buy(service, "no_such_product").Error.Kind);
        }

        [Test]
        public void OrderFails_NoStoreCharge()
        {
            var (service, _) = Launch();
            _server.FailOrderCount = 1;

            var result = Buy(service);

            Assert.AreEqual(ErrorKind.Network, result.Error.Kind);
            Assert.AreEqual(0, FakeStore.PaidCount);
        }
    }
}
