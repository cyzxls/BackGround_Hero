using System;
using UnityEngine;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#elif UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace TypingHero
{
    [DisallowMultipleComponent]
    public sealed class InputProvider : MonoBehaviour
    {
        public event Action<int> Typed;
        public event Action<int> Stepped;

#if UNITY_STANDALONE || UNITY_EDITOR
        // Game-window input only. Count physical presses, not key-repeat events.
        private readonly System.Collections.Generic.HashSet<KeyCode> held =
            new System.Collections.Generic.HashSet<KeyCode>();

        private void OnGUI()
        {
            Event e = Event.current;
            if (e == null || e.keyCode == KeyCode.None) return;

            if (e.type == EventType.KeyUp)
            {
                held.Remove(e.keyCode);
                return;
            }

            if (e.type != EventType.KeyDown || !held.Add(e.keyCode)) return;
            if (e.control || e.command || e.alt) return;

            int k = (int)e.keyCode;
            bool typingKey =
                (k >= (int)KeyCode.A && k <= (int)KeyCode.Z) ||
                (k >= (int)KeyCode.Alpha0 && k <= (int)KeyCode.Alpha9) ||
                (k >= (int)KeyCode.Keypad0 && k <= (int)KeyCode.KeypadEquals) ||
                (k >= 32 && k <= 64) || (k >= 91 && k <= 96);

            if (typingKey) Typed?.Invoke(1);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) held.Clear();
        }

        private void OnDisable() => held.Clear();

#elif UNITY_ANDROID || UNITY_IOS
        private bool paused;
        private bool running;
        private long credited;

#if UNITY_ANDROID
        private const string ActivityPermission =
            "android.permission.ACTIVITY_RECOGNITION";

        private AndroidJavaClass bridge;
        private bool requested;

        private bool NeedsPermission()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                return version.GetStatic<int>("SDK_INT") >= 29 &&
                    !Permission.HasUserAuthorizedPermission(ActivityPermission);
        }
#else
        [DllImport("__Internal")] private static extern bool TH_StartSteps();
        [DllImport("__Internal")] private static extern long TH_ReadSteps();
        [DllImport("__Internal")] private static extern void TH_StopSteps();
#endif

        private bool attempted;

        private void Update()
        {
            if (paused) return;

            if (!running)
            {
                if (attempted) return;
#if UNITY_ANDROID
                if (NeedsPermission())
                {
                    if (!requested)
                    {
                        requested = true;
                        Permission.RequestUserPermission(ActivityPermission);
                    }
                    return;
                }

                attempted = true;
                if (bridge == null)
                    bridge = new AndroidJavaClass("com.typinghero.StepBridge");

                using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
                    running = bridge.CallStatic<bool>("start", activity);
#else
                attempted = true;
                running = TH_StartSteps();
#endif
                credited = 0;
            }

            if (running) Collect();
        }

        private void Collect()
        {
#if UNITY_ANDROID
            long total = bridge.CallStatic<long>("read");
#else
            long total = TH_ReadSteps();
#endif
            if (total <= credited) return;
            int delta = (int)Math.Min(total - credited, int.MaxValue);
            credited += delta;
            Stepped?.Invoke(delta);
        }

        private void StopTracking()
        {
            if (running)
            {
                Collect();
#if UNITY_ANDROID
                bridge.CallStatic("stop");
#else
                TH_StopSteps();
#endif
            }

            running = false;
            attempted = false;
            credited = 0;
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (value) StopTracking();
        }

        private void OnDisable() => StopTracking();

#if UNITY_ANDROID
        private void OnDestroy() => bridge?.Dispose();
#endif
#endif
    }
}
