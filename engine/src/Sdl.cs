using System;
using System.Runtime.InteropServices;

// What is used of SDL3, as it is in its headers
static unsafe class Sdl
{
    const string L = "SDL3"; const CallingConvention C = CallingConvention.Cdecl;
    [StructLayout(LayoutKind.Sequential)] public struct FRect { public float x, y, w, h; }
    [StructLayout(LayoutKind.Sequential)] public struct IRect { public int x, y, w, h; }
    [StructLayout(LayoutKind.Explicit, Size = 128)] public struct Event
    {
        [FieldOffset(0)] public uint type; [FieldOffset(24)] public uint scancode; [FieldOffset(37)] public byte repeat;      // of a key
        [FieldOffset(24)] public byte button; [FieldOffset(28)] public float x; [FieldOffset(32)] public float y; [FieldOffset(28)] public float wheelY;      // of the mouse
    }
    [StructLayout(LayoutKind.Sequential)] public struct Surface { public uint flags; public uint format; public int w, h, pitch; public IntPtr pixels; }
    public const uint Quit = 0x100, KeyDown = 0x300, KeyUp = 0x301, Motion = 0x400, ButtonDown = 0x401, ButtonUp = 0x402, Wheel = 0x403, FocusLost = 0x20F;
    public const uint Rgba = 0x16762004;      // SDL_PIXELFORMAT_ABGR8888: r, g, b, a in memory

    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_Init(uint flags);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_GetError();
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_CreateWindow([MarshalAs(UnmanagedType.LPUTF8Str)] string title, int w, int h, ulong flags);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_CreateRenderer(IntPtr window, IntPtr name);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_GetRendererName(IntPtr r);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetRenderVSync(IntPtr r, int v);
    [DllImport(L, CallingConvention = C)] public static extern uint SDL_GetPrimaryDisplay();
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetDisplayBounds(uint display, out IRect r);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetWindowSize(IntPtr w, int x, int y);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetWindowPosition(IntPtr w, int x, int y);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_ShowWindow(IntPtr w);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_GetWindowSizeInPixels(IntPtr w, out int x, out int y);
    [DllImport(L, CallingConvention = C)] public static extern float SDL_GetWindowPixelDensity(IntPtr w);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_PollEvent(out Event e);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_PushEvent(ref Event e);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_CreateTexture(IntPtr r, uint format, int access, int w, int h);
    [DllImport(L, CallingConvention = C)] public static extern void SDL_DestroyTexture(IntPtr t);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_UpdateTexture(IntPtr t, IntPtr part, void* pixels, int pitch);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetTextureScaleMode(IntPtr t, int mode);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetTextureBlendMode(IntPtr t, uint mode);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetTextureColorModFloat(IntPtr t, float r, float g, float b);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetTextureAlphaModFloat(IntPtr t, float a);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RenderTextureRotated(IntPtr r, IntPtr t, IntPtr from, ref FRect to, double angle, IntPtr middle, int flip);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetRenderClipRect(IntPtr r, IRect* clip);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetRenderDrawColor(IntPtr r, byte red, byte g, byte b, byte a);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RenderClear(IntPtr r);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RenderPresent(IntPtr r);
    [DllImport(L, CallingConvention = C)] public static extern Surface* SDL_RenderReadPixels(IntPtr r, IntPtr part);
    [DllImport(L, CallingConvention = C)] public static extern Surface* SDL_ConvertSurface(Surface* s, uint format);
    [DllImport(L, CallingConvention = C)] public static extern void SDL_DestroySurface(Surface* s);
    public static string Error => Marshal.PtrToStringUTF8(SDL_GetError());
}
