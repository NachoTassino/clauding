using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;

// Pictures, and what is laid on the window with them: boxes, icons and words
namespace Engine
{
    public enum TextureFormat { RGBA32 } public enum RenderTextureFormat { ARGB32 } public enum FilterMode { Point, Bilinear } public enum TextureWrapMode { Clamp, Repeat }

    public abstract class Texture : Object
    {
        public int width, height; public FilterMode filterMode = FilterMode.Bilinear; public TextureWrapMode wrapMode;
        internal Color32[] pixels; internal bool changed = true; internal int first, until, low, top; IntPtr made; int era;      // the rows go from the bottom up
        protected Texture(int w, int h) { width = w; height = h; pixels = new Color32[w * h]; }
        internal unsafe IntPtr Ready()
        {
            if (era != Window.era) { era = Window.era; made = IntPtr.Zero; }      // the card was lost, and all that was in it
            if (made == IntPtr.Zero) { made = Sdl.SDL_CreateTexture(Window.renderer, Sdl.Rgba, 1, width, height); if (made == IntPtr.Zero) throw new Exception("no texture: " + Sdl.Error); Sdl.SDL_SetTextureScaleMode(made, filterMode == FilterMode.Point ? 0 : 1); Sdl.SDL_SetTextureBlendMode(made, 1); changed = true; }
            if (changed) { var part = new Sdl.IRect { x = first, y = low, w = (until == 0 ? width : until) - first, h = (top == 0 ? height : top) - low }; fixed (Color32* p = pixels) if (!Card.Update(made, p + low * width + first, part, width, part.w == width && part.h == height)) Sdl.SDL_UpdateTexture(made, (IntPtr)(&part), p + low * width + first, width * 4); changed = false; }
            return made;
        }
        internal void Free() { if (made != IntPtr.Zero && era == Window.era) Sdl.SDL_DestroyTexture(made); made = IntPtr.Zero; }
    }

    public class RenderTexture : Texture { public static RenderTexture active; public RenderTexture(int w, int h, int _, RenderTextureFormat __) : base(w, h) { } }

    public class Texture2D : Texture
    {
        public Texture2D(int w, int h, TextureFormat _ = TextureFormat.RGBA32, bool __ = false) : base(w, h) { }
        public void SetPixel(int x, int y, Color c) => pixels[y * width + x] = c;
        public Color GetPixel(int x, int y) => pixels[Math.Clamp(y, 0, height - 1) * width + Math.Clamp(x, 0, width - 1)];
        public void SetPixels32(Color32[] from) => Array.Copy(from, pixels, pixels.Length);
        public Color32[] GetPixels32() => (Color32[])pixels.Clone();
        public void Apply(bool _ = true) => changed = true;
        // these very pixels from now on, not a copy; and only those columns of them, when no others are seen
        public void Show(Color32[] own, int from, int to) => Show(own, width, height, from, to, 0, height);
        public void Show(Color32[] own, int w, int h, int from, int to, int low, int top) { if (w != width || h != height) { Free(); (width, height) = (w, h); } pixels = own; first = from; until = to; (this.low, this.top) = (low, top); changed = true; }
        public void ReadPixels(Rect r, int x, int y) => Array.Copy(RenderTexture.active.pixels, pixels, pixels.Length);

        // null when there is no such picture
        public static unsafe Texture2D Load(string file)
        {
            if (!System.IO.File.Exists(file)) return null; var raw = Sdl.SDL_LoadPNG(file); if (raw == null) return null; var s = Sdl.SDL_ConvertSurface(raw, Sdl.Rgba); Sdl.SDL_DestroySurface(raw); if (s == null) return null;
            var t = new Texture2D(s->w, s->h); for (int y = 0; y < s->h; y++) new ReadOnlySpan<Color32>((byte*)s->pixels + (s->h - 1 - y) * s->pitch, s->w).CopyTo(t.pixels.AsSpan(y * s->w)); Sdl.SDL_DestroySurface(s); return t;
        }

        public byte[] EncodeToPNG()
        {
            var raw = new byte[(width * 4 + 1) * height]; for (int y = 0; y < height; y++) MemoryMarshal.AsBytes(pixels.AsSpan((height - 1 - y) * width, width)).CopyTo(raw.AsSpan(y * (width * 4 + 1) + 1));
            var packed = new MemoryStream(); using (var z = new ZLibStream(packed, CompressionLevel.Fastest, true)) z.Write(raw);
            var file = new MemoryStream(); file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            byte[] Four(uint v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            void Piece(string kind, byte[] data)
            {
                var all = new byte[4 + data.Length]; for (int i = 0; i < 4; i++) all[i] = (byte)kind[i]; data.CopyTo(all, 4); uint crc = uint.MaxValue;
                foreach (byte b in all) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? crc >> 1 ^ 0xEDB88320 : crc >> 1; }
                file.Write(Four((uint)data.Length)); file.Write(all); file.Write(Four(~crc));
            }
            // (of few colours: a list of them and one byte each, a tenth of the size; nothing at all is one of them)
            var few = new Dictionary<int, byte>(); foreach (var c in pixels) { int k = c.r | c.g << 8 | c.b << 16 | c.a << 24; if (c.a != 255 && k != 0 || !few.ContainsKey(k) && few.Count == 256) { few = null; break; } if (!few.ContainsKey(k)) few[k] = (byte)few.Count; }
            if (few != null)
            {
                var one = new byte[(width + 1) * height]; for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) { var c = pixels[(height - 1 - y) * width + x]; one[y * (width + 1) + 1 + x] = few[c.r | c.g << 8 | c.b << 16 | c.a << 24]; }
                var list = new byte[few.Count * 3]; foreach (var e in few) { list[e.Value * 3] = (byte)e.Key; list[e.Value * 3 + 1] = (byte)(e.Key >> 8); list[e.Value * 3 + 2] = (byte)(e.Key >> 16); }
                var small = new MemoryStream(); using (var z = new ZLibStream(small, CompressionLevel.SmallestSize, true)) z.Write(one); var start = new MemoryStream(); start.Write(Four((uint)width)); start.Write(Four((uint)height)); start.Write(new byte[] { 8, 3, 0, 0, 0 }); Piece("IHDR", start.ToArray()); Piece("PLTE", list); if (few.TryGetValue(0, out byte none)) { var seen = new byte[none + 1]; Array.Fill(seen, (byte)255); seen[none] = 0; Piece("tRNS", seen); } Piece("IDAT", small.ToArray()); Piece("IEND", new byte[0]); return file.ToArray();
            }
            var head = new MemoryStream(); head.Write(Four((uint)width)); head.Write(Four((uint)height)); head.Write(new byte[] { 8, 6, 0, 0, 0 });
            Piece("IHDR", head.ToArray()); Piece("IDAT", packed.ToArray()); Piece("IEND", new byte[0]); return file.ToArray();
        }
    }

    public static class ScreenCapture
    {
        public static unsafe Texture2D CaptureScreenshotAsTexture()
        {
            var shot = new Texture2D(Screen.width, Screen.height); if (Window.renderer == IntPtr.Zero) return shot;
            var raw = Sdl.SDL_RenderReadPixels(Window.renderer, IntPtr.Zero); var s = Sdl.SDL_ConvertSurface(raw, Sdl.Rgba);
            for (int y = 0; y < Math.Min(s->h, shot.height); y++) new Span<Color32>((byte*)s->pixels + y * s->pitch, Math.Min(s->w, shot.width)).CopyTo(shot.pixels.AsSpan((shot.height - 1 - y) * shot.width));
            Sdl.SDL_DestroySurface(s); Sdl.SDL_DestroySurface(raw); return shot;
        }
    }

    public static class Screen { public static int width = 1280, height = 726; public static void SetResolution(int w, int h, bool _) => Window.Resize(w, h); public static bool fullScreen { get => Window.full; set => Window.Fill(value); } }
    public class Display { public static readonly Display main = new Display(); public int systemWidth => Window.Desk.w; public int systemHeight => Window.Desk.h; }

    public enum EventType { Repaint } public class Event { public static readonly Event current = new Event(); public EventType type => EventType.Repaint; }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold }
    public class RectOffset { }
    public class GUIContent { internal readonly string text; public GUIContent(string t) => text = t; }
    public class GUIStyleState { public Color textColor = Color.white; }
    public class GUIStyle
    {
        public int fontSize = 13; public RectOffset padding; public TextAnchor alignment; public bool wordWrap; public FontStyle fontStyle; public GUIStyleState normal = new GUIStyleState();
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { fontSize = o.fontSize; alignment = o.alignment; fontStyle = o.fontStyle; }
        public Vector2 CalcSize(GUIContent c) => Words.Size(c.text, fontSize, fontStyle == FontStyle.Bold);
    }
    public class GUISkin { public readonly GUIStyle label = new GUIStyle(); }

    public static class GUI
    {
        public static Matrix4x4 matrix = Matrix4x4.identity; public static Color color = Color.white; public static readonly GUISkin skin = new GUISkin();
        static Vector2 shift;                       // of what is clipped
        internal static Sdl.FRect On(Rect r) { var a = matrix.MultiplyPoint3x4(new Vector3(r.x + shift.x, r.y + shift.y)); return new Sdl.FRect { x = a.x, y = a.y, w = r.width * matrix.a.x, h = r.height * matrix.b.y }; }

        // straight on the window, in its pixels
        static void Ink(Color c) { Sdl.SDL_SetRenderDrawBlendMode(Window.renderer, 1); Sdl.SDL_SetRenderDrawColor(Window.renderer, (byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(Mathf.Clamp01(c.a) * 255)); }
        public static void Line(Vector2 a, Vector2 b, Color c) { if (Window.renderer == IntPtr.Zero) return; Ink(c); Sdl.SDL_RenderLine(Window.renderer, a.x, a.y, b.x, b.y); }
        public static void Fill(Rect r, Color c) { if (Window.renderer == IntPtr.Zero) return; Ink(c); var to = new Sdl.FRect { x = r.x, y = r.y, w = r.width, h = r.height }; Sdl.SDL_RenderFillRect(Window.renderer, ref to); }

        public static void DrawTexture(Rect at, Texture t) => Lay(On(at), t, color);
        // only a part of it, in its own pixels from the bottom left
        public static unsafe void DrawPart(Rect at, Texture t, int x, int y, int w, int h) { var part = new Sdl.FRect { x = x, y = y, w = w, h = h }; Lay(On(at), t, color, (IntPtr)(&part)); }
        static void Lay(Sdl.FRect to, Texture t, Color c, IntPtr part = default)
        {
            if (to.w == 0 || to.h == 0 || Window.renderer == IntPtr.Zero) return; var made = t.Ready();
            Sdl.SDL_SetTextureColorModFloat(made, c.r, c.g, c.b); Sdl.SDL_SetTextureAlphaModFloat(made, c.a); Sdl.SDL_RenderTextureRotated(Window.renderer, made, part, ref to, 0, IntPtr.Zero, 2);
        }

        // the letters are made at the size they are seen at, not stretched
        public static void Label(Rect at, string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return;
            var box = On(at); var t = Words.Picture(text, Math.Max(1, (int)MathF.Round(style.fontSize * matrix.b.y)), style.fontStyle == FontStyle.Bold); int across = (int)style.alignment % 3, down = (int)style.alignment / 3;
            Lay(new Sdl.FRect { x = MathF.Round(box.x + (box.w - t.width) * across / 2), y = MathF.Round(box.y + (box.h - t.height) * down / 2), w = t.width, h = t.height }, t, style.normal.textColor * color);
        }

        public static unsafe void BeginClip(Rect r) { var c = On(r); int x = Math.Max(0, (int)c.x), y = Math.Max(0, (int)c.y); var i = new Sdl.IRect { x = x, y = y, w = Math.Max(0, Math.Min(Screen.width, (int)(c.x + c.w)) - x), h = Math.Max(0, Math.Min(Screen.height, (int)(c.y + c.h)) - y) }; Sdl.SDL_SetRenderClipRect(Window.renderer, &i); shift = new Vector2(r.x, r.y); }
        public static unsafe void EndClip() { Sdl.SDL_SetRenderClipRect(Window.renderer, null); shift = default; }
    }

    public static class Graphics
    {
        static Texture2D made;
        // the model over the room: hard pixels, a dark line one cell wide round it, and over both the liquid it is in
        public static void DrawTexture(Rect at, RenderTexture model, Material with, bool over = false)      // over: head down
        {
            int w = model.width, h = model.height; made ??= new Texture2D(w, h) { filterMode = FilterMode.Point }; bool other = false; var line = new Color(.03f, .025f, .045f); int Row(int y) => over ? h - 1 - y : y; bool There(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && model.pixels[Row(y) * w + x].a > 127;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x; bool on = There(x, y); if (!on && !There(x + 1, y) && !There(x - 1, y) && !There(x, y + 1) && !There(x, y - 1)) { other |= made.pixels[i].a != 0; made.pixels[i] = default; continue; }
                    Color veil = with.veil.pixels[i], c = Color.Lerp(on ? model.pixels[Row(y) * w + x] : line, veil, veil.a); c.a = 1; Color32 now = c; if (!now.Equals(made.pixels[i])) { made.pixels[i] = now; other = true; }
                }
            if (other) made.Apply(); GUI.DrawTexture(at, made);
        }
    }

    // Words, drawn by Windows with one of its own letters and kept as pictures
    // shortcut: Windows only, take the letters from a file of ours when it is to run elsewhere or to have its own look
    static unsafe class Words
    {
        const string G = "gdi32"; [StructLayout(LayoutKind.Sequential)] struct Extent { public int w, h; } [StructLayout(LayoutKind.Sequential)] struct Info { public int size, w, h; public short planes, bits; public int packed, bytes, a, b, c, d; }
        [DllImport(G)] static extern IntPtr CreateCompatibleDC(IntPtr dc); [DllImport(G)] static extern IntPtr SelectObject(IntPtr dc, IntPtr o); [DllImport(G)] static extern bool DeleteObject(IntPtr o);
        [DllImport(G, CharSet = CharSet.Unicode)] static extern IntPtr CreateFontW(int h, int w, int e, int o, int weight, int i, int u, int s, int set, int outp, int clip, int quality, int pitch, string face);
        [DllImport(G, CharSet = CharSet.Unicode)] static extern bool GetTextExtentPoint32W(IntPtr dc, string s, int n, out Extent e); [DllImport(G, CharSet = CharSet.Unicode)] static extern bool TextOutW(IntPtr dc, int x, int y, string s, int n);
        [DllImport(G)] static extern IntPtr CreateDIBSection(IntPtr dc, ref Info i, uint use, out byte* bits, IntPtr s, uint o); [DllImport(G)] static extern uint SetTextColor(IntPtr dc, uint c); [DllImport(G)] static extern int SetBkMode(IntPtr dc, int m); [DllImport(G)] static extern bool GdiFlush();
        static readonly IntPtr dc = CreateCompatibleDC(IntPtr.Zero); static readonly Dictionary<(int, bool), IntPtr> fonts = new Dictionary<(int, bool), IntPtr>(); static readonly Dictionary<(string, int, bool), (Texture2D t, long used)> made = new Dictionary<(string, int, bool), (Texture2D, long)>(); static long uses;
        const int Most = 600, Fine = 4;       // drawn so many times larger and brought down: at their own size Windows moves the letters to whole pixels, and small ones crowd

        static Extent Measure(string text, int size, bool bold) { if (!fonts.TryGetValue((size, bold), out var f)) fonts[(size, bold)] = f = CreateFontW(-size * Fine, 0, 0, 0, bold ? 700 : 400, 0, 0, 0, 1, 0, 0, 4, 0, "Arial"); SelectObject(dc, f); GetTextExtentPoint32W(dc, text, text.Length, out var e); return e; }
        // (every word on the screen goes by here, and is said in the language chosen)
        public static Vector2 Size(string text, int size, bool bold) => Extents(Lang.Of(text), size, bold);
        static Vector2 Extents(string text, int size, bool bold) { var e = Measure(text, size, bold); return new Vector2(MathF.Ceiling(e.w / (float)Fine), MathF.Ceiling(e.h / (float)Fine)); }
        public static Texture2D Picture(string text, int size, bool bold)
        {
            text = Lang.Of(text); if (made.TryGetValue((text, size, bold), out var had)) { made[(text, size, bold)] = (had.t, ++uses); return had.t; }
            // (with no more room, the one not seen for longest goes: all of them at once were made again in one picture, and it stopped for an instant)
            if (made.Count >= Most) { var old = made.MinBy(o => o.Value.used); old.Value.t.Free(); made.Remove(old.Key); }
            var e = Extents(text, size, bold); int W = Math.Max(1, (int)e.x + 1), H = Math.Max(1, (int)e.y), w = W * Fine, h = H * Fine; var info = new Info { size = 40, w = w, h = h, planes = 1, bits = 32 };
            var sheet = CreateDIBSection(dc, ref info, 0, out var bits, IntPtr.Zero, 0); var before = SelectObject(dc, sheet); SetTextColor(dc, 0xffffff); SetBkMode(dc, 1); TextOutW(dc, 0, 0, text, text.Length); GdiFlush();
            var t = new Texture2D(W, H) { filterMode = FilterMode.Point };
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { int sum = 0; for (int v = 0; v < Fine; v++) for (int u = 0; u < Fine; u++) sum += bits[((y * Fine + v) * w + x * Fine + u) * 4 + 1]; t.pixels[y * W + x] = new Color32(255, 255, 255, (byte)Math.Min(255, sum * 1.25f / (Fine * Fine))); }
            SelectObject(dc, before); DeleteObject(sheet); made[(text, size, bold)] = (t, ++uses); return t;
        }
    }
}
