using System;
using UnityEngine;

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>
    /// 저장 서비스 (SPEC 6.5). 슬롯 이름으로 게임 데이터(글자)를 저장하고 불러온다.
    /// 저장은 기기 안 사본에 먼저 쓰고, 클라우드 제공사면 이어서 올린다. 올리지 못한 저장은 다음 동기화 때 다시 올린다.
    /// 불러올 때 사본과 클라우드 중 저장 버전이 높은 쪽을 쓰고, 같은 버전에 내용이 다르면 유저에게 묻는다.
    /// </summary>
    public interface ICloudSaveService : IPlatformService
    {
        /// <summary>클라우드 저장소인지. false면 기기 안에만 저장한다(local-file).</summary>
        bool IsCloud { get; }

        /// <summary>저장이 없으면 성공에 null. 미래 형식이면 NotSupported(SAVE_FUTURE_FORMAT), 깨졌고 백업도 없으면 Sdk(SAVE_CORRUPT).</summary>
        Awaitable<Result<SaveData>> LoadAsync(string slot);

        /// <summary>
        /// 저장한다. 사본 저장은 항상 먼저 끝난다. 클라우드에 이 기기가 모르는 더 새 저장이 있으면 덮어쓰지 않고
        /// NotReady(SAVE_CONFLICT)로 실패한다. 먼저 LoadAsync로 어느 쪽을 쓸지 정한다.
        /// </summary>
        Awaitable<Result<SaveWriteResult>> SaveAsync(string slot, string payload);

        Awaitable<Result> DeleteAsync(string slot);

        /// <summary>올리지 못한 저장을 다시 올린다. 올린 수.</summary>
        Awaitable<int> SyncAsync();

        /// <summary>지금 사용자의 올리지 못한 슬롯 수.</summary>
        int PendingUploadCount { get; }

        /// <summary>같은 저장 버전에 내용이 다를 때 유저에게 묻는다. 없으면 나중에 저장한 쪽을 쓴다.</summary>
        Func<SaveConflict, Awaitable<ConflictChoice>> ConflictHandler { get; set; }

        /// <summary>저장이나 불러오기로 슬롯 내용이 바뀌었다(다른 기기 저장을 받음 포함). 디버그 화면용.</summary>
        event Action<string> SlotChanged;
    }
}
