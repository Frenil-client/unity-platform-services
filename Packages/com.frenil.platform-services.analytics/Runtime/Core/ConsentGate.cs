namespace Frenil.PlatformServices.Analytics
{
    public enum ConsentState
    {
        /// <summary>아직 묻지 않았다. 보내지 않는다.</summary>
        Unknown = 0,

        Granted,

        Denied,
    }

    /// <summary>
    /// 수집 동의 규칙 (SPEC 6.2). 동의 전 이벤트는 버린다(보관했다가 동의 뒤에 보내지 않는다).
    /// 거절하면 이후 이벤트도 버린다.
    /// </summary>
    public sealed class ConsentGate
    {
        public ConsentGate(ConsentState state = ConsentState.Unknown)
        {
            State = state;
        }

        public ConsentState State { get; private set; }

        public bool Allows => State == ConsentState.Granted;

        /// <summary>동의가 없어 버린 이벤트 수.</summary>
        public int DroppedCount { get; private set; }

        /// <summary>바뀌었으면 true.</summary>
        public bool Set(ConsentState state)
        {
            if (State == state) return false;
            State = state;
            return true;
        }

        /// <summary>보낼 수 있으면 true. 아니면 버린 수를 센다.</summary>
        public bool TryPass()
        {
            if (Allows) return true;
            DroppedCount++;
            return false;
        }

        public static string Serialize(ConsentState state) => state.ToString();

        public static ConsentState Deserialize(string text)
        {
            if (text == null) return ConsentState.Unknown;
            switch (text.Trim())
            {
                case "Granted": return ConsentState.Granted;
                case "Denied": return ConsentState.Denied;
                default: return ConsentState.Unknown;
            }
        }
    }
}
