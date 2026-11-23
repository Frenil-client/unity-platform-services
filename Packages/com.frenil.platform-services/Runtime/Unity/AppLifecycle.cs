using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frenil.PlatformServices
{
    /// <summary>
    /// 멈춘 시간을 뺀 시계. 이유(앱 백그라운드, Steam 오버레이 등)가 하나라도 남아 있으면 멈춘 상태다.
    /// 실제 시계를 넘겨받아 테스트에서 시간을 직접 움직인다.
    /// </summary>
    public sealed class PauseClock
    {
        private readonly Func<double> _realSeconds;
        private readonly HashSet<string> _reasons = new HashSet<string>(StringComparer.Ordinal);
        private double _pausedTotal;
        private double _pausedAt;

        public PauseClock(Func<double> realSeconds)
        {
            _realSeconds = realSeconds ?? throw new ArgumentNullException(nameof(realSeconds));
        }

        public bool IsPaused => _reasons.Count > 0;

        /// <summary>지금까지 멈춰 있던 시간의 합(초). 멈춘 중이면 지금까지 멈춘 시간도 더한다.</summary>
        public double PausedSeconds => _pausedTotal + (IsPaused ? _realSeconds() - _pausedAt : 0);

        /// <summary>멈춘 시간을 뺀 시각(초). 멈춘 동안에는 흐르지 않는다.</summary>
        public double ActiveSeconds => (IsPaused ? _pausedAt : _realSeconds()) - _pausedTotal;

        /// <summary>멈춤 상태가 바뀌면 알린다(true: 멈춤, false: 다시 시작).</summary>
        public event Action<bool> PausedChanged;

        /// <summary>이유별로 멈춤을 켜고 끈다. 같은 이유를 두 번 켜도 한 번으로 센다.</summary>
        public void SetPaused(string reason, bool paused)
        {
            if (string.IsNullOrEmpty(reason)) throw new ArgumentException("Reason is required.", nameof(reason));

            var wasPaused = IsPaused;
            if (paused)
            {
                if (!_reasons.Add(reason)) return;
                if (!wasPaused) _pausedAt = _realSeconds();
            }
            else
            {
                if (!_reasons.Remove(reason)) return;
                if (!IsPaused) _pausedTotal += _realSeconds() - _pausedAt;
            }

            if (wasPaused != IsPaused) PausedChanged?.Invoke(IsPaused);
        }

        public void Reset()
        {
            _reasons.Clear();
            _pausedTotal = 0;
            _pausedAt = 0;
        }
    }

    /// <summary>
    /// 앱 수명 (SPEC 5.5). 앱 일시정지(OnApplicationPause)와 Steam 오버레이 같은 멈춤을 하나로 모은다.
    /// 시간 제한(AwaitableUtil.RealtimeDelay)은 ActiveSeconds로 재서, 광고·결제 창·로그인 창 때문에 백그라운드에 있던 시간을
    /// 시간 초과로 세지 않는다. 다른 멈춤 원인(오버레이 등)은 제공사가 SetPaused로 알린다.
    /// </summary>
    public static class AppLifecycle
    {
        /// <summary>앱이 백그라운드로 갔다(OnApplicationPause).</summary>
        public const string AppPaused = "app";

        private static readonly PauseClock s_clock = new PauseClock(() => Time.realtimeSinceStartupAsDouble);

        public static bool IsPaused => s_clock.IsPaused;

        /// <summary>멈춘 시간을 뺀 실제 시각(초). 시간 제한은 이 값으로 잰다.</summary>
        public static double ActiveSeconds => s_clock.ActiveSeconds;

        public static double PausedSeconds => s_clock.PausedSeconds;

        public static event Action<bool> PausedChanged
        {
            add => s_clock.PausedChanged += value;
            remove => s_clock.PausedChanged -= value;
        }

        public static void SetPaused(string reason, bool paused) => s_clock.SetPaused(reason, paused);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => s_clock.Reset();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var go = new GameObject("PlatformServices.AppLifecycle") { hideFlags = HideFlags.HideAndDontSave };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<AppLifecycleHook>();
        }

        private sealed class AppLifecycleHook : MonoBehaviour
        {
            private void OnApplicationPause(bool paused) => SetPaused(AppPaused, paused);
        }
    }
}
