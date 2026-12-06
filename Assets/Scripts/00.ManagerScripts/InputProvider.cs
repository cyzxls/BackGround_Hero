
using System;
using System.Collections.Generic;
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

        // Windows Editor와 Player의 직렬화 레이아웃 통일
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR

        // 직렬화하지 않음. Windows Player에서 기본 활성화
        [System.NonSerialized]
        private bool backgroundTypingEnabled = true;

        private readonly bool[] wasDown = new bool[256];
        private bool primed;

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        private void Awake()
        {
            // 창이 비활성화되어도 Unity 실행 유지
            Application.runInBackground = true;
            backgroundTypingEnabled = true;
            primed = false;
        }

        public void SetBackgroundTyping(bool enabled)
        {
            backgroundTypingEnabled = enabled;
            primed = false;
            Array.Clear(wasDown, 0, wasDown.Length);
        }

        private void Update()
        {
            if (!backgroundTypingEnabled)
                return;

            int count = 0;

            // Ctrl, Alt, Windows 키 조합은 제외
            bool modifierPressed =
                (GetAsyncKeyState(0x11) & 0x8000) != 0 ||
                (GetAsyncKeyState(0x12) & 0x8000) != 0 ||
                (GetAsyncKeyState(0x5B) & 0x8000) != 0 ||
                (GetAsyncKeyState(0x5C) & 0x8000) != 0;

            // Space, 숫자, 영문 키
            for (int key = 0x20; key <= 0x5A; key++)
            {
                bool validKey =
                    key == 0x20 ||
                    (key >= 0x30 && key <= 0x39) ||
                    (key >= 0x41 && key <= 0x5A);

                if (!validKey)
                    continue;

                bool down = (GetAsyncKeyState(key) & 0x8000) != 0;

                // 새롭게 눌린 순간만 집계
                if (primed && down && !wasDown[key] && !modifierPressed)
                {
                    count++;
                }

                wasDown[key] = down;
            }

            primed = true;

            if (count > 0)
            {
                Typed?.Invoke(count);
            }
        }

        private void OnDisable()
        {
            primed = false;
            Array.Clear(wasDown, 0, wasDown.Length);
        }

#elif UNITY_EDITOR || UNITY_STANDALONE

        private readonly HashSet<KeyCode> held = new HashSet<KeyCode>();

        private void OnGUI()
        {
            Event e = Event.current;
            if (e == null || e.keyCode == KeyCode.None) return;

            if (e.type == EventType.KeyUp)
            {
                held.Remove(e.keyCode);
                return;
            }

            if (e.type != EventType.KeyDown || !held.Add(e.keyCode) ||
                e.control || e.command || e.alt) return;

            int key = (int)e.keyCode;

            bool letter = key >= (int)KeyCode.A && key <= (int)KeyCode.Z;
            bool digit = key >= (int)KeyCode.Alpha0 && key <= (int)KeyCode.Alpha9;
            bool keypad = key >= (int)KeyCode.Keypad0 && key <= (int)KeyCode.KeypadEquals;
            bool printable = e.character != '\0' && !char.IsControl(e.character);

            if (letter || digit || keypad || printable || e.keyCode == KeyCode.Space)
                Typed?.Invoke(1);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) held.Clear();
        }

        private void OnDisable() => held.Clear();

#elif UNITY_ANDROID || UNITY_IOS

        private bool paused, running, attempted;
        private long credited;
        private float nextPoll;

#if UNITY_ANDROID
        private const string ActivityPermission = "android.permission.ACTIVITY_RECOGNITION";
        private AndroidJavaClass bridge;
        private bool requested;

        private bool PermissionReady()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") < 29 ||
                    Permission.HasUserAuthorizedPermission(ActivityPermission)) return true;
            }

            if (!requested)
            {
                requested = true;
                Permission.RequestUserPermission(ActivityPermission);
            }
            return false;
        }

        private bool StartNative()
        {
            if (bridge == null) bridge = new AndroidJavaClass("com.typinghero.StepBridge");
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                return activity != null && bridge.CallStatic<bool>("start", activity);
        }

        private long ReadNative() => bridge.CallStatic<long>("read");
        private void StopNative() => bridge.CallStatic("stop");
        private void OnDestroy() => bridge?.Dispose();

#else
        [DllImport("__Internal", EntryPoint = "TH_StartSteps")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool StartNative();

        [DllImport("__Internal", EntryPoint = "TH_ReadSteps")]
        private static extern long ReadNative();

        [DllImport("__Internal", EntryPoint = "TH_StopSteps")]
        private static extern void StopNative();
#endif

        private void Update()
        {
            if (paused || Time.unscaledTime < nextPoll) return;
            nextPoll = Time.unscaledTime + 0.5f;

            try
            {
                if (!running)
                {
                    if (attempted) return;
#if UNITY_ANDROID
                    if (!PermissionReady()) return;
#endif
                    attempted = true;
                    running = StartNative();
                    if (!running)
                    {
                        Debug.LogWarning("Step counter unavailable on this device.", this);
                        return;
                    }
                    credited = 0;
                }

                Collect();
            }
            catch (Exception error)
            {
                StopTracking(false);
                attempted = true;
                Debug.LogError("Step tracking failed: " + error.Message, this);
            }
        }

        private void Collect()
        {
            long total = ReadNative();
            if (total <= credited) return;

            int delta = (int)Math.Min(total - credited, int.MaxValue);
            credited += delta;
            Stepped?.Invoke(delta);
        }

        private void StopTracking(bool collectLast)
        {
            if (!running) return;
            running = false;

            try
            {
                if (collectLast) Collect();
            }
            finally
            {
                try { StopNative(); }
                finally { credited = 0; }
            }
        }

        private void Suspend()
        {
            try { StopTracking(true); }
            catch (Exception error)
            {
                Debug.LogWarning("Could not finish step tracking: " + error.Message, this);
            }
            attempted = false;
            nextPoll = 0;
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (value) Suspend();
        }

        private void OnDisable() => Suspend();

#endif
    }
}
