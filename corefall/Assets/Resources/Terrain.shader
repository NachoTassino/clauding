// The terrain: rock with depth and relief, what lies behind it, the liquids, smoke, fire and the light in the air.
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

      // ---------- procedural materials ----------
      float2 Bent(float2 q) { return q + (float2(Noise(q / 90).r, Noise(q / 90 + .29).r) - .5) * 22; }
      // relief in cells: cracks and lumps for rock, plates and seams for built things
      float Bump(float2 q, int m) {
        if (m == 7 && _Deck > .5) return 0;                                    // on the deck, crystal is a light strip
        if (m == 1 || m == 2) return saturate(Noise(Bent(q) / 83).b * 2.2) * 2.7 + saturate(Noise(Bent(q) / 33).b * 2.5) * 1.3 + Noise(q / 96).r * 2 + Noise(q / 23).r * .8;
        if (m == 3) { float2 g = float2(q.x + step(1, fmod(floor(q.y / 9), 2)) * 11, q.y); float2 c = abs(frac(g / float2(22, 9)) - .5) * float2(22, 9); return saturate(min(11 - c.x, 4.5 - c.y)) * 1.2; }
        if (m == 4) { float2 c = abs(frac(q / 24) - .5) * 24; float2 r = abs(c - 9); return saturate((12 - max(c.x, c.y)) * .6) * 1.6 + saturate(1.3 - length(r)); }
        if (m == 5) return Noise(q / 90).r * 4;
        if (m == 6) return saturate(Noise(q / 34).r * 3 - 1) * 3;
        if (m == 7) return Noise(q / 46).b * 6 + Noise(q / 17).b * 2;
        if (m == 8) return saturate(Noise(q / 22).b * 3) * 2.2;
        if (m == 9) return sin(frac(q.x / 15) * 3.14159) * 4;
        return Noise(q / 19).a * .9 + Noise(q / 60).r * 2;
      }

      // colour of the material; w is added as glow
      float4 Albedo(float2 q, int m) {
        float3 c = _MatCol[m].rgb; float glow = 0;
        float grain = Noise(q / 64).a, soft = Noise(q / 160).r, turb = Noise(q / 55).g;
        if (m == 1 || m == 2) {
          c *= _Tint.rgb * 1.55;
          c *= .55 + soft * .7 + (turb - .5) * .3 + (grain - .5) * .22;
          c *= 1 - .45 * saturate(1 - Noise(Bent(q) / 83).b * 9) * step(.42, Noise(q / 140).r);                         // cracks
          c *= 1 + .14 * sin((q.y + Noise(q / 210).r * 60) * .23);                  // strata
          c += step(.982, grain) * .12;
          float band = frac(q.y * _CellSize * .55 + Noise(q / 330).r * 3.4);
          if (m == 1 && abs(band - .5) < .014) { c = _Lines.rgb * .62; glow = .06; }  // survey lines, as on the 3D rock
        }
        else if (m == 3) c *= .3 + Noise(float2(q.x / 300, q.y / 11)).r * .45 + (grain - .5) * .08;       // dark steel, so it can mirror
        else if (m == 4) {
          c *= .9 + Noise(floor(q / 24) * .137).r * .5;
          float2 l = frac(q / 24) * 24;
          if (Hash(floor(q / 24)) > .9 && all(l > 4) && all(l < 20)) c = _Lines.rgb * (fmod(floor(l.x + l.y), 8) < 4 ? .12 : .7);
        }
        else if (m == 5) c *= .72 + soft * .5 + saturate(1 - Noise(q / 52).b * 8) * .35;
        else if (m == 6) { float blot = Noise(q / 34).r; c *= .3 + blot * 1.1; glow = step(.62, blot) * .2; }
        else if (m == 7 && _Deck > .5) glow = .3;
        else if (m == 7) { float facet = Noise(q / 46).b; c *= .5 + facet * 1.1; glow = .08 + facet * .42 + step(.975, grain) * .6; }
        else if (m == 8) { c *= .6 + Noise(q / 22).b; glow = step(.975, Hash(floor(q) + floor(_Now * 3) * 17)) * 1.2; }
        else if (m == 9) { bool stripe = fmod(floor((q.x + q.y) / 4), 2) < 1 && fmod(q.y, 15) < 5; if (stripe) c = .05; else glow = .08; }
        else if (m == 35) c *= .8 + .3 * step(.5, frac(q.x / 36 + Noise(q / 200).r)) + (grain - .5) * .2;           // basalt: columns
        else if (m == 36) { c *= .7 + Noise(q / 40).b * .8; glow = step(.985, grain) * .5; }                        // obsidian
        else if (m == 37) c *= .55 + Noise(q / 14).b * 1.0 + (turb - .5) * .3;                                      // rust: blotchy
        else if (m == 39) { float blot = Noise(q / 26).r; c *= .5 + blot * 1.0; glow = step(.7, blot) * .12; }       // moss
        else if (m == 41) { c *= .75 + Noise(q / 30).b * .6; glow = .35 + soft * .3; }                              // amber
        else if (m == 44) { c *= .85 + Noise(q / 90).r * .3; glow = .08 + step(.96, grain) * .5; }                  // glass
        else c *= .72 + grain * .5 + (turb - .5) * .3;
        return float4(c, glow);
      }

      float2 Gloss(int m) {                                    // sharpness, strength
        if (m == 3) return float2(28, .9);
        if (m == 4) return float2(20, .45);
        if (m == 5) return float2(48, 1.1);
        if (m == 7) return float2(36, 1.4);
        if (m == 8 || m == 9) return float2(24, .8);
        if (m == 36 || m == 44) return float2(44, 1.3);
        if (m == 41) return float2(30, .9);
        return float2(9, .1);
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
        float up = saturate((p.y - _Surface) * _CellSize / 14);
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
        float far = _Surface + (Noise(float2((p.x - cam.x * .7) / 1400, .2)).r * 9 - 3.2) / _CellSize;
        float near = _Surface + (Noise(float2((p.x - cam.x * .45) / 700, .7)).r * 6 - 2.6) / _CellSize;
        if (p.y < far) { c = float3(.05, .025, .1) * (.8 + Noise(p / 90).g * .5) + .08 * saturate(1 - (far - p.y) / 3) * float3(.5, .25, 1); glow = 0; }
        if (p.y < near) { c = float3(.028, .016, .06) * (.8 + Noise(p / 60).g * .5) + .06 * saturate(1 - (near - p.y) / 3) * float3(1, .2, .6); glow = 0; }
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
          c = float3(.13, .11, .17) * (.35 + _Tint.rgb) * (.55 + h * .5);
          c = Shade(c, n, light * .38 + .26, from, float2(8, .02));
          float2 b2 = p - _Centre.xy * .2;                    // a second, deeper layer seen through the gaps
          if (h < 1.05) c = float3(.05, .04, .08) * (.35 + _Tint.rgb) * (.6 + WallHeight(b2 * 1.7) * .5) * (.7 + light * .5);
          else c *= .75 + .25 * saturate((h - 1.05) * 4);
        }
        // the front terrain shades what is behind it
        float near = SolidAt(p + float2(-5, 7)) + SolidAt(p + float2(-9, 13)) + SolidAt(p + float2(5, 3)) + SolidAt(p + float2(-4, -4));
        return c * (1 - .16 * near);
      }

      float3 Behind(float2 p, float3 light, float2 from, out float glow) {
        glow = 0;
        // a ragged, blended horizon, so the open sky doesn't end in a ruled line inside a shaft
        float sky = _Surface > 0 ? smoothstep(-9, 9, p.y - _Surface - (Noise(float2(p.x / 150, .5)).r - .5) * 28) : 0;
        if (sky <= 0) return Wall(p, light + GlowAt(p), from);
        float3 c = Sky(p, glow);
        glow *= sky;
        return sky >= 1 ? c : lerp(Wall(p, light + GlowAt(p), from), c, sky);
      }

      // ---------- the picture ----------
      float4 frag(v2f i) : SV_Target {
        float2 p = _View.xy + i.uv * _View.zw;
        float3 col; float3 em = 0;

        float2 f = Face(p, FRONT), fw = f + Warp(f);
        float4 shape = Shape(fw);
        float depth = -1;                                     // how far back along a side face; -1: not on one
        float2 hit = fw, at = f;
        bool solid = shape.r > .5;
        if (!solid) {
          [loop] for (int k = 1; k <= 16; k++) {
            float2 q = Face(p, lerp(FRONT, BACK, k / 16.0)), w = q + Warp(q);
            if (Shape(w).r > .5) { solid = true; depth = k / 16.0; hit = w; at = q; break; }
          }
        }

        float2 from = LightFrom(p);
        if (solid) {
          int m = (int)(Cell(hit).r + .5); if (m == 0) m = 1;
          float3 light, n; float4 a;
          if (depth < 0) {
            // front face: rounded edges from the distance into the rock, plus the material's relief
            float inner = shape.b * 12;
            float h = sqrt(saturate(inner / 9)) * 4.5 + Bump(f, m);
            float2 gx = f + float2(.8, 0), gy = f + float2(0, .8);
            float hx = sqrt(saturate(Shape(gx + Warp(gx)).b * 12 / 9)) * 4.5 + Bump(gx, m);
            float hy = sqrt(saturate(Shape(gy + Warp(gy)).b * 12 / 9)) * 4.5 + Bump(gy, m);
            n = normalize(float3(h - hx, h - hy, .9));
            a = Albedo(f, m);
            light = LightAt(f) + GlowAt(f);
            col = Shade(a.rgb, n, light, from, Gloss(m));
            col *= lerp(1.2, .95, saturate((inner - 5) / 7));                  // the heart of the rock is darker
            float rim = saturate(1 - inner / 1.8);
            col += rim * (light * .2 + _Lines.rgb * .05) * saturate(n.y * 1.5 + .35);
          } else {
            // side face: its slope from the outline, its texture running back into the screen
            float2 grad = float2(Shape(hit + float2(2, 0)).r - Shape(hit - float2(2, 0)).r, Shape(hit + float2(0, 2)).r - Shape(hit - float2(0, 2)).r);
            float2 out_ = -grad / (length(grad) + .001);
            float2 uv = float2(dot(hit, float2(-out_.y, out_.x)), depth * 34);
            a = Albedo(uv + 317, m);
            float h = Bump(uv + 317, m);
            n = normalize(float3(out_ + (h - Bump(uv + 318, m)) * .35, .3));
            light = LightAt(hit + out_ * 2.5) + GlowAt(hit);
            col = Shade(a.rgb * 1.15, n, light, from, Gloss(m));
            col *= lerp(1.08, .34, depth);
          }
          col *= Contact(p);
          em = _MatCol[m].rgb * a.a * (depth < 0 ? 1.6 : .6);
        } else {
          float glow;
          float3 light = LightAt(p);
          col = Behind(p, light, from, glow);
          em = glow * col * 2;
          // light hanging in dusty air; the rock's shadows cut shafts through it
          float dust = Noise(p / 310 + float2(_Now * .006, _Now * .0023)).g * Noise(p / 120 - float2(_Now * .011, 0)).r;
          float open = _Surface > 0 && p.y > _Surface ? .35 : 1;
          col += light * dust * dust * .9 * open + light * .022 * open;
        }

        // ---- liquids, distorted along their flow ----
        float2 lw = p + LiquidWarp(p) * .8;
        float liquid = smoothstep(.42, .56, Shape(lw).g);
        if (liquid > 0 && !(solid && depth < 0)) {
          int m = (int)(Cell(lw).g + .5);
          float4 mat = _MatCol[m];
          float2 flow = tex2Dlod(_Flow, float4((lw - _Data.xy) / _Data.zw, 0, 0)).rg * 2 - 1;
          float speed = m == 14 ? .35 : m == 16 || m == 12 ? .6 : 1.2;
          float a0 = frac(_Now * speed * .5), a1 = frac(a0 + .5);
          float2 drift = flow * 26 * (abs(flow.y) > .5 ? 2.5 : 1);
          float t = lerp(Noise((p - drift * a0) / 74).g, Noise((p - drift * a1) / 74 + .43).g, abs(a0 * 2 - 1));
          float swirl = Noise((p + (t - .4) * 16 - drift * a0 * .5) / 120).r;
          float below = Below(lw);
          float3 light = LightAt(p) + GlowAt(p);
          float glow2;
          float3 seen = Behind(p + float2(t - .4, swirl - .5) * 9, light, from, glow2);      // refraction
          float3 body = mat.rgb * (.45 + t * 1.1) * (1 - saturate(below / 50) * .5) * (.42 + light * .5 + _Ambient.rgb * .6);
          float3 le = 0;
          if (m == 14) {
            float fine = lerp(Noise((p - drift * a0) / 33).g, Noise((p - drift * a1) / 33 + .43).g, abs(a0 * 2 - 1));
            float crust = smoothstep(.24, .5, fine + (swirl - .5) * .5);
            body = lerp(float3(1, .55, .06), float3(.3, .035, .015), crust);
            body = lerp(body, float3(1, .8, .3), saturate(1.4 - below) * .7);
            le = float3(1, .22, .01) * (1 - crust) * .8;
          } else if (m == 13) {
            float bubble = step(.55, Noise((p - float2(0, _Now * 9)) / 30).b);
            body = mat.rgb * (.4 + t * .7 + bubble * .5) + light * .08;
            le = mat.rgb * (.12 + bubble * .5);
          } else if (m == 12) body += (.5 + .5 * cos(6.28 * (swirl * 2.4 + float3(0, .33, .67)))) * .09 * (light + .2);      // oil sheen
          float surface = saturate(1.6 - below) * (abs(flow.y) > .5 ? 0 : 1);
          body += surface * (mat.rgb * .55 + .18 * light + .08);
          body += pow(saturate(t * 1.5), 5) * (light + .15) * .35 * saturate(1 - below / 14);    // glints and caustics
          float alpha = saturate(mat.a * (.75 + saturate(below / 16) * .35));
          col = lerp(col, lerp(seen, body, alpha), liquid);
          em = lerp(em, le, liquid);
        }

        // ---- smoke, steam and fire: turbulent, rising ----
        float gas = Shape(p + Warp(p) * 2).a;
        if (gas > .02 && !(solid && depth < 0)) {
          int m = (int)(Cell(p + Warp(p) * 2).g + .5);
          if (m == 17) {
            float t = Noise(float2(p.x / 46, p.y / 58 - _Now * .9)).g + Noise(float2(p.x / 19 + .3, p.y / 26 - _Now * 1.9)).g * .5;
            float heat = saturate(gas * (t * 1.5 - .1));
            col = lerp(col, float3(1, .2 + heat * .65, heat > .75 ? .5 : .02), saturate(heat * 1.6));
            em = float3(1, .32 + heat * .3, .03) * heat * heat * 3;
          } else if (m != 0) {
            float t = Noise(p / 75 + float2(Noise(p / 130 - _Now * .03).r, -_Now * .07)).g;
            float a = saturate(gas * t * 2.2) * saturate(_MatCol[m].a * 2.4);
            col = lerp(col, _MatCol[m].rgb * (.45 + t + LightAt(p) * .55 + GlowAt(p) * .4), a);
          }
        }

        return float4(GammaToLinearSpace(saturate(col)) + max(em, 0), 1);
      }
      ENDCG
    }
  }
}
