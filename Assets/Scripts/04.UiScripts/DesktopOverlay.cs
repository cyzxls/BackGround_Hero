using UnityEngine;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
#endif

namespace TypingHero
{
    public sealed class DesktopOverlay : MonoBehaviour
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        static extern int GetStyle(IntPtr w, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        static extern int SetStyle(IntPtr w, int index, int value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(
            IntPtr w, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(
            IntPtr w, IntPtr after, int x, int y, int width, int height, uint flags);

        void Start()
        {
            Application.runInBackground = true;
            var w = GetActiveWindow();
            if (w == IntPtr.Zero) { Debug.LogWarning("게임 창을 찾지 못했습니다."); return; }

            SetStyle(w, -16, GetStyle(w, -16) & ~0x00CF0000); // 제목줄·테두리 제거
            SetStyle(w, -20, GetStyle(w, -20) | 0x00080000); // layered window
            SetLayeredWindowAttributes(w, 0x00FF00FF, 255, 1); // 마젠타만 투명
            SetWindowPos(w, new IntPtr(-1), 0, 0, 0, 0, 0x0037); // 항상 위
        }
#endif
    }
}
