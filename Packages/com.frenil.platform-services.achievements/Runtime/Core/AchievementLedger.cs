using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Frenil.PlatformServices.Achievements
{
    /// <summary>업적 정의. Target이 1이면 한 번에 달성, 그 이상이면 진행도 업적.</summary>
    public sealed class AchievementDefinition
    {
        public AchievementDefinition(string id, int target = 1, string platformId = null)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Achievement id is empty.", nameof(id));
            Id = id;
            Target = target < 1 ? 1 : target;
            PlatformId = string.IsNullOrWhiteSpace(platformId) ? id : platformId;
        }

        /// <summary>게임 코드가 쓰는 공통 ID.</summary>
        public string Id { get; }

        public int Target { get; }

        /// <summary>플랫폼(Steam)에 등록한 이름. 비우면 공통 ID.</summary>
        public string PlatformId { get; }
    }

    /// <summary>업적 하나의 지금 상태.</summary>
    public readonly struct AchievementState
    {
        public AchievementState(string id, int progress, int target, bool unlocked, bool pending)
        {
            Id = id;
            Progress = progress;
            Target = target;
            Unlocked = unlocked;
            Pending = pending;
        }

        public string Id { get; }

        public int Progress { get; }

        public int Target { get; }

        public bool Unlocked { get; }

        /// <summary>기기에는 기록했지만 플랫폼에 아직 반영하지 못했다.</summary>
        public bool Pending { get; }

        public override string ToString() => $"{Id} {Progress}/{Target}{(Unlocked ? " unlocked" : string.Empty)}{(Pending ? " pending" : string.Empty)}";
    }

    /// <summary>기록 결과.</summary>
    public enum LedgerChange
    {
        /// <summary>바뀐 것 없음(이미 달성, 진행도가 줄어드는 보고).</summary>
        None = 0,

        /// <summary>진행도만 올랐다.</summary>
        Progressed,

        /// <summary>이번 보고로 달성했다.</summary>
        Unlocked,
    }

    /// <summary>
    /// 기기 안의 업적 기록 (SPEC 6.6). 진행도는 줄지 않고 목표에서 멈추며, 달성은 한 번뿐이다.
    /// 플랫폼에 반영하지 못한 업적을 표시해 두고 다음 실행에 다시 보낸다.
    /// </summary>
    public sealed class AchievementLedger
    {
        private const string Header = "achievements v1";

        private readonly Dictionary<string, AchievementDefinition> _definitions = new Dictionary<string, AchievementDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly List<string> _order = new List<string>();

        public AchievementLedger(IEnumerable<AchievementDefinition> definitions)
        {
            foreach (var definition in definitions)
            {
                if (_definitions.ContainsKey(definition.Id)) continue;
                _definitions[definition.Id] = definition;
                _entries[definition.Id] = new Entry();
                _order.Add(definition.Id);
            }
        }

        public IReadOnlyList<string> Ids => _order;

        public bool Contains(string id) => id != null && _definitions.ContainsKey(id);

        public AchievementDefinition Definition(string id) => _definitions.TryGetValue(id, out var d) ? d : null;

        public AchievementState Get(string id)
        {
            var definition = _definitions[id];
            var entry = _entries[id];
            return new AchievementState(id, entry.Progress, definition.Target, entry.Unlocked, entry.Pending);
        }

        public int PendingCount
        {
            get
            {
                var count = 0;
                foreach (var entry in _entries.Values)
                {
                    if (entry.Pending) count++;
                }

                return count;
            }
        }

        /// <summary>진행도를 보고한다. 지금보다 낮은 값은 무시한다. 목표에 닿으면 달성.</summary>
        public LedgerChange Report(string id, int progress)
        {
            var definition = _definitions[id];
            var entry = _entries[id];
            if (entry.Unlocked) return LedgerChange.None;

            var clamped = Math.Min(Math.Max(progress, 0), definition.Target);
            if (clamped <= entry.Progress) return LedgerChange.None;

            entry.Progress = clamped;
            entry.Pending = true;
            if (clamped < definition.Target) return LedgerChange.Progressed;

            entry.Unlocked = true;
            return LedgerChange.Unlocked;
        }

        public LedgerChange Increment(string id, int delta) => Report(id, _entries[id].Progress + Math.Max(0, delta));

        public LedgerChange Unlock(string id) => Report(id, _definitions[id].Target);

        /// <summary>플랫폼에 반영했다.</summary>
        public void MarkSynced(string id) => _entries[id].Pending = false;

        /// <summary>
        /// 플랫폼이 알려 준 상태를 합친다. 다른 기기에서 달성한 것을 받는다. 높은 쪽을 남기고,
        /// 기기 기록이 플랫폼보다 앞서면 반영 대기로 둔다. 플랫폼이 달성이면 이 기기도 달성(알림은 하지 않는다).
        /// </summary>
        public void Merge(string id, int platformProgress, bool platformUnlocked)
        {
            if (!_entries.TryGetValue(id, out var entry)) return;
            var target = _definitions[id].Target;
            var remote = platformUnlocked ? target : Math.Min(Math.Max(platformProgress, 0), target);

            if (remote >= entry.Progress)
            {
                entry.Progress = remote;
                entry.Unlocked = entry.Unlocked || platformUnlocked || remote >= target;
                entry.Pending = false;
            }
            else
            {
                entry.Pending = true;
            }
        }

        /// <summary>모두 처음으로 (개발용 초기화).</summary>
        public void ResetAll()
        {
            foreach (var entry in _entries.Values)
            {
                entry.Progress = 0;
                entry.Unlocked = false;
                entry.Pending = false;
            }
        }

        public string Serialize()
        {
            var builder = new StringBuilder(Header).Append('\n');
            foreach (var id in _order)
            {
                var entry = _entries[id];
                if (entry.Progress == 0 && !entry.Pending) continue;
                builder.Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(id))).Append('|')
                    .Append(entry.Progress.ToString(CultureInfo.InvariantCulture)).Append('|')
                    .Append(entry.Unlocked ? '1' : '0').Append('|')
                    .Append(entry.Pending ? '1' : '0').Append('\n');
            }

            return builder.ToString();
        }

        /// <summary>저장된 기록을 읽는다. 정의에 없는 업적과 읽을 수 없는 줄은 건너뛴다. 읽은 업적 수.</summary>
        public int Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            var lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines[0] != Header) return 0;

            var loaded = 0;
            for (var i = 1; i < lines.Length; i++)
            {
                var parts = lines[i].Split('|');
                if (parts.Length != 4) continue;
                try
                {
                    var id = Encoding.UTF8.GetString(Convert.FromBase64String(parts[0]));
                    if (!_entries.TryGetValue(id, out var entry)) continue;
                    var target = _definitions[id].Target;
                    entry.Progress = Math.Min(Math.Max(int.Parse(parts[1], CultureInfo.InvariantCulture), 0), target);
                    entry.Unlocked = parts[2] == "1" || entry.Progress >= target;
                    entry.Pending = parts[3] == "1";
                    loaded++;
                }
                catch (FormatException)
                {
                }
            }

            return loaded;
        }

        private sealed class Entry
        {
            public int Progress;
            public bool Unlocked;
            public bool Pending;
        }
    }
}
