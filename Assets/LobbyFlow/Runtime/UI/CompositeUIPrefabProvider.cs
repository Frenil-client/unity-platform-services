using System;
using System.Collections.Generic;
using System.Threading;
using UISystem;
using UnityEngine;

namespace LobbyFlow.UI
{
    /// <summary>
    /// 여러 프리팹 공급원을 차례로 찾는다. 로비 게임의 프리팹 표와 플랫폼 서비스 테스트 씬의 프리팹 표를
    /// UIBootstrap 하나에서 함께 쓰기 위한 것이다. 각 표는 자기 빌더가 따로 갱신하므로 서로 덮어쓰지 않는다.
    /// </summary>
    [CreateAssetMenu(menuName = "LobbyFlow/UI Prefab Providers", fileName = "UIPrefabProviders")]
    public sealed class CompositeUIPrefabProvider : ScriptableObject, IUIPrefabProvider
    {
        [Tooltip("앞에서부터 찾는다. 각 항목은 IUIPrefabProvider를 구현한 ScriptableObject(예: UIPrefabTable).")]
        [SerializeField] private List<ScriptableObject> _providers = new List<ScriptableObject>();

        public IReadOnlyList<ScriptableObject> Providers => _providers;

        public async Awaitable<GameObject> LoadPrefabAsync(Type viewType, CancellationToken cancellationToken = default)
        {
            foreach (var entry in _providers)
            {
                // 직접 참조 표는 없는 항목을 예외로 알리므로, 있는지 먼저 확인하고 다음 표로 넘어간다.
                if (entry is UIPrefabTable table)
                {
                    if (table.TryGetPrefab(viewType, out var prefab)) return prefab;
                    continue;
                }

                if (entry is IUIPrefabProvider provider)
                {
                    var prefab = await provider.LoadPrefabAsync(viewType, cancellationToken);
                    if (prefab != null) return prefab;
                }
            }

            Debug.LogError($"[LobbyFlow] '{viewType.FullName}' 프리팹이 어느 표에도 없습니다.");
            return null;
        }

        public void ReleaseAll()
        {
            foreach (var entry in _providers)
            {
                if (entry is IUIPrefabProvider provider) provider.ReleaseAll();
            }
        }
    }
}
