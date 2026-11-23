using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Scripting;

namespace Frenil.PlatformServices.Analytics.LocalLog
{
    /// <summary>
    /// 분석 SDK 없이 이벤트를 파일(JSON Lines)로 남기는 제공사. 데스크톱용 Firebase Analytics가 없는 Steam 빌드에서 쓴다.
    /// 서비스가 동의, 스키마, 매핑을 끝낸 이벤트만 받으므로 동의 전 이벤트는 파일에도 남지 않는다.
    /// 파일이 최대 크기를 넘으면 .1로 옮기고 새로 쓴다. 쓰기 실패는 Sdk 오류로 돌려 다른 제공사 전송에 영향을 주지 않는다.
    /// </summary>
    public sealed class LocalLogAnalyticsProvider : AnalyticsProviderBase
    {
        public const string Id = "local-log";

        private readonly LocalLogAnalyticsSettings _settings;
        private string _userId;

        [Preserve]
        public LocalLogAnalyticsProvider(ProviderContext context)
            : this(context, null)
        {
        }

        /// <summary>테스트가 파일 위치를 정한다.</summary>
        public LocalLogAnalyticsProvider(ProviderContext context, string path)
            : base(context)
        {
            _settings = context.GetSettings<LocalLogAnalyticsSettings>();
            FilePath = path ?? DefaultPath(_settings != null ? _settings.FileName : "events.jsonl");
            MaxBytes = _settings != null ? _settings.MaxBytes : 1024 * 1024L;
        }

        public static string DefaultFolder => Path.Combine(Application.persistentDataPath, "PlatformServices", "analytics");

        public static string DefaultPath(string fileName) => Path.Combine(DefaultFolder, fileName);

        public string FilePath { get; }

        public long MaxBytes { get; set; }

        /// <summary>지금 시각. 테스트가 바꾼다.</summary>
        public Func<DateTime> Now { get; set; } = () => DateTime.UtcNow;

        public override Awaitable<Result> InitializeAsync()
        {
            try
            {
                var folder = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                return AwaitableUtil.Completed(Result.Success);
            }
            catch (Exception e)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, "Cannot create analytics log folder: " + e.Message, ProviderId, "LOCAL_LOG_IO"));
            }
        }

        public override Awaitable<Result> SendAsync(string eventName, IReadOnlyDictionary<string, object> parameters)
        {
            var line = EventLogLine.Format(Now(), _userId, eventName, parameters);
            try
            {
                RotateIfNeeded();
                File.AppendAllText(FilePath, line + "\n");
            }
            catch (Exception e)
            {
                return AwaitableUtil.Completed(Result.Fail(ErrorKind.Sdk, "Cannot write analytics log: " + e.Message, ProviderId, "LOCAL_LOG_IO"));
            }

            if (_settings != null && _settings.EchoToConsole && Debug.isDebugBuild) Debug.Log("[PlatformServices.Analytics.LocalLog] " + line);
            return AwaitableUtil.Completed(Result.Success);
        }

        public override void SetUserId(string playerId) => _userId = playerId;

        /// <summary>파일의 마지막 n줄. 디버그 화면용.</summary>
        public IReadOnlyList<string> ReadTail(int count)
        {
            if (!File.Exists(FilePath)) return Array.Empty<string>();
            var lines = File.ReadAllLines(FilePath);
            var start = Math.Max(0, lines.Length - count);
            var tail = new string[lines.Length - start];
            Array.Copy(lines, start, tail, 0, tail.Length);
            return tail;
        }

        private void RotateIfNeeded()
        {
            var info = new FileInfo(FilePath);
            if (!info.Exists || info.Length < MaxBytes) return;
            var old = FilePath + ".1";
            if (File.Exists(old)) File.Delete(old);
            File.Move(FilePath, old);
        }

        [Preserve]
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register()
        {
            ProviderRegistry.Register(AnalyticsCategory.Id, Id, context => new LocalLogAnalyticsProvider(context));
        }
    }
}
