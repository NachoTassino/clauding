using System;
using System.Collections.Generic;
using UnityEngine;

// Every sound and the music are synthesised here: layered voices, filters and an echoing room.
public static class Sound
{
    const int Rate = 44100;
    public static AudioClip Zap, Rail, Rocket, Flame, Squirt, Arc, Blink, Void, EnemyShot, Boom, Hit, Hurt, Coin, Pickup, Splash, Kick, Death,
        Portal, Jet, Click, Select, Step, Land, Throw, Alert, Die, Bite;
    public static readonly Dictionary<string, AudioClip> All = new Dictionary<string, AudioClip>();
    static readonly System.Random R = new System.Random(7);
    static float Noise() => (float)R.NextDouble() * 2 - 1;

    // ---------- building blocks ----------
    static float Sine(float phase) => Mathf.Sin(phase * Mathf.PI * 2);
    static float Saw(float phase) => (phase - Mathf.Floor(phase)) * 2 - 1;
    static float Square(float phase) => phase - Mathf.Floor(phase) < .5f ? 1 : -1;
    static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
    static float Drive(float v, float gain) => (float)Math.Tanh(v * gain);

    // frequency sweeping from a to b, integrated so the pitch stays clean
    static float Sweep(float t, float a, float b, float time) => b * t + (a - b) * time * (1 - Mathf.Exp(-t / time));

    class Filter
    {
        float low, band;
        public float Low(float v, float hz, float q = .7f) { Run(v, hz, q); return low; }
        public float Band(float v, float hz, float q = 2) { Run(v, hz, q); return band; }
        public float High(float v, float hz, float q = .7f) { Run(v, hz, q); return v - low - band / q; }
        void Run(float v, float hz, float q)
        {
            float f = 2 * Mathf.Sin(Mathf.PI * Mathf.Min(hz, Rate / 7f) / Rate);
            low += f * band; band += f * (v - low - band / q);
        }
    }

    // a small bright room: parallel combs; `loop` carries the tail round to the start
    static float[] Room(float[] dry, float wet, float size, bool loop = false)
    {
        var mix = new float[dry.Length];
        foreach (int ms in new[] { 29, 37, 43, 53 })
        {
            int d = (int)(ms * size * Rate / 1000);
            var line = new float[d]; float damp = 0; int at = 0;
            for (int pass = loop ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < dry.Length; i++)
                {
                    float echo = line[at];
                    damp += (echo - damp) * .45f;
                    line[at] = dry[i] + damp * .72f;
                    at = (at + 1) % d;
                    if (pass == 1) mix[i] += echo * .25f;
                }
        }
        for (int i = 0; i < dry.Length; i++) mix[i] = dry[i] + mix[i] * wet;
        return mix;
    }

    static AudioClip Make(string name, float seconds, float peak, Func<float, float> voice, float wet = .15f, float room = 1)
    {
        var data = new float[(int)((seconds + (wet > 0 ? .25f : 0)) * Rate)];
        int body = (int)(seconds * Rate);
        for (int i = 0; i < body; i++) data[i] = voice(i / (float)Rate) * Mathf.Clamp01((body - i) / (Rate * .006f));
        if (wet > 0) data = Room(data, wet, room);
        float max = .0001f; foreach (var v in data) max = Mathf.Max(max, Mathf.Abs(v));
        int fade = Mathf.Min(data.Length, Rate / 100);
        for (int i = 0; i < data.Length; i++) data[i] *= peak / max * Mathf.Clamp01((data.Length - i) / (float)fade);
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return All[name] = clip;
    }

    public static void Init()
    {
        if (Zap) return;
        { var f = new Filter(); Zap = Make("zap", .2f, .42f, t => Drive(Saw(Sweep(t, 1900, 180, .045f)) * .6f + Sine(Sweep(t, 950, 90, .05f) + .3f * Sine(t * 320)), 1.6f) * Env(t, .002f, .05f) + f.High(Noise(), 3500) * Env(t, .001f, .012f) * .6f, .22f); }
        { var f = new Filter(); Rail = Make("rail", .55f, .5f, t => Drive(Sine(Sweep(t, 3200, 60, .06f) + .8f * Sine(t * 90)), 2) * Env(t, .001f, .14f) + f.Band(Noise(), 2600 * Mathf.Exp(-t * 4) + 300, 4) * Env(t, .001f, .1f) * .7f + Sine(t * 48) * Env(t, .005f, .18f) * .7f, .4f, 1.5f); }
        { var f = new Filter(); Rocket = Make("rocket", .8f, .5f, t => f.Low(Noise(), 400 + 2600 * Env(t, .08f, .25f), .9f) * Env(t, .03f, .3f) * 1.2f + Sine(Sweep(t, 220, 45, .15f)) * Env(t, .005f, .2f), .25f); }
        { var f = new Filter(); Flame = Make("flame", .35f, .4f, t => f.Band(Noise(), 700 + 500 * Sine(t * 13), 1.2f) * Env(t, .03f, .11f) + (Noise() > .995f ? Noise() : 0) * Env(t, .01f, .2f), .12f); }
        { var f = new Filter(); Squirt = Make("squirt", .28f, .34f, t => f.Band(Noise(), 500 + 1800 * t / .28f, 5) * Env(t, .02f, .09f) + Sine(Sweep(t, 180, 520, .08f)) * Env(t, .01f, .05f) * .4f, .1f); }
        { var f = new Filter(); Arc = Make("arc", .4f, .45f, t => (f.High(Noise(), 2200) * (Square(t * 67) > 0 ? 1 : .25f) + Drive(Saw(t * 118 + Sine(t * 431) * .4f), 3) * .5f) * Env(t, .002f, .11f), .3f); }
        Blink = Make("blink", .45f, .4f, t => (Sine(Sweep(t, 180, 2400, .16f) + Sine(t * 37) * 2) + Sine(Sweep(t, 90, 1200, .16f)) * .5f) * Env(t, .06f, .1f), .45f, 1.4f);
        { var f = new Filter(); Void = Make("void", .9f, .48f, t => Sine(t * 52 + 2.5f * Sine(t * 7)) * Env(t, .12f, .3f) + f.Low(Noise(), 900 * Mathf.Exp(-t * 3) + 60, 2.5f) * Env(t, .2f, .25f), .4f, 1.7f); }
        { var f = new Filter(); EnemyShot = Make("enemyshot", .26f, .38f, t => Drive(Square(Sweep(t, 620, 110, .08f)) * .5f + Sine(Sweep(t, 1240, 220, .08f) + Sine(t * 150)), 1.4f) * Env(t, .003f, .07f) + f.Band(Noise(), 1400, 3) * Env(t, .001f, .03f) * .5f, .2f); }
        { var f = new Filter(); var g = new Filter(); Boom = Make("boom", 1.6f, .85f, t => Drive(Sine(Sweep(t, 150, 32, .09f)) * Env(t, .002f, .35f) * 1.5f + f.Low(Noise(), 2600 * Mathf.Exp(-t * 5) + 90) * Env(t, .002f, .3f) * 1.6f, 1.5f) + g.Band(Noise(), 3200, 1.5f) * (Noise() > .9f ? 1 : 0) * Env(t, .06f, .45f) * .7f, .45f, 1.8f); }
        { var f = new Filter(); Hit = Make("hit", .16f, .4f, t => (Sine(t * 1730) + Sine(t * 2610) * .6f + Sine(t * 4180) * .3f) * Env(t, .001f, .025f) * .5f + f.Band(Noise(), 2200, 2) * Env(t, .001f, .018f), .2f); }
        { var f = new Filter(); Hurt = Make("hurt", .3f, .55f, t => Drive(Saw(Sweep(t, 240, 80, .09f)) + f.Low(Noise(), 800) * 1.5f, 2.2f) * Env(t, .004f, .08f) + Sine(t * 1900) * Env(t, .002f, .05f) * .25f, .15f); }
        Coin = Make("coin", .34f, .3f, t => (Sine(t * 1975) + Sine(t * 2637) * (t > .05f ? 1 : 0)) * Env(t, .002f, .09f) + Sine(t * 5274) * Env(t, .001f, .03f) * .3f, .3f);
        Pickup = Make("pickup", .55f, .38f, t => { float n = t < .09f ? 523 : t < .18f ? 784 : 1175; return (Sine(t * n) + Square(t * n * .5f) * .18f + Sine(t * n * 2.003f) * .3f) * (t < .18f ? Env(t % .09f, .004f, .06f) : Env(t - .18f, .004f, .14f)); }, .35f);
        { var f = new Filter(); Splash = Make("splash", .5f, .42f, t => f.Band(Noise(), 1500 * Mathf.Exp(-t * 6) + 300, 1.6f) * Env(t, .012f, .13f) + Sine(Sweep(t % .07f, 300, 900, .04f)) * Env(t % .07f, .004f, .015f) * Env(t, .02f, .12f) * .5f, .2f); }
        { var f = new Filter(); Kick = Make("kick", .24f, .6f, t => f.Band(Noise(), 300 + 3000 * t, 1.5f) * Env(t, .05f, .04f) * .8f + Sine(Sweep(t, 190, 50, .03f)) * Env(t, .004f, .07f), .12f); }
        { var f = new Filter(); Death = Make("death", 2.2f, .65f, t => (Sine(Sweep(t, 330, 40, .8f) + .4f * Sine(t * 5.5f)) + Saw(Sweep(t, 165, 20, .8f)) * .35f) * Env(t, .01f, .8f) + f.Low(Noise(), 500) * Env(t, .3f, .6f) * .5f, .5f, 1.9f); }
        Portal = Make("portal", 1.4f, .42f, t => { float e = Mathf.Sin(Mathf.Clamp01(t / 1.4f) * Mathf.PI), v = 0; foreach (float h in new[] { 220f, 330f, 440f, 659f }) v += Sine(h * (t + t * t * .5f) + Sine(t * 6 + h) * .3f); return v * e * e * .25f; }, .55f, 1.6f);
        Click = Make("click", .05f, .25f, t => Sine(t * 2400) * Env(t, .001f, .008f) + Noise() * Env(t, .0005f, .002f) * .5f, 0);
        Select = Make("select", .12f, .28f, t => Square(t * (t < .04f ? 740 : 1110)) * Env(t % .04f, .002f, .015f) * .5f + Noise() * Env(t, .001f, .006f) * .4f, .1f);
        { var f = new Filter(); Step = Make("step", .11f, .3f, t => f.Low(Noise(), 900) * Env(t, .002f, .02f) * 1.4f + Sine(Sweep(t, 130, 60, .02f)) * Env(t, .001f, .025f) + Sine(t * 3100) * Env(t, .001f, .006f) * .12f, .1f); }
        { var f = new Filter(); Land = Make("land", .3f, .5f, t => Sine(Sweep(t, 120, 38, .03f)) * Env(t, .003f, .08f) + f.Low(Noise(), 600) * Env(t, .002f, .06f) + Sine(t * 830) * Env(t, .001f, .03f) * .12f, .15f); }
        { var f = new Filter(); Throw = Make("throw", .3f, .35f, t => f.Band(Noise(), 500 + 2200 * Mathf.Sin(t / .3f * Mathf.PI), 2.5f) * Mathf.Sin(t / .3f * Mathf.PI), .1f); }
        Alert = Make("alert", .42f, .3f, t => Drive(Square(t * (t % .14f < .07f ? 880 : 1320) + Sine(t * 40)), .8f) * Env(t % .14f, .004f, .035f) + Sine(Sweep(t, 90, 340, .2f)) * Env(t, .05f, .12f) * .5f, .25f);
        { var f = new Filter(); Die = Make("die", .8f, .55f, t => Drive(Saw(Sweep(t, 420, 45, .18f) + Sine(t * 63) * 1.5f), 2) * Env(t, .003f, .2f) * .7f + f.Band(Noise(), 1800 * Mathf.Exp(-t * 4) + 200, 2) * (Square(t * 29) > 0 ? 1 : .3f) * Env(t, .002f, .22f), .35f, 1.3f); }
        { var f = new Filter(); Bite = Make("bite", .18f, .45f, t => f.Band(Noise(), 3000, 3) * (Env(t, .001f, .012f) + (t > .06f ? Env(t - .06f, .001f, .018f) : 0)) + Sine(Sweep(t, 340, 90, .03f)) * Env(t, .002f, .05f) * .6f, .1f); }

        // the thruster: a seamless loop of roar, whine and flutter
        {
            var f = new Filter(); var g = new Filter();
            int n = Rate, over = Rate / 4;
            var raw = new float[n + over];
            for (int i = 0; i < raw.Length; i++) { float t = i / (float)Rate; raw[i] = f.Low(Noise(), 520 + 120 * Sine(t * 9), 1.1f) * .8f + g.Band(Noise(), 2100, 5) * .12f + Sine(t * 96) * .16f + Sine(t * 431) * .02f * (1 + Sine(t * 23)); }
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = (i < over ? Mathf.Lerp(raw[n + i], raw[i], i / (float)over) : raw[i]) * .5f;
            Jet = AudioClip.Create("jet", n, 1, Rate, false); Jet.SetData(data, 0); All["jet"] = Jet;
        }
    }

    public static AudioClip Cast(Spell s)
    {
        if ((s.fx & Fx.Teleport) != 0) return Blink;
        if ((s.fx & Fx.Void) != 0) return Void;
        if ((s.fx & Fx.Electric) != 0) return Arc;
        if ((s.fx & (Fx.Water | Fx.Oil | Fx.Acid)) != 0) return Squirt;
        if ((s.fx & Fx.Fire) != 0) return Flame;
        if (s.tag == "RKT" || s.tag == "FRAG") return Rocket;
        return s.tag == "RAIL" ? Rail : Zap;
    }

    // ---------- music ----------
    static readonly Dictionary<int, AudioClip> songs = new Dictionary<int, AudioClip>();

    // Sixteen bars of dark electro, stereo, looping: kick, snare, hats, a driving bass, an arpeggio and a slow pad.
    public static AudioClip Music(int depth)
    {
        depth %= 4;
        if (songs.TryGetValue(depth, out var song)) return song;
        const int rate = 32000, bars = 16;
        float bpm = new[] { 104f, 112f, 100f, 124f }[depth], beat = 60 / bpm, sixteenth = beat / 4;
        float root = new[] { 55f, 49f, 43.65f, 36.71f }[depth] ;
        int[][] chords = { new[] { 0, 3, 7, 10 }, new[] { -4, 0, 3, 7 }, new[] { 3, 7, 10, 14 }, new[] { -2, 2, 5, 9 } };
        int n = (int)(bars * 4 * beat * rate);
        float[] left = new float[n], right = new float[n], echo = new float[(int)(sixteenth * 3 * rate)];
        var rng = new System.Random(41 + depth);
        float bassLow = 0, padL = 0, padR = 0, hatLast = 0, snareLast = 0;
        int echoAt = 0;
        float Note(float semis) => root * Mathf.Pow(2, semis / 12);
        for (int pass = 0; pass < 2; pass++)          // the first pass only fills the echo, so the loop has no seam
            for (int i = pass == 0 ? n - rate * 3 : 0; i < n; i++)
            {
                float t = i / (float)rate;
                int step = (int)(t / sixteenth), bar = step / 16, inBar = step % 16;
                float ts = t - step * sixteenth, tb = t % beat, noise = (float)rng.NextDouble() * 2 - 1;
                var chord = chords[(bar / 2) % 4];
                int section = bar / 4;                     // builds: pad, then drums, then everything, then a breather
                float duck = section == 0 ? 1 : .35f + .65f * Mathf.Clamp01(tb / (beat * .7f));

                float drum = 0;
                if (section > 0) drum += Sine(Sweep(tb, 160, 46, .025f)) * Env(tb, .002f, .11f) * .55f;
                if (section > 0 && (inBar / 4) % 2 == 1) { float sn = noise - snareLast * .6f; drum += (sn * .5f + Sine(tb * 186) * .4f) * Env(tb, .001f, .07f) * .26f; }
                snareLast = noise;
                float hat = (noise - hatLast) * Env(ts, .001f, inBar % 4 == 2 ? .045f : .012f) * (section == 0 ? .025f : inBar % 2 == 0 ? .09f : .055f);
                hatLast = noise;

                float bassNote = Note(chord[0] + (inBar % 8 == 6 ? 12 : 0));
                float raw = Saw(t * bassNote) + Saw(t * bassNote * 1.006f) * .7f + Square(t * bassNote * .5f) * .4f;
                bassLow += (raw - bassLow) * Mathf.Min(1, (.02f + .11f * Env(ts, .002f, .05f)) * (section == 3 ? .5f : 1));
                float bass = section > 0 && inBar % 2 == 0 || section > 1 && inBar % 4 == 3 ? bassLow * Env(ts, .004f, .13f) * .24f * duck : 0;

                float arpNote = Note(chord[(step * 3 + bar) % 4] + 24 + (step % 7 == 0 ? 12 : 0));
                float arp = section == 2 || section == 1 && inBar % 4 < 2 || section == 3 && inBar % 8 == 0 ? (Square(t * arpNote) * .35f + Sine(t * arpNote * 2) * .65f) * Env(ts, .002f, .05f) * .09f : 0;
                float echoed = echo[echoAt];
                echo[echoAt] = arp + echoed * .48f;
                echoAt = (echoAt + 1) % echo.Length;

                float pl = 0, pr = 0;
                for (int k = 0; k < 3; k++) { float f = Note(chord[k] + 12); pl += Saw(t * f * 1.004f + k * .3f); pr += Saw(t * f * .996f + k * .7f); }
                float open = .025f + .018f * Sine(t / (beat * 32));
                padL += (pl - padL) * open; padR += (pr - padR) * open;
                float swell = Mathf.Clamp01((t % (beat * 8)) / .8f) * Mathf.Clamp01((beat * 8 - t % (beat * 8)) / .8f);
                float pad = .075f * swell * duck, sub = Sine(t * Note(chord[0])) * .09f * duck;

                if (pass == 0) continue;
                float mid = drum + bass + sub;
                left[i] = Drive(mid + hat * .7f + arp + echoed * (step % 2 == 0 ? 1 : .35f) + padL * pad, 1.2f) * .7f;
                right[i] = Drive(mid + hat * 1.2f + arp * .7f + echoed * (step % 2 == 0 ? .35f : 1) + padR * pad, 1.2f) * .7f;
            }
        var data = new float[n * 2];
        for (int i = 0; i < n; i++) { data[i * 2] = left[i]; data[i * 2 + 1] = right[i]; }
        song = AudioClip.Create("music" + depth, n, 2, rate, false);
        song.SetData(data, 0);
        return songs[depth] = song;
    }
}
