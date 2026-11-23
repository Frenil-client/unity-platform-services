using System;
using System.Globalization;
using System.Text;

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>
    /// 저장 파일 한 개 (SPEC 6.5). 게임 데이터(Payload)에 형식 버전, 저장 버전(Revision), 저장 시각, 기기, 사용자, 체크섬을 붙인다.
    /// 로컬 사본과 클라우드에 같은 글자로 저장한다. 체크섬이 맞지 않으면 깨진 파일로 본다.
    /// </summary>
    public sealed class SaveEnvelope
    {
        private const string Header = "cloudsave v1";

        public SaveEnvelope(int formatVersion, long revision, DateTime savedAtUtc, string deviceId, string playerId, string payload)
            : this(formatVersion, revision, savedAtUtc, deviceId, playerId, payload ?? string.Empty, Checksum.Of(payload ?? string.Empty))
        {
        }

        private SaveEnvelope(int formatVersion, long revision, DateTime savedAtUtc, string deviceId, string playerId, string payload, string checksum)
        {
            FormatVersion = formatVersion;
            Revision = revision;
            SavedAtUtc = DateTime.SpecifyKind(savedAtUtc, DateTimeKind.Utc);
            DeviceId = deviceId ?? string.Empty;
            PlayerId = playerId ?? string.Empty;
            Payload = payload;
            StoredChecksum = checksum;
        }

        /// <summary>게임 데이터 형식 버전. 게임이 저장 구조를 바꿀 때 올린다.</summary>
        public int FormatVersion { get; }

        /// <summary>저장할 때마다 1씩 오르는 저장 버전. 충돌 규칙이 비교한다.</summary>
        public long Revision { get; }

        public DateTime SavedAtUtc { get; }

        /// <summary>저장한 기기. 다른 기기 저장인지 안내할 때 쓴다.</summary>
        public string DeviceId { get; }

        /// <summary>저장한 게임 사용자 ID. 다른 계정 저장은 쓰지 않는다.</summary>
        public string PlayerId { get; }

        public string Payload { get; }

        /// <summary>파일에 적힌 체크섬.</summary>
        public string StoredChecksum { get; }

        /// <summary>내용과 체크섬이 맞는지. 아니면 깨진 파일.</summary>
        public bool IsIntact => string.Equals(StoredChecksum, Checksum.Of(Payload), StringComparison.Ordinal);

        /// <summary>같은 내용인지(체크섬 비교).</summary>
        public bool SameContent(SaveEnvelope other) => other != null && string.Equals(StoredChecksum, other.StoredChecksum, StringComparison.Ordinal);

        public string Serialize()
        {
            var builder = new StringBuilder(Payload.Length * 2 + 160);
            builder.Append(Header).Append('\n');
            builder.Append("format:").Append(FormatVersion.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("revision:").Append(Revision.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("saved:").Append(SavedAtUtc.Ticks.ToString(CultureInfo.InvariantCulture)).Append('\n');
            builder.Append("device:").Append(Encode(DeviceId)).Append('\n');
            builder.Append("player:").Append(Encode(PlayerId)).Append('\n');
            builder.Append("checksum:").Append(StoredChecksum).Append('\n');
            builder.Append(Encode(Payload));
            return builder.ToString();
        }

        /// <summary>읽을 수 없는 글자면 null. 체크섬은 여기서 검사하지 않는다(IsIntact).</summary>
        public static SaveEnvelope Deserialize(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var lines = text.Replace("\r\n", "\n").Split('\n');
            if (lines.Length < 8 || lines[0] != Header) return null;

            try
            {
                var format = int.Parse(Value(lines[1], "format"), CultureInfo.InvariantCulture);
                var revision = long.Parse(Value(lines[2], "revision"), CultureInfo.InvariantCulture);
                var ticks = long.Parse(Value(lines[3], "saved"), CultureInfo.InvariantCulture);
                var device = Decode(Value(lines[4], "device"));
                var player = Decode(Value(lines[5], "player"));
                var checksum = Value(lines[6], "checksum");
                var payload = Decode(lines[7]);
                return new SaveEnvelope(format, revision, new DateTime(ticks, DateTimeKind.Utc), device, player, payload, checksum);
            }
            catch (Exception e) when (e is FormatException || e is OverflowException || e is ArgumentException)
            {
                return null;
            }
        }

        public override string ToString() => $"rev {Revision} · format {FormatVersion} · {SavedAtUtc:yyyy-MM-dd HH:mm:ss}Z · {DeviceId}";

        private static string Value(string line, string key)
        {
            var prefix = key + ":";
            if (!line.StartsWith(prefix, StringComparison.Ordinal)) throw new FormatException("Missing " + key);
            return line.Substring(prefix.Length);
        }

        private static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? string.Empty));

        private static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
    }

    /// <summary>저장 내용 체크섬 (FNV-1a 64비트). 깨짐 검사용이지 위변조 방지용이 아니다.</summary>
    public static class Checksum
    {
        public static string Of(string text)
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            var hash = offset;
            foreach (var b in Encoding.UTF8.GetBytes(text ?? string.Empty))
            {
                hash ^= b;
                hash *= prime;
            }

            return hash.ToString("x16", CultureInfo.InvariantCulture);
        }
    }
}
