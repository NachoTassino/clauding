// What the terrain shaders share: the surveyed cells and the warped outline drawn from them. All positions are in cells.
#include "UnityCG.cginc"

sampler2D _Cells, _Shape, _Flow, _Noise, _Spread, _LightTex;
float4 _Data, _SpreadRect, _View, _Centre, _Tint, _Lines, _Ambient;
float4 _MatCol[64], _Lamp[16], _LampCol[16], _Actor[12], _DecorCol[32];     // _DecorCol: rgb, w = glow
int _Lamps, _Actors;
float _CellSize, _Depth, _Now, _Surface, _Deck;
float4 _Core;            // xy: a planetoid's core (cells); z: 1 on a planetoid, 0 in a flat level. _Surface is then a radius

// height above the open surface: up the y axis in a flat level, out from the core on a planetoid
float Rise(float2 p) { return _Core.z > .5 ? length(p - _Core.xy) - _Surface : p.y - _Surface; }
// distance along the horizon: x in a flat level, arc length round the core on a planetoid
float Along(float2 p) { return _Core.z > .5 ? atan2(p.y - _Core.y, p.x - _Core.x) * _Surface : p.x; }
float2 Upward(float2 p) { return _Core.z > .5 ? normalize(p - _Core.xy + 1e-4) : float2(0, 1); }
// the grid step nearest to up
float2 UpCell(float2 p) { float2 u = Upward(p); return abs(u.x) > abs(u.y) ? float2(sign(u.x), 0) : float2(0, sign(u.y)); }

#define FRONT 1.012        // the front face sits a touch towards the viewer...
#define BACK  .925         // ...and the sides run this far back, towards the middle of the screen

float4 Noise(float2 uv) { return tex2Dlod(_Noise, float4(uv, 0, 0)); }
float4 Shape(float2 q) { return tex2Dlod(_Shape, float4((q - _Data.xy) / _Data.zw, 0, 0)); }
float4 Cell(float2 q) { return tex2Dlod(_Cells, float4((floor(q - _Data.xy) + .5) / _Data.zw, 0, 0)) * 255; }
float Hash(float2 q) { return frac(sin(dot(q, float2(12.9898, 78.233))) * 43758.5453); }

// pushes the outline about, so rock has ragged edges instead of cell steps
float2 Warp(float2 q) {
  float2 a = float2(Noise(q / 97).r, Noise(q / 97 + .37).r) - .5;
  float2 b = float2(Noise(q / 31).g, Noise(q / 31 + .61).g) - .4;
  return (a * 3 + b * 1.6) * (1 - .88 * _Deck);          // the deck is machined, not rock
}
float SolidAt(float2 q) { return Shape(q + Warp(q)).r; }

// on the screen plane p, the point of the front face seen there
float2 Face(float2 p, float s) { return _Centre.xy + (p - _Centre.xy) / s; }

// cells below the open top of whatever is at w, continuous across a cell
float Below(float2 w) { return Cell(w).b + 1 - frac(w.y - _Data.y); }

float2 LiquidWarp(float2 p) {
  return float2((Noise(p / 40 + float2(_Now * .03, 0)).r - .5) * 1.6,
                sin(p.x * .22 + _Now * 2.6) * .35 + (Noise(float2(p.x / 26 - _Now * .12, _Now * .05)).r - .5) * 1.4);
}
