// The picture of the room put together by the card: what is behind it, in layers, seen where there is nothing (see Backdrop.Deep), and over all of it the
// dark, his torch and what shines (see Sight.Lay). It has to come out as those two do: whoever changes one changes the other.
// After a change: Corefall.exe --shader art/shaders
Texture2D room : register(t0, space2);        // r, g, b and how much hides what is behind, already multiplied by it
Texture2D mask : register(t1, space2);        // of each square of 2 x 2 cells, how much he sees, what his torch lights, how near it is, how well he knows it
Texture2D over_ : register(t2, space2);       // what the dark does not touch
Texture2D lamps : register(t3, space2);       // the light of what shines, a point to four cells, as its square root
Texture2D layers[8] : register(t4, space2);   // each cell a number of its colours, 0 where there is nothing; the seventh, the sky, colours
Texture2D colours : register(t12, space2);    // the colours of each layer, a row to each; and in the ninth, column by column, how ragged the edge of the ground is, and where the ground is
Texture2D airs : register(t13, space2);       // 0 where there is nothing, or an actor
SamplerState s[14] : register(s0, space2);
cbuffer Is : register(b0, space3)
{
    float4 size;        // of the texture; the first cell of the room in it
    float4 view;        // how much of a cell of the layers goes to one of the room; the cell at the bottom left of the window; the row of the ground
    float4 how;         // whether it is dark; whether there are layers; the drift of the dust; the row where the land begins to be hazy
    float4 dust;        // the haze; and whether what is behind goes to the pixel, or by cells as the processor has it
    float4 point_;      // the first point of `lamps`; how many there are in all, both ways, less one
    float4 at[8];       // of each layer: how far along it is, how far up, and how much of the light gets to it
    float4 sizes[8];    // how wide and how tall it is; whether it comes round; and where it begins
    float4 squares;     // how many squares are seen, both ways, less one
};

float3 Lamp(int2 p) { float3 c = lamps.Load(int3(p - int2(point_.xy), 0)).rgb; return c * c; }
float3 Point(int x, int y, float v) { float3 c = lerp(Lamp(int2(x, y)), Lamp(int2(x, y + 1)), v); float most = max(c.r, max(c.g, c.b)); return most < .004 ? 0 : c * (1.05 / sqrt(most)); }
float Bayer(int2 c) { static const float b[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }; return b[(c.y & 3) * 4 + (c.x & 3)]; }
float3 Of(float3 v, float grain) { const float Most = 2.6; float3 i = min(1023, floor(max(0, v) * (1023 / Most))) / 1023; return pow(min(1, floor(pow(i, .6) * 26 + grain / 16) / 26), 1 / .6) * Most; }
float3 Lit(float3 c, float3 by) { return min(255, floor(c * (1 + by) + by * 7)); }
int X(int n, float along, float fine) { return (int)(dust.w > 0 ? floor((fine - view.y) * view.x + at[n].x) : along + floor(at[n].x)) + (int)sizes[n].w; }
float3 Soft(float3 v) { return floor(min(255, min(v, 75 + v * .5))); }

float3 Behind(int2 c, float2 fine, float3 light)
{
    fine = dust.w > 0 ? fine : c; float along = floor((c.x - view.y) * view.x), up = (fine.y - view.z) * view.x; int row[8], raw = 0; int n;
    for (n = 0; n < 8; n++) { int r = (int)(floor(up + at[n].y) + at[n].w), h = (int)sizes[n].y; if (n == 5) raw = r >= h ? -9999 : r; row[n] = n >= 3 && n < 7 && r >= h || n == 6 && r < 0 ? -1 : clamp(r < 0 ? -1 - r : r >= h ? 2 * h - 1 - r : r, 0, h - 1); }
    float4 of_ = colours.Load(int3(c.x, 8, 0)); float ragged = of_.r, ground = floor(of_.g * 255 + .5) * 256 + floor(of_.b * 255 + .5); ground = ground < 1 ? view.w : ground - 16384; bool cave = c.y <= ground - 34 || c.y < ground - 4 - 28 * ragged;
    float3 found = 0; float lit = 1; bool seen = false; [unroll] for (n = 0; n < 6; n++)
    {
        if (seen || (n < 3) != cave || row[n] < 0) continue; int u = clamp(X(n, along, fine.x), 0, (int)sizes[n].x - 1); int i = (int)(layers[n].Load(int3(u, row[n], 0)).r * 255 + .5);
        if (i > 0) { found = colours.Load(int3(i, n, 0)).rgb * 255; lit = at[n].z; seen = true; }
    }
    if (!seen)
    {
        int u = clamp(X(7, along, fine.x), 0, (int)sizes[7].x - 1), i = max(1, (int)(layers[7].Load(int3(u, row[7], 0)).r * 255 + .5)); found = colours.Load(int3(i, 7, 0)).rgb * 255; lit = at[7].z;
        u = X(6, along, fine.x); if (sizes[6].z > 0) u &= (int)sizes[6].x - 1; if (row[6] >= 0 && u >= 0 && u < (int)sizes[6].x) { float4 q = layers[6].Load(int3(u, row[6], 0)); found = lerp(found, q.rgb * 255, q.a); }
        float haze = .5 * exp(-max(0, raw == -9999 ? 300 : raw - how.w + 30) / 46.); found = lerp(found, dust.rgb, haze);
    }
    found = floor(found + .01); return light.r + light.g + light.b > .02 ? Lit(found, light * lit) : found;
}

float4 main(float4 colour : TEXCOORD0, float2 uv : TEXCOORD1) : SV_Target
{
    int2 p = int2(uv * size.xy), c = p + int2(size.zw); float4 r = room.Load(int3(p, 0)); float3 mine = r.rgb * 255;
    float2 w = clamp((c + .5) / 4 - .5, 0, point_.zw - .001); int2 k = int2(w); w -= k;
    if (how.y > 0 && r.a < 1) mine += Behind(c, uv * size.xy + size.zw, lerp(lerp(Lamp(k), Lamp(k + int2(1, 0)), w.x), lerp(Lamp(k + int2(0, 1)), Lamp(k + int2(1, 1)), w.x), w.y)) * (1 - r.a);
    if (how.x > 0)
    {
        float2 q = clamp((p + .5) / 2 - .5, 0, squares.xy); int2 a = min(int2(q), max(0, int2(squares.xy) - 1)), b = min(a + 1, int2(squares.xy)); q -= a;
        float4 m = lerp(lerp(mask.Load(int3(a, 0)), mask.Load(int3(b.x, a.y, 0)), q.x), lerp(mask.Load(int3(a.x, b.y, 0)), mask.Load(int3(b, 0)), q.x), q.y); float see = m.r, torch = m.g * 1.2, near = m.b, seen = m.a, grain = Bayer(c); bool air = airs.Load(int3(p, 0)).r == 0;
        float3 lamp = lerp(Point(k.x, k.y, w.y), Point(k.x + 1, k.y, w.y), w.x); float most = max(lamp.r, max(lamp.g, lamp.b));
        if (seen < .002 && see < .004 && near < .002) mine = 0;
        else
        {
            float plain = Of(max(.6 * seen, .82 * see) + .3 * near, grain).x; torch = torch > 0 ? Of(torch * (air ? 1.35 : 2.3), grain).x : 0;
            float3 by = plain * float3(.82, .95, 1.12) + torch * float3(1.06, 1, .86); if (most > .01) by += Of(lamp, grain) * ((.75 + .25 * min(1, see * 2)) * seen);
            float grey = dot(mine, float3(.3, .5, .2)), whole = .45 + .55 * min(1, see * 2.2 + torch + near + most * 2.4), rest = grey * (1 - whole); by *= mine * whole + rest * float3(.8, .94, 1.12);
            // the dust in the beam, that sinks slowly
            if (air && torch > .02) { float d = torch * 9; if ((uint)(c.x * 374761393 + (c.y + (int)how.z) * 668265263) * 1274126177u >> 16 > 65350u) d += torch * 75; by += d * float3(1, .95, .8); }
            mine = Soft(by);
        }
    }
    float4 o = over_.Load(int3(p, 0)); return float4(floor(mine + .01) / 255 * (1 - o.a) + o.rgb, 1);
}
