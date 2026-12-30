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
    public const uint Quit = 0x100, KeyDown = 0x300, KeyUp = 0x301, Motion = 0x400, ButtonDown = 0x401, ButtonUp = 0x402, Wheel = 0x403, FocusLost = 0x20F, DeviceReset = 0x2001, DeviceLost = 0x2002;
    public const uint Rgba = 0x16762004;      // SDL_PIXELFORMAT_ABGR8888: r, g, b, a in memory

    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_Init(uint flags);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_GetError();
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_CreateWindow([MarshalAs(UnmanagedType.LPUTF8Str)] string title, int w, int h, ulong flags);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_CreateRenderer(IntPtr window, IntPtr name);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_GetRendererName(IntPtr r);
    [DllImport(L, CallingConvention = C)] public static extern void SDL_DestroyRenderer(IntPtr r);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetWindowFullscreen(IntPtr w, [MarshalAs(UnmanagedType.I1)] bool on);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetWindowMinimumSize(IntPtr w, int x, int y);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetWindowIcon(IntPtr w, Surface* icon);
    [DllImport(L, CallingConvention = C)] public static extern Surface* SDL_CreateSurfaceFrom(int w, int h, uint format, IntPtr pixels, int pitch);
    [DllImport(L, CallingConvention = C)] public static extern Surface* SDL_LoadPNG([MarshalAs(UnmanagedType.LPUTF8Str)] string file);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_ShowSimpleMessageBox(uint flags, [MarshalAs(UnmanagedType.LPUTF8Str)] string title, [MarshalAs(UnmanagedType.LPUTF8Str)] string says, IntPtr w);
    [DllImport(L, CallingConvention = C)] public static extern uint SDL_GetKeyFromScancode(uint scancode, ushort mod, [MarshalAs(UnmanagedType.I1)] bool typed);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_GetKeyName(uint key);
    // sound
    [StructLayout(LayoutKind.Sequential)] public struct Spec { public uint format; public int channels, freq; }
    public const uint F32 = 0x8120, Speakers = 0xFFFFFFFF;
    [UnmanagedFunctionPointer(C)] public delegate void Wants(IntPtr data, IntPtr stream, int more, int total);
    [DllImport(L, CallingConvention = C)] public static extern IntPtr SDL_OpenAudioDeviceStream(uint device, ref Spec spec, Wants wants, IntPtr data);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_ResumeAudioStreamDevice(IntPtr stream);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_PutAudioStreamData(IntPtr stream, void* data, int length);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_LoadWAV([MarshalAs(UnmanagedType.LPUTF8Str)] string file, out Spec spec, out IntPtr data, out uint length);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_ConvertAudioSamples(ref Spec from, IntPtr data, int length, ref Spec to, out IntPtr made, out int size);
    [DllImport(L, CallingConvention = C)] public static extern void SDL_free(IntPtr p);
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
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_SetRenderDrawBlendMode(IntPtr r, uint mode);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RenderLine(IntPtr r, float x1, float y1, float x2, float y2);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] public static extern bool SDL_RenderFillRect(IntPtr r, ref FRect to);
    public static string Error => Marshal.PtrToStringUTF8(SDL_GetError());
}
