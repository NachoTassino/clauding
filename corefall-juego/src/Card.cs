using System;
using System.IO;
using System.Runtime.InteropServices;
using Engine;

// The room put together by the graphics card, where there is one that can: Direct3D 12, by way of SDL's own drawing. It is given what the room is made of, what he
// sees of it and what light falls on it, and it does for every cell at once what Backdrop and Sight do one by one (art/shaders/room.hlsl). Where there is none, or
// it fails, nothing changes but who does the work: they do it. The picture is the same
// shortcut: Windows only, as its shader is compiled for Direct3D; for Linux it would have to be SPIR-V too
static unsafe class Card
{
    const string L = "SDL3"; const CallingConvention C = CallingConvention.Cdecl;
    [StructLayout(LayoutKind.Sequential)] struct ShaderInfo { public nuint size; public byte* code; public byte* entry; public uint format; public int stage; public uint samplers, textures, buffers, uniforms; public uint props; }
    [StructLayout(LayoutKind.Sequential)] struct SamplerInfo { public int min, mag, mip, u, v, w; public float bias, anisotropy; public int compare; public float low, high; public byte a, b, c, d; public uint props; }
    [StructLayout(LayoutKind.Sequential)] struct Bound { public IntPtr texture, sampler; }
    [StructLayout(LayoutKind.Sequential)] struct StateInfo { public IntPtr shader; public int samplers; public Bound* bound; public int textures; public IntPtr a; public int buffers; public IntPtr b; public uint props; }
    [DllImport(L, CallingConvention = C)] static extern uint SDL_CreateProperties();
    [DllImport(L, CallingConvention = C)] static extern void SDL_DestroyProperties(uint p);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SetBooleanProperty(uint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.I1)] bool v);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SetStringProperty(uint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string v);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_GetPointerProperty(uint p, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, IntPtr none);
    [DllImport(L, CallingConvention = C)] static extern uint SDL_GetTextureProperties(IntPtr t);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPUDeviceWithProperties(uint p);
    [DllImport(L, CallingConvention = C)] static extern void SDL_DestroyGPUDevice(IntPtr d);
    [DllImport(L, CallingConvention = C)] static extern void SDL_ReleaseGPUShader(IntPtr d, IntPtr s);
    [DllImport(L, CallingConvention = C)] static extern void SDL_ReleaseGPUSampler(IntPtr d, IntPtr s);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPURenderer(IntPtr device, IntPtr window);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPUShader(IntPtr device, ref ShaderInfo i);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPUSampler(IntPtr device, ref SamplerInfo i);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPURenderState(IntPtr renderer, ref StateInfo i);
    [DllImport(L, CallingConvention = C)] static extern void SDL_DestroyGPURenderState(IntPtr s);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SetGPURenderStateFragmentUniforms(IntPtr s, uint slot, void* data, uint length);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SetGPURenderState(IntPtr renderer, IntPtr s);
    [StructLayout(LayoutKind.Sequential)] struct BufferInfo { public int usage; public uint size, props; }
    [StructLayout(LayoutKind.Sequential)] struct From { public IntPtr buffer; public uint at, across, rows; }
    [StructLayout(LayoutKind.Sequential)] struct Region { public IntPtr texture; public uint mip, layer, x, y, z, w, h, d; }
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_CreateGPUTransferBuffer(IntPtr device, ref BufferInfo i);
    [DllImport(L, CallingConvention = C)] static extern void SDL_ReleaseGPUTransferBuffer(IntPtr device, IntPtr b);
    [DllImport(L, CallingConvention = C)] static extern byte* SDL_MapGPUTransferBuffer(IntPtr device, IntPtr b, [MarshalAs(UnmanagedType.I1)] bool cycle);
    [DllImport(L, CallingConvention = C)] static extern void SDL_UnmapGPUTransferBuffer(IntPtr device, IntPtr b);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_AcquireGPUCommandBuffer(IntPtr device);
    [DllImport(L, CallingConvention = C)] static extern IntPtr SDL_BeginGPUCopyPass(IntPtr commands);
    [DllImport(L, CallingConvention = C)] static extern void SDL_UploadToGPUTexture(IntPtr pass, ref From from, ref Region to, [MarshalAs(UnmanagedType.I1)] bool cycle);
    [DllImport(L, CallingConvention = C)] static extern void SDL_EndGPUCopyPass(IntPtr pass);
    [DllImport(L, CallingConvention = C)] [return: MarshalAs(UnmanagedType.I1)] static extern bool SDL_SubmitGPUCommandBuffer(IntPtr commands);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Makes(ref Guid what, ref Guid of, out IntPtr made); [StructLayout(LayoutKind.Sequential)] struct Text { public byte* at; public nuint size; public uint code; }

    public static bool able, turned;                    // there is one that can; and that it is another who draws from now on
    public static bool on;                              // it is the card that puts the room together
    static IntPtr device, shader, sampler, state; static int wide, high;       // of the textures of the room: a little larger than what is seen
    enum T { Room, Mask, Over, Lamps, Layer, Colours = 12, Air, All } static readonly IntPtr[] made = new IntPtr[(int)T.All]; static readonly (int w, int h, bool bytes)[] sizes = new (int, int, bool)[(int)T.All]; static bool stale; static IntPtr carrier, porter; static uint carries, ports;
    const uint Bytes = 0x13000801;                      // SDL_PIXELFORMAT_INDEX8

    // what draws on that window with it; nothing when it cannot
    public static IntPtr Renderer(IntPtr window)
    {
        Gone(); string file = Path.Combine(AppContext.BaseDirectory, "art", "shaders", "room.dxil"); if (!OperatingSystem.IsWindows() || !File.Exists(file)) return IntPtr.Zero;
        uint p = SDL_CreateProperties(); foreach (var s in new[] { "shaders.dxil", "d3d12.allowtier1resourcebinding" }) SDL_SetBooleanProperty(p, "SDL.gpu.device.create." + s, true); SDL_SetStringProperty(p, "SDL.gpu.device.create.name", "direct3d12"); SDL_SetBooleanProperty(p, "SDL.gpu.device.create.debugmode", false);      // (it is on if nothing is said, and stops the game for a window that has just changed size)
       
        device = SDL_CreateGPUDeviceWithProperties(p); SDL_DestroyProperties(p); if (device == IntPtr.Zero) return No("device"); var renderer = SDL_CreateGPURenderer(device, window); if (renderer == IntPtr.Zero) { No("drawing"); Gone(); return IntPtr.Zero; }
        var code = File.ReadAllBytes(file); var name = "main\0"u8; fixed (byte* c = code) fixed (byte* e = name) { var i = new ShaderInfo { size = (nuint)code.Length, code = c, entry = e, format = 8, stage = 1, samplers = (uint)T.All, uniforms = 1 }; shader = SDL_CreateGPUShader(device, ref i); }
        var how = new SamplerInfo { u = 2, v = 2, w = 2 }; sampler = SDL_CreateGPUSampler(device, ref how); if (shader == IntPtr.Zero || sampler == IntPtr.Zero) { No("shader"); Let(); Sdl.SDL_DestroyRenderer(renderer); Gone(); return IntPtr.Zero; }
        on = able = true; return renderer;
    }
    static IntPtr No(string what) { Program.Log("the card does not put the room together, no " + what + ": " + Sdl.Error); return IntPtr.Zero; }
    // before the drawing goes, with its textures: what is ours on the card
    public static void Let() { Drop(); if (device == IntPtr.Zero) return; if (carrier != IntPtr.Zero) SDL_ReleaseGPUTransferBuffer(device, carrier); if (porter != IntPtr.Zero) SDL_ReleaseGPUTransferBuffer(device, porter); porter = IntPtr.Zero; ports = 0; if (sampler != IntPtr.Zero) SDL_ReleaseGPUSampler(device, sampler); if (shader != IntPtr.Zero) SDL_ReleaseGPUShader(device, shader); carrier = sampler = shader = IntPtr.Zero; }
    // and after it, the card itself
    public static void Gone() { if (device != IntPtr.Zero) SDL_DestroyGPUDevice(device); device = IntPtr.Zero; on = able = false; state = shader = sampler = IntPtr.Zero; wide = high = 0; carrier = porter = IntPtr.Zero; carries = ports = 0; Array.Clear(made); Array.Clear(sizes); }

    static void Make(T t, int w, int h, bool bytes = false)
    {
        int n = (int)t; if (made[n] != IntPtr.Zero && sizes[n] == (w, h, bytes)) return; if (made[n] != IntPtr.Zero) { Drop(); Sdl.SDL_DestroyTexture(made[n]); }
        made[n] = Sdl.SDL_CreateTexture(Window.renderer, bytes ? Bytes : Sdl.Rgba, 0, w, h); if (made[n] == IntPtr.Zero) throw new InvalidOperationException("no texture of " + w + " x " + h + ": " + Sdl.Error); Sdl.SDL_SetTextureScaleMode(made[n], 0); Sdl.SDL_SetTextureBlendMode(made[n], 0); sizes[n] = (w, h, bytes); stale = true;
    }
    static void Drop() { if (state != IntPtr.Zero) SDL_DestroyGPURenderState(state); state = IntPtr.Zero; }
    static void Fill(T t, void* from, int w, int h, int pitch) { var part = new Sdl.IRect { w = w, h = h }; if (!Sdl.SDL_UpdateTexture(made[(int)t], (IntPtr)(&part), from, pitch)) throw new InvalidOperationException("the card takes no texture: " + Sdl.Error); }

    // What changes in every picture goes in one buffer that is kept, all at once: SDL would make one for each texture each time, and that takes longer than all the rest.
    // Rows of it are of 256 bytes or so many times that, as Direct3D wants them
    static void Send(ReadOnlySpan<(T t, IntPtr from, int w, int h, int row, int bytes)> all)
    {
        uint size = 0; foreach (var a in all) size += (uint)(a.h * Even(a.w, a.bytes) * a.bytes + 511 & ~511); if (size > carries) { if (carrier != IntPtr.Zero) SDL_ReleaseGPUTransferBuffer(device, carrier); var i = new BufferInfo { size = carries = size + size / 4 }; carrier = SDL_CreateGPUTransferBuffer(device, ref i); }
        var to = carrier == IntPtr.Zero ? null : SDL_MapGPUTransferBuffer(device, carrier, true); if (to == null) throw new InvalidOperationException("the card takes nothing: " + Sdl.Error);
        var commands = SDL_AcquireGPUCommandBuffer(device); if (commands == IntPtr.Zero) throw new InvalidOperationException("the card listens to nothing: " + Sdl.Error); uint at = 0; var pass = SDL_BeginGPUCopyPass(commands);
        foreach (var a in all)
        {
            var begin = to + at; var (first, w, h, row, even, bytes) = (a.from, a.w, a.h, a.row, Even(a.w, a.bytes), a.bytes); System.Threading.Tasks.Parallel.For(0, (h + 63) / 64, part => { for (int y = part * 64, end = Math.Min(h, y + 64); y < end; y++) Buffer.MemoryCopy((byte*)first + (long)y * row * bytes, begin + (long)y * even * bytes, w * bytes, w * bytes); });
            var from = new From { buffer = carrier, at = at, across = (uint)even, rows = (uint)a.h }; var region = new Region { texture = Of(a.t), w = (uint)a.w, h = (uint)a.h, d = 1 }; SDL_UploadToGPUTexture(pass, ref from, ref region, true); at += (uint)(a.h * even * bytes + 511 & ~511);
        }
        SDL_UnmapGPUTransferBuffer(device, carrier); SDL_EndGPUCopyPass(pass); if (!SDL_SubmitGPUCommandBuffer(commands)) throw new InvalidOperationException("the card does nothing: " + Sdl.Error);
    }
    // a picture of SDL's own that has changed, in a buffer that is kept as well: it would make one and throw it away each time. `whole`: nothing of what was there stays. False where there is no card that does it
    public static bool Update(IntPtr texture, Color32* from, Sdl.IRect part, int row, bool whole)
    {
        if (device == IntPtr.Zero) return false; if (part.w <= 0 || part.h <= 0) return true; var into = SDL_GetPointerProperty(SDL_GetTextureProperties(texture), "SDL.texture.gpu.texture", IntPtr.Zero); if (into == IntPtr.Zero) return false;
        int even = Even(part.w, 4); uint size = (uint)(even * part.h * 4); if (size > ports) { if (porter != IntPtr.Zero) SDL_ReleaseGPUTransferBuffer(device, porter); var i = new BufferInfo { size = ports = Math.Max(size + size / 4, 65536) }; porter = SDL_CreateGPUTransferBuffer(device, ref i); if (porter == IntPtr.Zero) { ports = 0; return false; } }
        var to = SDL_MapGPUTransferBuffer(device, porter, true); if (to == null) return false; for (int y = 0; y < part.h; y++) Buffer.MemoryCopy(from + y * row, (Color32*)to + y * even, part.w * 4, part.w * 4); SDL_UnmapGPUTransferBuffer(device, porter);
        var commands = SDL_AcquireGPUCommandBuffer(device); if (commands == IntPtr.Zero) return false; var pass = SDL_BeginGPUCopyPass(commands);
        var what = new From { buffer = porter, across = (uint)even, rows = (uint)part.h }; var region = new Region { texture = into, x = (uint)part.x, y = (uint)part.y, w = (uint)part.w, h = (uint)part.h, d = 1 }; SDL_UploadToGPUTexture(pass, ref what, ref region, whole); SDL_EndGPUCopyPass(pass); return SDL_SubmitGPUCommandBuffer(commands);
    }
    static int Even(int w, int bytes) => (w * bytes + 255 & ~255) / bytes;
    static IntPtr Of(T t) => SDL_GetPointerProperty(SDL_GetTextureProperties(made[(int)t]), "SDL.texture.gpu.texture", IntPtr.Zero);

    // how many cells there are to a row of its textures, for that much of the room
    public static int Across(int w) => w + 127 & ~127;
    // the layers of what is behind, and the colours of them all; to be given again when others are chosen
    public static void Layer(int n, int w, int h, byte[] cells, Color32[] whole) { Make(T.Layer + n, w, h, cells != null); fixed (byte* b = cells) fixed (Color32* c = whole) Fill(T.Layer + n, cells != null ? b : (byte*)c, w, h, cells != null ? w : w * 4); }
    public static void Colours(Color32[] all, int w) { Make(T.Colours, w, all.Length / w); fixed (Color32* c = all) Fill(T.Colours, c, w, all.Length / w, w * 4); }

    // what it is made of in this picture: `w` by `h` cells of the room, whose first is `first`; `mask`, by squares of two by two, and `air`, both as Across says, and `lamps`, a point to four cells
    public static void Put(Color32[] room, Color32[] over, int first, int row, int w, int h, Color32[] mask, byte[] air, Color32[] lamps, int points, float[] says)
    {
        if (Across(w) > wide || Across(h) > high || Across(w) * 2 < wide) (wide, high) = (Across(w), Across(h)); Make(T.Room, wide, high); Make(T.Over, wide, high); Make(T.Mask, wide / 2, high / 2); Make(T.Air, wide, high, true); Make(T.Lamps, points, lamps.Length / points); for (int n = 0; n < 8; n++) if (made[(int)T.Layer + n] == IntPtr.Zero) Make(T.Layer + n, 1, 1); if (made[(int)T.Colours] == IntPtr.Zero) Make(T.Colours, 1, 1);
        fixed (byte* e = air) fixed (Color32* a = room, b = over, c = mask, d = lamps)
        {
            Span<(T, IntPtr, int, int, int, int)> all = stackalloc (T, IntPtr, int, int, int, int)[5] { (T.Room, (IntPtr)(a + first), w, h, row, 4), (T.Over, (IntPtr)(b + first), w, h, row, 4), (T.Lamps, (IntPtr)d, points, lamps.Length / points, points, 4), (T.Mask, (IntPtr)c, w / 2, h / 2, Across(w), 4), (T.Air, (IntPtr)e, w, h, Across(w), 1) }; Send(mask != null ? all : all.Slice(0, 3));
        }
        if (stale || state == IntPtr.Zero)
        {
            Drop(); stale = false; var all = stackalloc Bound[(int)T.All - 1]; for (int n = 1; n < (int)T.All; n++) all[n - 1] = new Bound { texture = Of((T)n), sampler = sampler };
            var i = new StateInfo { shader = shader, samplers = (int)T.All - 1, bound = all }; state = SDL_CreateGPURenderState(Window.renderer, ref i); if (state == IntPtr.Zero) throw new InvalidOperationException("the card does not take it: " + Sdl.Error);
        }
        Say(says);
    }
    public static void Say(float[] says) { if (state == IntPtr.Zero) return; says[0] = wide; says[1] = high; fixed (float* s = says) SDL_SetGPURenderStateFragmentUniforms(state, 0, s, (uint)says.Length * 4); }
    public static void Show(Rect to, int w, int h)
    {
        if (state == IntPtr.Zero) return; var at = GUI.On(to); var from = new Sdl.FRect { w = w, h = h }; SDL_SetGPURenderState(Window.renderer, state); Sdl.SDL_RenderTextureRotated(Window.renderer, made[0], (IntPtr)(&from), ref at, 0, IntPtr.Zero, 2); SDL_SetGPURenderState(Window.renderer, IntPtr.Zero);
    }

    // with --shader, once each time room.hlsl is changed: to what the card reads, by dxcompiler.dll, that comes with the Windows SDK, Unity or many others (it is looked for in `by`)
    public static int Compile(string folder, string by)
    {
        by ??= @"C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Data\Tools"; NativeLibrary.TryLoad(Path.Combine(by, "dxil.dll"), out _);      // (that one signs it, or the card would not have it)
        var make = Marshal.GetDelegateForFunctionPointer<Makes>(NativeLibrary.GetExport(NativeLibrary.Load(Path.Combine(by, "dxcompiler.dll")), "DxcCreateInstance"));
        var what = new Guid("73e22d93-e6ce-47f3-b5bf-f0664f39c1b0"); var of = new Guid("228B4687-5A6A-4730-900C-9702B2203F54"); var gives = new Guid("58346CDA-DDE7-4497-9461-6F87AF5E0659"); if (make(ref what, ref of, out var dxc) < 0) { Program.Log("no compiler"); return 1; }
        static void* Slot(IntPtr o, int n) => (*(void***)o)[n];
        var code = File.ReadAllBytes(Path.Combine(folder, "room.hlsl")); var says = new[] { "-E", "main", "-T", "ps_6_0", "-O3" }; var args = stackalloc IntPtr[says.Length]; for (int i = 0; i < says.Length; i++) args[i] = Marshal.StringToHGlobalUni(says[i]);
        IntPtr result, blob; int status; fixed (byte* c = code) { var text = new Text { at = c, size = (nuint)code.Length, code = 65001 }; ((delegate* unmanaged[Stdcall]<IntPtr, Text*, IntPtr*, uint, IntPtr, Guid*, IntPtr*, int>)Slot(dxc, 3))(dxc, &text, args, (uint)says.Length, IntPtr.Zero, &gives, &result); }
        ((delegate* unmanaged[Stdcall]<IntPtr, int*, int>)Slot(result, 3))(result, &status); ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Slot(result, status < 0 ? 5 : 4))(result, &blob);
        var made = new ReadOnlySpan<byte>(((delegate* unmanaged[Stdcall]<IntPtr, void*>)Slot(blob, 3))(blob), (int)((delegate* unmanaged[Stdcall]<IntPtr, nuint>)Slot(blob, 4))(blob)).ToArray();
        if (status < 0) { Program.Log("shader: " + System.Text.Encoding.UTF8.GetString(made)); return 1; } File.WriteAllBytes(Path.Combine(folder, "room.dxil"), made); Program.Log("shader: " + made.Length + " bytes"); return 0;
    }
}
