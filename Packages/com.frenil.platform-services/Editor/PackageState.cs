using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Frenil.PlatformServices.Editor
{
    /// <summary>설치된 패키지 조회와 Package Manager 요청(설치, 제거)을 맡는다.</summary>
    internal static class PackageState
    {
        private static Request s_pending;
        private static string s_pendingLabel;

        public static event Action Changed;

        /// <summary>진행 중인 설치나 제거. 없으면 null.</summary>
        public static string PendingLabel => s_pending == null ? null : s_pendingLabel;

        public static PackageInfo CorePackage => PackageInfo.FindForAssembly(typeof(PackageState).Assembly);

        public static PackageInfo Find(string packageName)
        {
            foreach (var info in PackageInfo.GetAllRegisteredPackages())
            {
                if (info.name == packageName) return info;
            }

            return null;
        }

        public static bool IsInstalled(string packageName) => Find(packageName) != null;

        /// <summary>공통 패키지 packageId의 '@' 뒤 출처. 임베디드면 null.</summary>
        public static string CoreSource()
        {
            var core = CorePackage;
            if (core == null || core.source == PackageSource.Embedded) return null;

            var id = core.packageId;
            var at = id.IndexOf('@');
            return at < 0 ? null : id.Substring(at + 1);
        }

        /// <summary>
        /// 카테고리 패키지 설치 주소. 공통 패키지와 같은 저장소, 같은 태그. 만들 수 없으면 null과 이유.
        /// </summary>
        public static string SiblingInstallId(string targetPackageName, out string reason)
        {
            reason = null;
            var core = CorePackage;
            if (core == null)
            {
                reason = "공통 패키지 정보를 읽지 못했습니다.";
                return null;
            }

            if (core.source == PackageSource.Embedded)
            {
                reason = "공통 패키지가 임베디드 패키지(개발 환경)입니다. Packages 폴더에 카테고리 패키지 폴더를 두세요.";
                return null;
            }

            var id = PackageSourceUtil.BuildSiblingInstallId(core.name, CoreSource(), targetPackageName);
            if (id == null) reason = $"공통 패키지 출처에서 설치 주소를 만들 수 없습니다: {core.packageId}";
            return id;
        }

        public static bool Add(string installId, string label)
        {
            if (s_pending != null) return false;
            s_pendingLabel = label;
            s_pending = Client.Add(installId);
            EditorApplication.update += Poll;
            return true;
        }

        public static bool Remove(string packageName, string label)
        {
            if (s_pending != null) return false;
            s_pendingLabel = label;
            s_pending = Client.Remove(packageName);
            EditorApplication.update += Poll;
            return true;
        }

        private static void Poll()
        {
            if (s_pending == null || !s_pending.IsCompleted) return;

            if (s_pending.Status == StatusCode.Failure)
            {
                Debug.LogError($"[PlatformServices] {s_pendingLabel} failed: {s_pending.Error?.message}");
            }

            s_pending = null;
            EditorApplication.update -= Poll;
            Changed?.Invoke();
        }

        /// <summary>현재 로드된 어셈블리 이름. 제공사 어셈블리가 컴파일됐는지 판단한다.</summary>
        public static HashSet<string> LoadedAssemblyNames()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                names.Add(assembly.GetName().Name);
            }

            return names;
        }
    }
}
