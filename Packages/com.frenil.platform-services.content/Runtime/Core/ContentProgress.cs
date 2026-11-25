using System;

namespace Frenil.PlatformServices.Content
{
    /// <summary>시작 확인 결과. 원격 카탈로그를 갱신했는지와 시작 라벨의 남은 다운로드 크기.</summary>
    public readonly struct ContentCheckResult
    {
        public ContentCheckResult(long downloadBytes, bool catalogUpdated)
        {
            DownloadBytes = downloadBytes;
            CatalogUpdated = catalogUpdated;
        }

        /// <summary>시작할 때 받아야 할 남은 크기. 이미 받은 번들은 빠진다.</summary>
        public long DownloadBytes { get; }

        /// <summary>원격 카탈로그가 바뀌어 갱신했는지. 로그와 결과 기록용이다.</summary>
        public bool CatalogUpdated { get; }

        public bool HasUpdate => DownloadBytes > 0;
    }

    public readonly struct DownloadProgress
    {
        public DownloadProgress(long downloadedBytes, long totalBytes)
        {
            DownloadedBytes = downloadedBytes;
            TotalBytes = totalBytes;
        }

        public long DownloadedBytes { get; }

        public long TotalBytes { get; }

        /// <summary>받은 바이트 기준 비율. 작업 진행률은 단계 비중이 섞여 막대가 튈 수 있어 쓰지 않는다.</summary>
        public float Ratio => TotalBytes > 0 ? Math.Min(1f, Math.Max(0f, (float)DownloadedBytes / TotalBytes)) : 1f;
    }

    /// <summary>리소스 카테고리 오류의 SDK 코드.</summary>
    public static class ContentErrors
    {
        /// <summary>fake 제공사가 시나리오로 만든 실패. 실제 네트워크 장애와 구분해 기록한다.</summary>
        public const string Simulated = "SIMULATED";

        /// <summary>주소에 해당하는 리소스가 없다.</summary>
        public const string NotFound = "CONTENT_NOT_FOUND";
    }
}