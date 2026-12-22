// The terrain, flat like a falling-sand game: every cell one pixel of its material's texture, lit by the light map, with a
// lit top edge; what lies behind it; liquids, smoke and fire cell by cell.
// Sums are done in the colours as authored and turned linear at the end; glow is added on top for the bloom.
Shader "Corefall/Terrain" {
  SubShader { Tags { "RenderType"="Opaque" }
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #pragma target 3.5
      #include "Terrain.cginc"

      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

      // ---------- materials: their own pixel art (TerrainSkin.cs), read by the world cell so it stays put ----------
      UNITY_DECLARE_TEX2DARRAY(_Skin);
      float _EdgeKind[64];                                   // 0 nothing, 1 stone, 2 built, 3 organic, 4 ice
      float2 Bent(float2 q) { return q + (float2(Noise(q / 90).r, Noise(q / 90 + .29).r) - .5) * 22; }
      float4 Skin(float2 q, int m) { return UNITY_SAMPLE_TEX2DARRAY_LOD(_Skin, float3(floor(q) / 64 + .5 / 64, m), 0); }

      // colour of the material; w is added as glow
      float4 Albedo(float2 q, int m) {
        float4 t = Skin(q, m);
        float3 c = t.rgb; float glow = t.a * 2;
        if (m == 1 || m == 2 || m == 49) c *= _Tint.rgb * 1.55;                     // rock takes the level's cast
        c *= .9 + Noise(q / 160).r * .22;                                           // broad patches, so the tile never shows
        if (m == 7 && _Deck > .5) glow = .3;                                        // on the deck, crystal is a light strip
        if (m == 8) glow += step(.985, Hash(floor(q) + floor(_Now * 3) * 17));
        return float4(c, glow);
      }

      // which way most of the light comes from
      float2 LightFrom(float2 p) {
        float2 sum = float2(0, .02);
        [loop] for (int n = 0; n < _Lamps; n++) {
          float2 v = _Lamp[n].xy - p; float d = length(v), a = saturate(1 - d / _Lamp[n].z);
          sum += v / (d + 4) * a * a * dot(_LampCol[n].rgb, .33);
        }
        return sum / (length(sum) + .02);
      }

      float3 LightAt(float2 p) { return tex2Dlod(_LightTex, float4((p - _View.xy) / _View.zw, 0, 0)).rgb; }
      float3 GlowAt(float2 p) { return tex2Dlod(_Spread, float4((p - _SpreadRect.xy) / _SpreadRect.zw, 0, 0)).rgb; }

      float3 Shade(float3 albedo, float3 n, float3 light, float2 from, float2 gloss) {
        float3 l = normalize(float3(from * .95, .55));
        float diffuse = saturate(dot(n, l));
        float spec = pow(saturate(dot(n, normalize(l + float3(0, 0, 1)))), gloss.x) * gloss.y;
        float3 sky = _Ambient.rgb * (.62 + .45 * n.y);
        return albedo * (sky + light * (.22 + 1.45 * diffuse)) + light * spec;
      }

      // the figures darken the ground they stand on
      float Contact(float2 p) {
        float shade = 1;
        for (int n = 0; n < _Actors; n++) {
          float2 d = p - _Actor[n].xy; float r = _Actor[n].z;
          shade *= 1 - .62 * exp(-d.x * d.x / (r * r) - d.y * d.y / (d.y > 0 ? 4 : 30));
        }
        return shade;
      }

      // ---------- behind the terrain ----------
      float3 Sky(float2 p, out float glow) {
        glow = 0;
        float2 cam = _Centre.xy;
        float up = saturate(Rise(p) * _CellSize / 14);
        float3 c = lerp(float3(.045, .012, .085), float3(.006, .006, .018), up);
        c += float3(.05, .01, .09) * saturate(Noise((p - cam * .93) / 520).g * 2.4 - 1);          // nebula
        float2 sp = (p - cam * .92) / 3, s = floor(sp);
        float star = Hash(s);
        if (star > .982) {
          float b = (.45 + frac(star * 91) * .55) * saturate(1.5 - length(frac(sp) - .3 - .4 * frac(star * float2(53, 17))) * 6);
          c = lerp(c, float3(1, frac(star * 37) > .7 ? .55 : 1, 1), b); glow = step(.997, star) * b * .9;
        }
        // the ringed planet, far behind
        float2 d = (p - cam) * _CellSize - float2(5.5, 2.6); d.x += cam.x * _CellSize * .02;
        float r = length(d), ring = sqrt(d.x * d.x * .2 + (d.y + d.x * .25) * (d.y + d.x * .25) * 6);
        if (r < 2.3) {
          float3 n = float3(d / 2.3, sqrt(saturate(1 - r * r / 5.29)));
          float lit = saturate(dot(n, normalize(float3(-.6, .55, .55))));
          float bands = Noise(float2(d.x * .03 + d.y * .01, d.y * .34)).r;
          c = float3(.52, .09, .3) * (.08 + lit * 1.05) * (.6 + bands * .8) + float3(.25, .05, .35) * pow(1 - n.z, 3);
          glow = 0;
        }
        if (ring > 1.45 && ring < 1.95 && (r > 2.3 || d.y + d.x * .25 < 0)) {
          bool hot = ring > 1.66 && ring < 1.75;
          c = (hot ? float3(.9, .33, .02) : float3(.3, .05, .8)) * (.6 + .8 * Noise(float2(ring * 1.7, .5)).r);
          glow = 0;
        }
        // two ranges of far rock along the horizon
        float h = Rise(p), x = Along(p), cx = Along(cam);
        float far = (Noise(float2((x - cx * .7) / 1400, .2)).r * 9 - 3.2) / _CellSize;
        float near = (Noise(float2((x - cx * .45) / 700, .7)).r * 6 - 2.6) / _CellSize;
        if (h < far) { c = float3(.05, .025, .1) * (.8 + Noise(p / 90).g * .5) + .08 * saturate(1 - (far - h) / 3) * float3(.5, .25, 1); glow = 0; }
        if (h < near) { c = float3(.028, .016, .06) * (.8 + Noise(p / 60).g * .5) + .06 * saturate(1 - (near - h) / 3) * float3(1, .2, .6); glow = 0; }
        return c;
      }

      float WallHeight(float2 b) { return Noise(b / 260).r * 1.6 + Noise(Bent(b) / 170).b * .25 + Noise(b / 70).g * .7; }

      float3 Wall(float2 p, float3 light, float2 from) {
        float3 c;
        if (_Deck > .5) {
          float2 b = p - _Centre.xy * .45, l = frac(b / float2(40, 30)) * float2(40, 30);
          float2 e = min(l, float2(40, 30) - l);
          float3 n = normalize(float3((l.x < 2.5 ? -1 : l.x > 37.5 ? 1 : 0), (l.y < 2.5 ? -1 : l.y > 27.5 ? 1 : 0), 1.2));
          c = float3(.11, .1, .18) * (.85 + Hash(floor(b / float2(40, 30))) * .4) * (.9 + Noise(b / 90).r * .2);
          if (min(e.x, e.y) < .7) c *= .4;
          c = Shade(c, n, light * .7 + .55, from, float2(20, .08));
          if (Hash(floor(b / float2(40, 30)) + 9) > .86 && l.y > 4 && l.y < 10 && l.x > 4 && l.x < 36 && fmod(floor(b.x + b.y), 8) < 4) c = _Lines.rgb * .2;
        } else {
          float2 b = p - _Centre.xy * .45;
          float h = WallHeight(b);
          float3 n = normalize(float3(h - WallHeight(b + float2(1.5, 0)), h - WallHeight(b + float2(0, 1.5)), .28));
          c = Skin(b, 1).rgb * (.25 + _Tint.rgb * .75) * (.6 + h * .4);      // the rock of the wall behind, in its own texture
          c = Shade(c, n, light * .38 + .26, from, float2(8, .02));
          float2 b2 = p - _Centre.xy * .2;                    // a second, deeper layer seen through the gaps
          if (h < 1.05) c = Skin(b2, 49).rgb * (.1 + _Tint.rgb * .3) * (.6 + WallHeight(b2 * 1.7) * .5) * (.7 + light * .5);
          else c *= .75 + .25 * saturate((h - 1.05) * 4);
        }
        // the front terrain shades what is behind it
        float near = SolidAt(p + float2(-5, 7)) + SolidAt(p + float2(-9, 13)) + SolidAt(p + float2(5, 3)) + SolidAt(p + float2(-4, -4));
        return c * (1 - .16 * near);
      }

      float3 Behind(float2 p, float3 light, float2 from, out float glow) {
        glow = 0;
        // a ragged, blended horizon, so the open sky doesn't end in a ruled line inside a shaft
        float sky = _Surface > 0 ? smoothstep(-9, 9, Rise(p) - (Noise(float2(Along(p) / 150, .5)).r - .5) * 28) : 0;
        if (sky <= 0) return Wall(p, light + GlowAt(p), from);
        float3 c = Sky(p, glow);
        glow *= sky;
        return sky >= 1 ? c : lerp(Wall(p, light + GlowAt(p), from), c, sky);
      }

      // ---------- the picture: one flat pixel per cell, as in a falling-sand game ----------
      // exact per-cell values (the shape texture is filtered; read at a cell's centre it is that cell's own)
      float4 At(float2 c) { return tex2Dlod(_Shape, float4((c - _Data.xy + .5) / _Data.zw, 0, 0)); }
      bool SolidCell(float2 c) { return At(c).r > .5; }

      float4 frag(v2f i) : SV_Target {
        float2 c = floor(_View.xy + i.uv * _View.zw);          // the cell this pixel belongs to
        float2 p = c + .5;
        float3 col; float3 em = 0;
        float4 shape = At(c), cell = Cell(p);
        float2 from = LightFrom(p);
        float3 light = LightAt(p) + GlowAt(p);

        if (shape.r > .5) {
          int m = (int)(cell.r + .5); if (m == 0) m = 1;
          float4 a = Albedo(p, m);                             // the material's texture, sampled at the cell: it stays put
          col = Shade(a.rgb, float3(0, 0, 1), light, from, float2(9, 0));
          // edges, as stamps: a dark contour where the matter meets the open, a lit crust on top, and ragged patches just inside
          float2 u = UpCell(p), s = float2(u.y, -u.x);
          bool up = SolidCell(c + u), down = SolidCell(c - u), left = SolidCell(c - s), right = SolidCell(c + s);
          int kind = (int)(_EdgeKind[m] + .5);
          bool deeper = SolidCell(c + u * 2) && SolidCell(c - u * 2) && SolidCell(c - s * 2) && SolidCell(c + s * 2);
          float stamp = Hash(floor((c + float2(0, floor(c.x / 3))) / 2) + m);
          if (!up) col = kind == 2 ? col * 1.45 + light * .1 : col * (1.2 + .35 * step(.6, Hash(c))) + light * .08;
          else if (!down || !left || !right) col *= kind == 0 ? .85 : .48;       // the contour
          else if (!deeper && kind != 0) {
            if (kind == 2) col *= .8;
            else if (stamp < .28) col *= .68;
            else if (stamp > .86) col *= 1.25;
            if (kind == 3 && Hash(c + 7) > .8) col = col * 1.3 + a.rgb * .2;    // growth at the rim
            if (kind == 4 && !SolidCell(c + u * 2)) col = col * 1.25 + .05;      // frost
          }
          col *= lerp(1, .82, saturate(shape.b * 12 / 10 - .2));   // the heart of the rock a touch darker
          col *= Contact(p);
          // props (barrels, crates, tanks) never sink fully into the dark: they are what you read a room by
          if (m == 9 || m == 32 || m == 33 || m == 45 || m == 46) col = max(col, a.rgb * .3);
          em = _MatCol[m].rgb * a.a * 1.6;
        } else {
          float glow;
          col = Behind(p, light, from, glow);
          em = glow * col * 2;
          // the wall behind is dim and greyed, so what is solid always reads against it
          bool sky = _Surface > 0 && Rise(p) > 6;
          if (!sky) col = lerp(col, dot(col, .333), .45) * .5;
          // edge stamps that reach into the open (looks only: nothing to walk into)
          [unroll] for (int k = 1; k <= 3; k++) {
            bool above = SolidCell(c + float2(0, k)), below = k == 1 && SolidCell(c - float2(0, 1));
            if (!above && !below) continue;
            float2 host = above ? c + float2(0, k) : c - float2(0, 1);
            int hm = (int)(Cell(host + .5).r + .5); int kind = (int)(_EdgeKind[hm] + .5);
            float h = Hash(float2(host.x, host.y) * 1.37);
            bool grows = (above && kind == 3 && h > .72 && k <= 1 + h * 10 % 3) || (above && kind == 4 && h > .8 && k <= 1 + h * 10 % 3)
                      || (above && kind == 1 && h > .86 && k == 1) || (below && kind == 1 && h > .8);
            if (grows) col = Albedo(host + .5, hm).rgb * (.25 + light * .55 + _Ambient.rgb * .3) * (above ? .7 : 1);
            if (above || grows) break;
          }
          // background decor (panels, eggs, stalactites): in front of the wall, behind everything solid, lit a little less than the rock
          int d = (int)(tex2Dlod(_Flow, float4((c - _Data.xy + .5) / _Data.zw, 0, 0)).b * 255 + .5);
          if (d > 0) {
            float4 dc = _DecorCol[d];
            col = dc.rgb * (.2 + light * .42 + _Ambient.rgb * .25) * (.9 + Hash(c) * .15);      // darker than the rock, so it never reads as solid
            em = dc.rgb * dc.w;
          }
          float open = _Surface > 0 && Rise(p) > 0 ? .35 : 1;
          col += light * .022 * open;
        }

        // liquids: each cell its material, shimmering a little; the top cell of a pool is lighter
        if (shape.g > .5) {
          int m = (int)(cell.g + .5);
          float4 mat = _MatCol[m];
          float t = Hash(c + floor(_Now * (m == 14 ? 3 : 6)) * float2(7, 13));
          float2 lu = UpCell(p);
          bool top = At(c + lu).g < .5 && !SolidCell(c + lu);
          float3 body = mat.rgb * (.75 + t * .25) * (.45 + light * .55 + _Ambient.rgb * .6);
          float3 le = 0;
          if (m == 14) { body = lerp(float3(1, .5, .05), float3(.35, .05, .02), step(.6, Noise(p / 18 + _Now * .02).g)); le = body * .9; }   // slag: crust and glow
          else if (m == 13) le = mat.rgb * (.15 + step(.92, t) * .4);                                                                // acid fizzes
          if (top) body = body * 1.35 + .06;
          col = lerp(col, body, saturate(mat.a + .2));
          em = lerp(em, le, saturate(mat.a + .2));
        }

        // smoke, steam and fire, cell by cell: fire flickers, gas is a thin dither of its colour
        if (shape.a > .5) {
          int m = (int)(cell.g + .5);
          if (m == 17) { float heat = .5 + Hash(c + floor(_Now * 12) * float2(3, 5)) * .5; col = float3(1, .25 + heat * .6, heat > .9 ? .5 : .03); em = col * heat * 2; }
          else if (m != 0) col = lerp(col, _MatCol[m].rgb * (.5 + light * .5), saturate(_MatCol[m].a * 1.2) * step(.55, Hash(c + floor(_Now * 3) * float2(3, 5))));
        }

        return float4(GammaToLinearSpace(saturate(col)) + max(em, 0), 1);
      }
      ENDCG
    }
  }
}
