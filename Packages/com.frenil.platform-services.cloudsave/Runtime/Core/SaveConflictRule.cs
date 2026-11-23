namespace Frenil.PlatformServices.CloudSave
{
    public enum SaveDecision
    {
        /// <summary>둘 다 없다(첫 실행).</summary>
        Nothing = 0,

        /// <summary>로컬이 최신. 클라우드가 뒤처졌으면 올린다.</summary>
        UseLocal,

        /// <summary>클라우드가 최신(다른 기기 저장). 로컬 사본을 바꾼다.</summary>
        UseCloud,

        /// <summary>같은 저장.</summary>
        Same,

        /// <summary>저장 버전이 같은데 내용이 다르다. 유저가 고른다.</summary>
        AskUser,
    }

    /// <summary>
    /// 로컬 사본과 클라우드 저장 중 무엇을 쓸지 (SPEC 6.5). 저장 버전(Revision)이 높은 쪽을 쓰고,
    /// 같은 버전에 내용이 다르면(두 기기가 같은 저장에서 각자 저장) 유저에게 묻는다.
    /// 깨진 파일과 다른 계정 저장은 호출하는 쪽이 null로 넘긴다.
    /// </summary>
    public static class SaveConflictRule
    {
        public static SaveDecision Decide(SaveEnvelope local, SaveEnvelope cloud)
        {
            if (local == null && cloud == null) return SaveDecision.Nothing;
            if (cloud == null) return SaveDecision.UseLocal;
            if (local == null) return SaveDecision.UseCloud;
            if (local.Revision > cloud.Revision) return SaveDecision.UseLocal;
            if (cloud.Revision > local.Revision) return SaveDecision.UseCloud;
            return local.SameContent(cloud) ? SaveDecision.Same : SaveDecision.AskUser;
        }

        /// <summary>다음 저장의 버전. 알고 있는 가장 높은 버전 + 1.</summary>
        public static long NextRevision(SaveEnvelope local, SaveEnvelope cloud)
        {
            var known = 0L;
            if (local != null && local.Revision > known) known = local.Revision;
            if (cloud != null && cloud.Revision > known) known = cloud.Revision;
            return known + 1;
        }
    }
}
