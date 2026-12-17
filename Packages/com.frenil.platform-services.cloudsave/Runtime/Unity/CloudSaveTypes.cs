using System;

namespace Frenil.PlatformServices.CloudSave
{
    public static class CloudSaveCategory
    {
        public static readonly string Id = "cloudsave";
    }

    /// <summary>불러온 저장이 어디서 왔는지.</summary>
    public enum SaveSource
    {
        Local = 0,
        Cloud,
    }

    /// <summary>불러온 저장 하나. 게임 데이터는 현재 형식으로 변환된 뒤다.</summary>
    public sealed class SaveData
    {
        public SaveData(string slot, SaveEnvelope envelope, string payload, SaveSource source, int migratedSteps, bool offline)
            : this(slot, envelope, payload, source, migratedSteps, offline, false)
        {
        }

        public SaveData(string slot, SaveEnvelope envelope, string payload, SaveSource source, int migratedSteps, bool offline, bool restoredFromBackup)
        {
            Slot = slot;
            Payload = payload;
            Revision = envelope.Revision;
            StoredFormatVersion = envelope.FormatVersion;
            SavedAtUtc = envelope.SavedAtUtc;
            DeviceId = envelope.DeviceId;
            Source = source;
            MigratedSteps = migratedSteps;
            Offline = offline;
            RestoredFromBackup = restoredFromBackup;
        }

        public string Slot { get; }

        public string Payload { get; }

        public long Revision { get; }

        /// <summary>파일에 적힌 형식 버전. 변환했으면 현재 형식보다 낮다.</summary>
        public int StoredFormatVersion { get; }

        public DateTime SavedAtUtc { get; }

        public string DeviceId { get; }

        public SaveSource Source { get; }

        /// <summary>이전 형식에서 변환한 단계 수. 다음 저장 때 현재 형식으로 바뀐다.</summary>
        public int MigratedSteps { get; }

        /// <summary>클라우드에 닿지 못해 로컬 사본만 봤다.</summary>
        public bool Offline { get; }

        /// <summary>
        /// 이번 불러오기에서 본 파일이 깨져 바로 전 저장(백업)을 골랐다. 마지막 저장의 진행이 빠졌을 수 있으니 게임이 유저에게 알린다.
        /// 이 호출에서만 표시한다. 고친 뒤 결과를 받기 전에 앱이 꺼지면 다음 불러오기는 고친 본 파일을 읽어 표시하지 않는다.
        /// </summary>
        public bool RestoredFromBackup { get; }

        public override string ToString() => $"{Slot} rev {Revision} ({Source}{(Offline ? ", offline" : string.Empty)}{(RestoredFromBackup ? ", from backup" : string.Empty)})";
    }

    /// <summary>저장 결과. 로컬 저장은 항상 먼저 끝나고, 클라우드 업로드는 실패해도 다음 동기화 때 다시 한다.</summary>
    public readonly struct SaveWriteResult
    {
        public SaveWriteResult(string slot, long revision, bool uploaded)
        {
            Slot = slot;
            Revision = revision;
            Uploaded = uploaded;
        }

        public string Slot { get; }

        public long Revision { get; }

        /// <summary>클라우드까지 올렸다. local-file이면 항상 false.</summary>
        public bool Uploaded { get; }

        public override string ToString() => $"{Slot} rev {Revision}{(Uploaded ? " uploaded" : " local only")}";
    }

    /// <summary>같은 저장 버전에 내용이 다른 두 저장. 유저에게 어느 쪽을 쓸지 묻는다.</summary>
    public sealed class SaveConflict
    {
        public SaveConflict(string slot, SaveEnvelope local, SaveEnvelope cloud)
        {
            Slot = slot;
            Local = local;
            Cloud = cloud;
        }

        public string Slot { get; }

        public SaveEnvelope Local { get; }

        public SaveEnvelope Cloud { get; }
    }

    public enum ConflictChoice
    {
        KeepLocal = 0,
        UseCloud,
    }
}
