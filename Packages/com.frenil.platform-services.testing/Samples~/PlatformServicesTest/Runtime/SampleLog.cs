using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlatformServicesSample
{
    /// <summary>테스트 화면의 실행 기록. 화면과 창이 같은 기록을 보여 준다.</summary>
    public static class SampleLog
    {
        private const int MaxLines = 200;
        private static readonly List<string> s_lines = new List<string>();

        public static event Action Changed;

        public static IReadOnlyList<string> Lines => s_lines;

        public static void Info(string message) => Add(message, false);

        public static void Error(string message) => Add(message, true);

        /// <summary>오류는 아니지만 눈에 띄어야 하는 안내(주황색). 콘솔에는 일반 로그로 남긴다.</summary>
        public static void Notice(string message)
        {
            Debug.Log("[Sample] " + message);
            s_lines.Add($"<color=#ffb74d>[{DateTime.Now:HH:mm:ss}] {message}</color>");
            if (s_lines.Count > MaxLines) s_lines.RemoveAt(0);
            Changed?.Invoke();
        }

        public static void Clear()
        {
            s_lines.Clear();
            Changed?.Invoke();
        }

        private static void Add(string message, bool error)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
            if (error)
            {
                Debug.LogWarning("[Sample] " + message);
                line = $"<color=#ff8a80>{line}</color>";
            }
            else
            {
                Debug.Log("[Sample] " + message);
            }

            s_lines.Add(line);
            if (s_lines.Count > MaxLines) s_lines.RemoveAt(0);
            Changed?.Invoke();
        }

        // 도메인 리로드를 끈 에디터에서 이전 플레이의 기록이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            s_lines.Clear();
            Changed = null;
        }
    }
}
