using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.CloudSave.Fake
{
    /// <summary>
    /// 가짜 클라우드 저장소. 프로세스 안의 정적 저장소라 서비스를 다시 만들어도(앱 재시작 흉내) 남는다.
    /// 다른 기기가 저장한 상황을 직접 넣을 수 있다.
    /// </summary>
    public static class FakeCloud
    {
        private static readonly Dictionary<string, string> s_files = new Dictionary<string, string>(StringComparer.Ordinal);

        public static int WriteCount { get; private set; }

        public static int ReadCount { get; private set; }

        public static string Get(string playerKey, string slot)
        {
            ReadCount++;
            return s_files.TryGetValue(Key(playerKey, slot), out var text) ? text : null;
        }

        /// <summary>읽기 횟수를 세지 않고 본다(디버그 화면).</summary>
        public static string Peek(string playerKey, string slot) => s_files.TryGetValue(Key(playerKey, slot), out var text) ? text : null;

        public static void Put(string playerKey, string slot, string text)
        {
            WriteCount++;
            s_files[Key(playerKey, slot)] = text;
        }

        public static void Remove(string playerKey, string slot) => s_files.Remove(Key(playerKey, slot));

        /// <summary>
        /// 다른 기기가 저장한 것처럼 클라우드만 바꾼다. revisionDelta만큼 지금 클라우드(없으면 0)보다 높은 버전으로 쓴다.
        /// 0이면 같은 버전에 다른 내용(충돌).
        /// </summary>
        public static SaveEnvelope WriteFromOtherDevice(string playerKey, string playerId, string slot, string payload, int revisionDelta, int formatVersion = 1)
        {
            var current = SaveEnvelope.Deserialize(Peek(playerKey, slot));
            var revision = Math.Max(1, (current?.Revision ?? 0) + revisionDelta);
            var envelope = new SaveEnvelope(formatVersion, revision, DateTime.UtcNow, "other-device", playerId, payload);
            s_files[Key(playerKey, slot)] = envelope.Serialize();
            return envelope;
        }

        public static void Clear()
        {
            s_files.Clear();
            WriteCount = 0;
            ReadCount = 0;
        }

        private static string Key(string playerKey, string slot) => (playerKey ?? string.Empty) + "/" + slot;
    }

    /// <summary>
    /// SDK 없이 동작하는 가짜 클라우드 제공사(Steam Cloud 자리). 오프라인, 쓰기 실패, 응답 없음, 지연을 주입한다.
    /// </summary>
    public sealed class FakeCloudSaveProvider : CloudSaveProviderBase
    {
        public const string Id = "fake";

        [Preserve]
        public FakeCloudSaveProvider(ProviderContext context)
            : base(context)
        {
            Latest = this;
        }

        public static FakeCloudSaveProvider Latest { get; private set; }

        /// <summary>읽기, 쓰기가 Network로 실패한다.</summary>
        public bool Offline { get; set; }

        /// <summary>쓰기만 Sdk로 실패한다(용량 초과 등).</summary>
        public bool FailWrite { get; set; }

        /// <summary>응답이 오지 않는다(콜백 누락). 서비스의 제한 시간에 걸린다.</summary>
        public bool Hang { get; set; }

        public bool FailInitialize { get; set; }

        public float DelaySeconds { get; set; }

        public Func<float, Awaitable> Delay { get; set; } = AwaitableUtil.RealtimeDelay;

        public void ResetScenario()
        {
            Offline = false;
            FailWrite = false;
            Hang = false;
            FailInitialize = false;
            DelaySeconds = 0f;
        }

        public override bool IsRemote => true;

        public override Awaitable<Result> InitializeAsync() => AwaitableUtil.Completed(FailInitialize
            ? Result.Fail(ErrorKind.Sdk, "Fake cloud initialize failure.", ProviderId, "FAKE_INIT")
            : Result.Success);

        public override Awaitable<Result<string>> ReadAsync(string playerKey, string slot)
        {
            if (Hang) return AwaitableUtil.Never<Result<string>>();
            return Later(() => Offline
                ? Result<string>.Fail(ErrorKind.Network, "Fake cloud is offline.", ProviderId, "FAKE_OFFLINE")
                : Result<string>.Ok(FakeCloud.Get(playerKey, slot)));
        }

        public override Awaitable<Result> WriteAsync(string playerKey, string slot, string text)
        {
            if (Hang) return AwaitableUtil.Never<Result>();
            return Later(() =>
            {
                if (Offline) return Result.Fail(ErrorKind.Network, "Fake cloud is offline.", ProviderId, "FAKE_OFFLINE");
                if (FailWrite) return Result.Fail(ErrorKind.Sdk, "Fake cloud write failure (quota).", ProviderId, "FAKE_WRITE");
                FakeCloud.Put(playerKey, slot, text);
                return Result.Success;
            });
        }

        public override Awaitable<Result> DeleteAsync(string playerKey, string slot)
        {
            return Later(() =>
            {
                if (Offline) return Result.Fail(ErrorKind.Network, "Fake cloud is offline.", ProviderId, "FAKE_OFFLINE");
                FakeCloud.Remove(playerKey, slot);
                return Result.Success;
            });
        }

        private Awaitable<T> Later<T>(Func<T> result)
        {
            if (DelaySeconds <= 0f) return AwaitableUtil.Completed(result());
            return LaterAsync(result);
        }

        private async Awaitable<T> LaterAsync<T>(Func<T> result)
        {
            await Delay(DelaySeconds);
            return result();
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            Latest = null;
            ProviderRegistry.Register(CloudSaveCategory.Id, Id, context => new FakeCloudSaveProvider(context));
        }
    }
}
