namespace Frenil.PlatformServices
{
    /// <summary>
    /// 서비스 오류. SDK 원문 코드와 제공사 ID를 버리지 않고 함께 담는다.
    /// </summary>
    public sealed class ServiceError
    {
        public ServiceError(ErrorKind kind, string message, string providerId = null, string sdkCode = null)
        {
            Kind = kind;
            Message = message ?? string.Empty;
            ProviderId = providerId;
            SdkCode = sdkCode;
        }

        public ErrorKind Kind { get; }

        public string Message { get; }

        /// <summary>오류를 낸 제공사 ID. 카테고리 공통 단계의 오류면 null.</summary>
        public string ProviderId { get; }

        /// <summary>SDK가 돌려준 원문 오류 코드. 없으면 null.</summary>
        public string SdkCode { get; }

        public override string ToString()
        {
            var provider = ProviderId == null ? string.Empty : $" [{ProviderId}]";
            var code = SdkCode == null ? string.Empty : $" (sdk: {SdkCode})";
            return $"{Kind}{provider}: {Message}{code}";
        }
    }
}
