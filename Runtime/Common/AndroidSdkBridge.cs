using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Yandex.Pay
{
    internal static class AndroidSdkBridge
    {
        private const string BridgeClass = "com.yandex.pay.unity.YandexPayBridge";
        private const string PlayerClass = "com.unity3d.player.UnityPlayer";
        private const string FlowListClass = "java.util.ArrayList";
        private const string AddFlowMethod = "add";
        private const string InitializeMethod = "initialize";
        private const string ClearMethod = "clear";
        private const string CurrentActivityField = "currentActivity";
        private const string RunOnUiThreadMethod = "runOnUiThread";

        internal static void Init(YPayConfig config, YPayModule[] modules)
        {
            using var activity = GetActivity();
            using var bridge = new AndroidJavaClass(BridgeClass);
            using var flows = new AndroidJavaObject(FlowListClass);
            foreach (var module in modules)
            {
                using var flow = module.CreateAndroidFlow();
                flows.Call<bool>(AddFlowMethod, flow);
            }
            bridge.CallStatic(InitializeMethod, activity, flows, config.Environment.ToString().ToUpperInvariant(),
                config.Locale.ToString().ToUpperInvariant(), config.Theme.ToString().ToUpperInvariant());
        }

        internal static Task ClearAsync(Action onNativeClear) => OnUiThread(() =>
        {
            using var bridge = new AndroidJavaClass(BridgeClass);
            try { bridge.CallStatic(ClearMethod); }
            finally { onNativeClear(); }
        });

        private static Task OnUiThread(Action action)
        {
            using var activity = GetActivity();
            var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            activity.Call(RunOnUiThreadMethod, new AndroidJavaRunnable(() =>
            {
                try { action(); done.SetResult(true); }
                catch (Exception error) { done.SetException(error); }
            }));
            return done.Task;
        }

        private static AndroidJavaObject GetActivity()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass(PlayerClass);
            return player.GetStatic<AndroidJavaObject>(CurrentActivityField)
                ?? throw new InvalidOperationException("Unity's Android activity is unavailable.");
#else
            throw new PlatformNotSupportedException("The Yandex Pay Android bridge requires an Android player.");
#endif
        }
    }
}
