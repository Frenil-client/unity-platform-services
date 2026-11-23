using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices.CloudSave
{
    public enum MigrationStatus
    {
        Ok = 0,

        /// <summary>이 게임보다 새 버전 형식이다. 읽지 않고 업데이트를 안내한다.</summary>
        FutureFormat,

        /// <summary>중간 버전의 변환이 없다.</summary>
        MissingStep,

        /// <summary>변환 중 예외.</summary>
        Failed,
    }

    public readonly struct MigrationResult
    {
        public MigrationResult(MigrationStatus status, string payload, int steps, string message)
        {
            Status = status;
            Payload = payload;
            Steps = steps;
            Message = message;
        }

        public MigrationStatus Status { get; }

        public string Payload { get; }

        /// <summary>거친 변환 수. 0이면 이미 현재 형식.</summary>
        public int Steps { get; }

        public string Message { get; }

        public bool IsOk => Status == MigrationStatus.Ok;
    }

    /// <summary>
    /// 게임 데이터 형식 버전과 이전 형식 변환 (SPEC 6.5). 이전 형식은 한 단계씩 변환하고, 미래 형식은 읽지 않는다.
    /// </summary>
    public sealed class SaveFormat
    {
        private readonly Dictionary<int, Func<string, string>> _steps = new Dictionary<int, Func<string, string>>();

        public SaveFormat(int currentVersion)
        {
            if (currentVersion < 1) throw new ArgumentOutOfRangeException(nameof(currentVersion), "Format version starts at 1.");
            CurrentVersion = currentVersion;
        }

        public int CurrentVersion { get; }

        /// <summary>fromVersion에서 fromVersion + 1로 바꾸는 변환을 등록한다.</summary>
        public SaveFormat AddMigration(int fromVersion, Func<string, string> migrate)
        {
            if (fromVersion < 1 || fromVersion >= CurrentVersion) throw new ArgumentOutOfRangeException(nameof(fromVersion));
            _steps[fromVersion] = migrate ?? throw new ArgumentNullException(nameof(migrate));
            return this;
        }

        public MigrationResult Migrate(int version, string payload)
        {
            if (version > CurrentVersion)
            {
                return new MigrationResult(MigrationStatus.FutureFormat, null, 0,
                    $"Save format {version} is newer than this game ({CurrentVersion}). Update the game.");
            }

            var steps = 0;
            var current = payload;
            for (var v = Math.Max(1, version); v < CurrentVersion; v++)
            {
                if (!_steps.TryGetValue(v, out var step))
                {
                    return new MigrationResult(MigrationStatus.MissingStep, null, steps, $"No migration from format {v} to {v + 1}.");
                }

                try
                {
                    current = step(current);
                    steps++;
                }
                catch (Exception e)
                {
                    return new MigrationResult(MigrationStatus.Failed, null, steps, $"Migration {v} to {v + 1} failed: {e.Message}");
                }
            }

            return new MigrationResult(MigrationStatus.Ok, current, steps, null);
        }
    }
}
