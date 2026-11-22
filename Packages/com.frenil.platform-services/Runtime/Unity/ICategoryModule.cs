using System;
using System.Collections.Generic;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 카테고리 패키지가 공통 패키지에 자기를 알리는 통로.
    /// 카테고리 패키지는 [RuntimeInitializeOnLoadMethod(SubsystemRegistration)]에서 CategoryRegistry.Register를 부른다.
    /// </summary>
    public interface ICategoryModule
    {
        /// <summary>프로필과 제공사 등록에 쓰는 ID. 예: "ads".</summary>
        string CategoryId { get; }

        /// <summary>게임 코드가 PlatformServices.Get으로 꺼내는 타입. 예: IAdService.</summary>
        Type ServiceType { get; }

        CompositionMode Mode { get; }

        InitPhase Phase { get; }

        /// <summary>선택된 제공사로 서비스를 만든다. providers는 비어 있지 않고 순서가 우선순위다.</summary>
        IPlatformService CreateService(IReadOnlyList<IProvider> providers);

        /// <summary>쓸 제공사가 없을 때의 서비스. IsSupported == false.</summary>
        IPlatformService CreateUnsupported();
    }

    public static class CategoryRegistry
    {
        private static readonly Dictionary<string, ICategoryModule> s_modules = new Dictionary<string, ICategoryModule>();

        /// <summary>같은 ID로 다시 등록하면 덮어쓴다.</summary>
        public static void Register(ICategoryModule module)
        {
            if (module == null) throw new ArgumentNullException(nameof(module));
            s_modules[module.CategoryId] = module;
        }

        public static bool IsInstalled(string categoryId) => s_modules.ContainsKey(categoryId);

        public static bool TryGet(string categoryId, out ICategoryModule module) => s_modules.TryGetValue(categoryId, out module);

        public static IEnumerable<ICategoryModule> Modules => s_modules.Values;

        internal static void Unregister(string categoryId) => s_modules.Remove(categoryId);
    }
}
