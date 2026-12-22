using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Every sound and the music are synthesised here: bent metal tones, filtered noise, deep sub and very large rooms.
public static class Sound
{
    const int Rate = 44100;
    public static AudioClip Zap, Rail, Rocket, Flame, Squirt, Arc, Blink, Void, EnemyShot, Boom, Hit, Hurt, Coin, Pickup, Splash, Kick, Death,
        Portal, Jet, Click, Select, Step, Land, Throw, Alert, Die, Bite;
    public static AudioClip[] Unknown;                    // things heard out in the dark
    public static readonly Dictionary<string, AudioClip> All = new Dictionary<string, AudioClip>();
    static readonly System.Random R = new System.Random(7);
    static float Noise() => (float)R.NextDouble() * 2 - 1;

    // ---------- building blocks ----------
    static float Sine(float phase) => Mathf.Sin(phase * Mathf.PI * 2);
    static float Env(float t, float attack, float decay) => t < 0 ? 0 : t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
    static float Drive(float v, float gain) => (float)Math.Tanh(v * gain);
    static float Swell(float t, float length) { float s = Mathf.Sin(Mathf.Clamp01(t / length) * Mathf.PI); return s * s; }

    // frequency sweeping from a to b, integrated so the pitch stays clean
    static float Sweep(float t, float a, float b, float time) => b * t + (a - b) * time * (1 - Mathf.Exp(-t / time));

    // one sine bending another: metal, plasma and throats
    static float Fm(float phase, float ratio, float depth) => Sine(phase + depth / (Mathf.PI * 2) * Sine(phase * ratio));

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

    // a hall: damped echoes, then smeared so they don't ring; `loop` carries the tail round to the start
    static float[] Room(float[] dry, float size, int side, int rate, bool loop = false)
    {
        var wet = new float[dry.Length];
        foreach (int ms in new[] { 31, 37, 41, 47, 53, 61 })
        {
            int d = (int)((ms + side * 1.7f) * size * rate / 1000);
            var line = new float[d]; float damp = 0; int at = 0;
            for (int pass = loop ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < dry.Length; i++)
                {
                    float echo = line[at];
                    damp += (echo - damp) * .35f;
                    line[at] = dry[i] + damp * .82f;
                    at = (at + 1) % d;
                    if (pass == 1) wet[i] += echo / 6;
                }
        }
        foreach (int ms in new[] { 13, 5 })
        {
            int d = (ms + side) * rate / 1000; var line = new float[d]; int at = 0;
            for (int pass = loop ? 0 : 1; pass < 2; pass++)
                for (int i = 0; i < wet.Length; i++)
                {
                    float held = line[at], v = wet[i] - held * .6f;
                    line[at] = v; at = (at + 1) % d;
                    if (pass == 1) wet[i] = held + v * .6f;
                }
        }
        return wet;
    }

    // a dry voice placed in the hall, a slightly different hall for each ear
    static AudioClip Make(string name, float seconds, float peak, Func<float, float> voice, float wet = .25f, float size = 1)
    {
        int body = (int)(seconds * Rate), length = body + (int)((wet > 0 ? .5f + size * .45f : 0) * Rate);
        var dry = new float[length];
        for (int i = 0; i < body; i++) dry[i] = voice(i / (float)Rate) * Mathf.Clamp01((body - i) / (Rate * .006f));
        float[] left = wet > 0 ? Room(dry, size, 0, Rate) : null, right = wet > 0 ? Room(dry, size, 1, Rate) : null;
        var data = new float[length * 2];
        float max = .0001f;
        for (int i = 0; i < length; i++)
        {
            data[i * 2] = dry[i] + (left != null ? left[i] * wet : 0); data[i * 2 + 1] = dry[i] + (right != null ? right[i] * wet : 0);
            max = Mathf.Max(max, Mathf.Abs(data[i * 2]), Mathf.Abs(data[i * 2 + 1]));
        }
        int fade = Mathf.Min(length, Rate / 20);
        for (int i = 0; i < data.Length; i++) data[i] *= peak / max * Mathf.Clamp01((length - i / 2) / (float)fade);
        var clip = AudioClip.Create(name, length, 2, Rate, false);
        clip.SetData(data, 0);
        return All[name] = clip;
    }

    public static void Init()
    {
        if (Zap) return;
#if !UNITY_WEBGL || UNITY_EDITOR
        for (int k = 0; k < 4; k++) Render(k);                 // all four songs ahead, off the main thread
#endif
        // weapons
        { var f = new Filter(); var g = new Filter(); Zap = Make("zap", .28f, .4f, t => Fm(Sweep(t, 700, 110, .06f), 1.41f, 2.5f * Env(t, .001f, .07f)) * Env(t, .002f, .07f) * .7f + Sine(Sweep(t, 160, 48, .04f)) * Env(t, .002f, .09f) * .8f + f.High(Noise(), 4000) * Env(t, .001f, .008f) * .5f + g.Band(Noise(), 2400 * Mathf.Exp(-t * 9) + 400, 6) * Env(t, .004f, .08f) * .35f, .35f, .9f); }
        { var f = new Filter(); Rail = Make("rail", .8f, .52f, t => Drive(Sine(Sweep(t, 900, 34, .05f)) * Env(t, .001f, .28f), 2.5f) + (Sine(t * 1187) + Sine(t * 1733) * .7f + Sine(t * 2957) * .4f) * Env(t, .001f, .12f) * .14f + f.High(Noise(), 2500) * Env(t, .001f, .035f) * .8f, .6f, 1.9f); }
        { var f = new Filter(); Rocket = Make("rocket", 1f, .5f, t => f.Low(Noise(), 250 + 1800 * Env(t, .18f, .3f), 1.1f) * Env(t, .06f, .32f) * 1.4f + Sine(Sweep(t, 130, 38, .2f)) * Env(t, .01f, .25f) + Fm(t * 61, 2.01f, 1.5f) * Env(t, .1f, .2f) * .25f, .3f, 1.2f); }
        { var f = new Filter(); Flame = Make("flame", .5f, .36f, t => f.Band(Noise(), 420 + 260 * Sine(t * 7), .9f) * Env(t, .06f, .16f) + Sine(t * 57) * Env(t, .05f, .15f) * .25f, .25f, 1.1f); }
        { var f = new Filter(); Squirt = Make("squirt", .34f, .32f, t => f.Band(Noise(), 700 + 500 * Fm(t * 11, 1.7f, 1), 7) * Env(t, .02f, .11f) + Sine(Sweep(t, 90, 210, .1f)) * Env(t, .01f, .08f) * .4f, .2f); }
        { var f = new Filter(); var g = new Filter(); Arc = Make("arc", .45f, .45f, t => (f.Band(Noise() > .9f ? Noise() * 3 : 0, 3200, 1.6f) + g.Low(Fm(t * 96, 3.02f, 2.2f), 900) * .6f) * Env(t, .002f, .13f), .4f, 1.1f); }
        { var f = new Filter(); Blink = Make("blink", .55f, .4f, t => { float up = Mathf.Pow(Mathf.Clamp01(t / .45f), 3) * Mathf.Clamp01((.5f - t) * 20); return (f.Band(Noise(), 300 + 6000 * t * t, 4) * .6f + Fm(t * 220 * (1 + t * t * 3), 1.5f, 1) * .5f) * up + Sine(t * 52) * Env(t - .45f, .002f, .05f); }, .7f, 1.8f); }
        { var f = new Filter(); Void = Make("void", 1.3f, .5f, t => Fm(Sweep(t, 110, 26, .5f), .5f, 1.6f) * Env(t, .2f, .45f) + f.Low(Noise(), 1400 * Mathf.Exp(-t * 4) + 50, 3) * Env(t, .25f, .3f), .6f, 2.4f); }
        { var f = new Filter(); EnemyShot = Make("enemyshot", .38f, .36f, t => Fm(Sweep(t, 340, 70, .12f), 2.76f, 3 * Env(t, .01f, .12f)) * Env(t, .01f, .1f) + f.Band(Noise(), 900, 5) * Env(t, .002f, .07f) * .4f, .4f, 1.3f); }

        // impacts
        { var f = new Filter(); var g = new Filter(); Boom = Make("boom", 2.2f, .9f, t => Drive(Sine(Sweep(t, 95, 26, .14f)) * Env(t, .003f, .55f) * 1.6f + f.Low(Noise(), 1800 * Mathf.Exp(-t * 4) + 70) * Env(t, .002f, .4f) * 1.8f, 1.6f) + g.Band(Noise() > .97f ? Noise() * 4 : 0, 1700, 2) * Env(t, .15f, .6f) * .4f, .7f, 2.6f); }
        { var f = new Filter(); Hit = Make("hit", .2f, .38f, t => Sine(Sweep(t, 220, 70, .02f)) * Env(t, .001f, .045f) + (Sine(t * 1213) + Sine(t * 1907) * .6f) * Env(t, .001f, .03f) * .18f + f.Low(Noise(), 1800) * Env(t, .001f, .02f), .3f); }
        { var f = new Filter(); Hurt = Make("hurt", .45f, .55f, t => Drive(Sine(Sweep(t, 140, 45, .06f)) + f.Low(Noise(), 700) * 1.6f, 2) * Env(t, .003f, .1f) + Fm(t * 310, 1.31f, 2) * Env(t, .02f, .08f) * .15f, .3f); }
        { var f = new Filter(); Splash = Make("splash", .7f, .42f, t => f.Band(Noise(), 1100 * Mathf.Exp(-t * 5) + 250, 1.2f) * Env(t, .015f, .18f) + Sine(Sweep(t % .11f, 220, 620, .05f)) * Env(t % .11f, .006f, .02f) * Env(t, .05f, .18f) * .35f, .35f, 1.2f); }
        { var f = new Filter(); Kick = Make("kick", .3f, .55f, t => f.Band(Noise(), 250 + 2200 * t, 1.5f) * Env(t, .06f, .05f) * .7f + Sine(Sweep(t, 120, 40, .035f)) * Env(t, .004f, .09f), .25f); }
        { var f = new Filter(); Step = Make("step", .14f, .24f, t => f.Low(Noise(), 480) * Env(t, .004f, .028f) * 1.6f + Sine(Sweep(t, 90, 45, .02f)) * Env(t, .002f, .03f), .22f); }
        { var f = new Filter(); Land = Make("land", .4f, .48f, t => Sine(Sweep(t, 85, 32, .04f)) * Env(t, .003f, .11f) + f.Low(Noise(), 420) * Env(t, .003f, .08f), .3f, 1.2f); }
        { var f = new Filter(); Throw = Make("throw", .35f, .3f, t => f.Band(Noise(), 350 + 1400 * Swell(t, .35f), 2.5f) * Swell(t, .35f), .25f); }

        // the suit and the things you find
        Coin = Make("coin", .25f, .2f, t => (Sine(t * 2093) + Sine(t * 3187) * .5f) * Env(t, .004f, .05f), .7f, 1.6f);
        Pickup = Make("pickup", 1.1f, .34f, t => (Sine(t * 392) + Sine(t * 587.9f) * .7f + Sine(t * 882.6f) * .5f + Sine(t * 1481) * .25f * (1 + Sine(t * 9))) * Swell(t, 1.1f) * (1 - t / 1.4f), .8f, 1.8f);
        { var f = new Filter(); Portal = Make("portal", 2.6f, .46f, t => (Fm(Sweep(t, 40, 130, 1.5f), 1.5f, 2) * .7f + f.Band(Noise(), 200 + 900 * t, 5) * .5f + Sine(t * 659.3f) * .12f * (1 + Sine(t * 5.3f)) + Sine(t * 987.8f) * .08f) * Swell(t, 2.6f), .8f, 2.6f); }
        { var f = new Filter(); Death = Make("death", 3.2f, .65f, t => (Fm(Sweep(t, 150, 28, 1.1f), 1.49f, 1.2f) + Sine(Sweep(t, 75, 24, 1.1f))) * Env(t, .02f, 1.1f) + f.Band(Noise(), 500, 2) * Swell(t % 1.3f, 1.3f) * Env(t, .4f, .9f) * .6f, .75f, 2.8f); }
        { var f = new Filter(); Click = Make("click", .06f, .22f, t => Sine(t * 620) * Env(t, .001f, .01f) + f.High(Noise(), 3000) * Env(t, .0005f, .003f) * .5f, .12f, .5f); }
        { var f = new Filter(); Select = Make("select", .14f, .22f, t => f.Band(Noise(), 1500, 8) * Env(t, .002f, .02f) + Sine(Sweep(t, 300, 180, .03f)) * Env(t, .002f, .025f) * .6f, .25f, .7f); }

        // creatures
        { var f = new Filter(); Alert = Make("alert", .8f, .36f, t => Fm(Sweep(t, 180, 620, .25f) + .25f * Sine(t * 23), 1.87f, 1 + 2.5f * Swell(t, .8f)) * Swell(t, .8f) + f.Band(Noise(), 2600, 6) * Swell(t, .8f) * .35f, .6f, 1.9f); }
        { var f = new Filter(); Die = Make("die", 1.2f, .5f, t => Drive(Fm(Sweep(t, 260, 42, .35f), .51f, 2.4f) * (1 + .5f * Sine(t * 17)), 1.6f) * Env(t, .01f, .35f) + f.Band(Noise(), 1300 * Mathf.Exp(-t * 3) + 180, 3) * Env(t, .005f, .3f) * .6f, .55f, 1.8f); }
        { var f = new Filter(); Bite = Make("bite", .24f, .45f, t => f.Band(Noise(), 1700, 2) * (Env(t, .002f, .02f) + Env(t - .07f, .002f, .035f)) + Sine(Sweep(t, 200, 55, .03f)) * Env(t, .002f, .07f) * .8f, .25f); }

        // far off and unexplained: hull groaning, something growling, breathing on the comms, knocking from outside
        var a = Make("groan", 3.8f, .45f, t => Fm(t * (44 - 6 * t / 3.8f), 2.31f, 1.4f + 2 * Swell(t, 3.8f)) * Swell(t, 3.8f) * (.7f + .3f * Sine(t * 2.3f)), 1.1f, 3.4f);
        AudioClip b;
        { var f = new Filter(); b = Make("growl", 2.4f, .4f, t => Drive(Fm(Sweep(t, 74, 46, 1.2f), .5f, 2.6f) * (.55f + .45f * Sine(t * 27)) + f.Low(Noise(), 260) * 1.4f, 1.8f) * Swell(t, 2.4f), .9f, 3f); }
        AudioClip c, d;
        { var f = new Filter(); var g = new Filter(); c = Make("whisper", 2.4f, .24f, t => (f.Band(Noise(), 800 + 500 * Sine(t * 2.3f), 9) + g.Band(Noise(), 2100 + 700 * Sine(t * 1.6f), 11) * .6f) * Swell(t % .8f, .8f) * Swell(t, 2.4f), 1f, 2.4f); }
        { var f = new Filter(); d = Make("knock", 1.8f, .42f, t => { float v = 0; foreach (float at in new[] { 0f, .52f, 1.31f }) v += (Sine(Sweep(t - at, 150, 62, .025f)) + Sine((t - at) * 397) * .2f) * Env(t - at, .002f, .07f); return v + f.Low(Noise(), 700) * (Env(t, .001f, .02f) + Env(t - .52f, .001f, .02f) + Env(t - 1.31f, .001f, .02f)); }, .9f, 3.2f); }
        Unknown = new[] { a, b, c, d };

        // the thruster: a seamless loop of muffled roar and rumble
        {
            var f = new Filter(); var g = new Filter();
            int n = Rate * 2, over = Rate / 4;
            var raw = new float[n + over];
            for (int i = 0; i < raw.Length; i++) { float t = i / (float)Rate; raw[i] = f.Low(Noise(), 300 + 70 * Sine(t * 7), 1.1f) * .9f + g.Band(Noise(), 1300, 3) * .07f + Sine(t * 47) * .2f; }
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
        if ((s.fx & (Fx.Water | Fx.Oil | Fx.Acid | Fx.Cryo | Fx.Thermite | Fx.Lift | Fx.Oxy | Fx.Hydro)) != 0) return Squirt;
        if ((s.fx & Fx.Fire) != 0) return Flame;
        if (s.tag == "RKT" || s.tag == "FRAG") return Rocket;
        return s.tag == "RAIL" ? Rail : Zap;
    }

    // ---------- music ----------
    const int MusicRate = 22050;
    static readonly AudioClip[] songs = new AudioClip[4];
    static readonly Task<float[]>[] renders = new Task<float[]>[4];
#if UNITY_WEBGL && !UNITY_EDITOR
    static Task<float[]> Render(int depth) => renders[depth] ?? (renders[depth] = Task.FromResult(Compose(depth)));    // no threads in the browser: composed when first needed
#else
    static Task<float[]> Render(int depth) => renders[depth] ?? (renders[depth] = Task.Run(() => Compose(depth)));
#endif
    public static bool MusicReady(int depth) => Render(depth % 4).IsCompleted;

    // A minute of dark ambient, stereo, looping: a drone, slow uneasy chords, wind, far glints of melody, and lower down a slow pulse.
    public static AudioClip Music(int depth)
    {
        depth %= 4;
        if (songs[depth]) return songs[depth];
        var data = Render(depth).Result;
        var song = AudioClip.Create("music" + depth, data.Length / 2, 2, MusicRate, false);
        song.SetData(data, 0);
        return songs[depth] = song;
    }

    // runs off the main thread: no shared random numbers, no engine objects
    static float[] Compose(int depth)
    {
        const int rate = MusicRate;
        const float length = 56;
        int n = (int)(length * rate);
        float[] left = new float[n], right = new float[n], send = new float[n];
        var rng = new System.Random(41 + depth);
        float Rand() => (float)rng.NextDouble();
        float root = new[] { 41.2f, 38.9f, 36.7f, 34.6f }[depth];
        // every pitch and swell fits the loop a whole number of times, so the seam can't be heard
        float Fit(float hz) => Mathf.Round(hz * length) / length;
        float Note(float semis) => Fit(root * Mathf.Pow(2, semis / 12));
        float Cycle(float t, float times, float shift = 0) => .5f - .5f * Mathf.Cos((t * times / length + shift) * Mathf.PI * 2);

        // the bed: a drone grinding against its own semitone, a cluster that slowly opens its mouth, thin high strings.
        // Nothing wavers and nothing is in a friendly key.
        float[] drone = { Note(0), Note(1), Note(12), Note(13), Note(18) };
        float[] cluster = { Note(12), Note(13), Note(18), Note(19) };
        float thin = Note(60), thinner = Note(61);
        float muffledL = 0, muffledR = 0, grit = 0;
        for (int i = -rate; i < n; i++)                        // a second of run-in settles the filters
        {
            float t = (i < 0 ? i + n : i) / (float)rate;
            float low = Sine(t * drone[0]) + Sine(t * drone[1]) * .75f + Sine(t * drone[2]) * .3f + Sine(t * drone[3]) * .22f + Sine(t * drone[4]) * .2f * Cycle(t, 2);
            low = Drive(low, 1.5f) * (.11f + .05f * Cycle(t, 3));
            float sl = 0, sr = 0;
            for (int k = 0; k < 4; k++)
            {
                float swell = Cycle(t, 1 + k % 2, k * .29f);
                sl += ((t * cluster[k]) % 1 - .5f) * swell; sr += ((t * Fit(cluster[k] * 1.007f) + .4f) % 1 - .5f) * swell;
            }
            float open = .025f + .05f * Cycle(t, 1, .5f) * Cycle(t, 1, .5f);
            muffledL += (sl - muffledL) * open; muffledR += (sr - muffledR) * open;
            grit += ((Rand() * 2 - 1) - grit) * .004f;                 // the strings' bow catches unevenly
            float strings = (Sine(t * thin) + Sine(t * thinner)) * Mathf.Pow(Cycle(t, 2, .25f), 3) * (.6f + grit * 8) * (.004f + depth * .001f);
            if (i < 0) continue;
            left[i] = low + muffledL * .1f + strings; right[i] = low + muffledR * .1f - strings * .6f;
            send[i] = (muffledL + muffledR) * .04f + strings * 1.5f;
        }

        // a hollow wind, barely there
        foreach (var ear in new[] { left, right })
        {
            var f = new Filter();
            int over = rate * 2;
            var wind = new float[n + over];
            float turn = Rand() * 6;
            for (int i = 0; i < wind.Length; i++)
            {
                float t = i / (float)rate;
                // the filter is tuned for the effects' sample rate, hence the halved pitches
                wind[i] = f.Band(Rand() * 2 - 1, 120 + 50 * Mathf.Sin(t * .23f + turn), 5) * (.5f + .5f * Mathf.Sin(t * .17f + turn * 2));
            }
            for (int i = 0; i < n; i++) ear[i] += (i < over ? Mathf.Lerp(wind[n + i], wind[i], i / (float)over) : wind[i]) * .08f;
        }

        // one-off sounds wrap past the end of the loop back to its start
        void Play(float at, float seconds, float gain, float pan, float toRoom, Func<float, float> voice)
        {
            int from = (int)(at * rate);
            for (int i = 0; i < (int)(seconds * rate); i++)
            {
                int k = (from + i) % n; float v = voice(i / (float)rate) * gain;
                left[k] += v * (1 - pan); right[k] += v * pan; send[k] += v * toRoom;
            }
        }
        // a heartbeat, the whole way down, quicker the deeper you go
        int beats = (int)(length / new[] { 2.4f, 1.9f, 1.5f, 1.12f }[depth]);
        for (int k = 0; k < beats; k++)
            foreach (float late in new[] { 0f, .27f })
                Play(k * length / beats + late, .5f, late > 0 ? .2f : .3f, .5f, .12f, t => Sine(Sweep(t, 115, 40, .035f)) * Env(t, .004f, .09f));
        // something breathing close by
        for (int k = 0; k < 7; k++)
        {
            var f = new Filter();
            Play(k * 8 + 2.5f, 4.6f, .1f, k % 3 == 0 ? .2f : .72f, .5f, t =>
                f.Band(Rand() * 2 - 1, t < 1.8f ? 210 + 60 * t : 190 - 25 * (t - 1.8f), 3.5f) * (t < 1.8f ? Swell(t, 1.8f) * .6f : Swell(t - 2.1f, 2.5f)));
        }
        // metal being dragged, slowly, somewhere
        for (int k = 0; k < 3 + depth; k++)
        {
            float f = Note(new[] { 24, 25, 30, 31 }[rng.Next(4)]), long_ = 4 + Rand() * 3;
            Play(Rand() * length, long_, .03f, Rand() < .5f ? .1f : .9f, 1.4f, t => Fm(Sweep(t, f, f * .9f, long_), 1.4142f, 1 + 3 * Swell(t, long_)) * Swell(t, long_) * Swell(t, long_));
        }
        // dry clicking, in bursts that hurry
        for (int k = 0; k < 2 + depth; k++)
        {
            float at = Rand() * length, gap = .16f, pan = Rand() < .5f ? .15f : .85f;
            for (int c = 0; c < 9; c++, at += gap, gap *= .84f)
            {
                var f = new Filter();
                Play(at, .05f, .09f, pan, .8f, t => f.Band(Rand() * 2 - 1, 900, 9) * Env(t, .001f, .006f));
            }
        }
        // once a loop, it comes for you: a swell that climbs, cuts to nothing, and lands
        {
            var f = new Filter(); float high = Note(37), climb = length * .78f;
            Play(climb, 7, .075f, .5f, .15f, t => (f.Band(Rand() * 2 - 1, 100 + 90 * t * t, 3) * .7f + (Sine(Sweep(t, high, high * 1.5f, 6)) + Sine(Sweep(t, high * 1.06f, high * 1.62f, 6))) * .35f) * Mathf.Pow(t / 7, 3) * Mathf.Clamp01((7 - t) * 40));
            Play(climb + 7.8f, 6, .5f, .5f, .7f, t => Drive(Fm(Sweep(t, 90, root, .2f), .5f, 2.2f * Env(t, .005f, .5f)), 1.6f) * Env(t, .004f, 1.3f));
        }

        float[] roomL = Room(send, 3.2f, 0, rate, true), roomR = Room(send, 3.2f, 1, rate, true);
        var data = new float[n * 2];
        for (int i = 0; i < n; i++) { data[i * 2] = Drive(left[i] + roomL[i] * .9f, 1) * .8f; data[i * 2 + 1] = Drive(right[i] + roomR[i] * .9f, 1) * .8f; }
        return data;
    }
}
