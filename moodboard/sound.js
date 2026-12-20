// Every sound is synthesized, so there are no audio files. Create it from a click: browsers block audio before one.
// Space feel comes from three things: a long dark reverb, a slow echo, and an engine made of filtered noise and a sub drone
// (a pitched oscillator that follows speed is what made it sound like a car).
export function createSound() {
  const ac = new AudioContext(), LEVEL = .8;
  const master = new GainNode(ac, {gain: LEVEL}), limiter = new DynamicsCompressorNode(ac, {threshold: -14, ratio: 8});
  master.connect(limiter).connect(ac.destination);

  const buffer = (seconds, sample, channels = 1) => {
    const b = ac.createBuffer(channels, ac.sampleRate * seconds, ac.sampleRate);
    for (let c = 0; c < channels; c++) { const d = b.getChannelData(c); for (let i = 0; i < d.length; i++) d[i] = sample(i / d.length); }
    return b;
  };
  const white = buffer(2, () => Math.random() * 2 - 1);
  let walk = 0;
  const brown = buffer(4, () => (walk = (walk + .02 * (Math.random() * 2 - 1)) / 1.02) * 3.5);

  const reverb = new ConvolverNode(ac, {buffer: buffer(5, t => (Math.random() * 2 - 1) * (1 - t) ** 4, 2)});
  reverb.connect(new GainNode(ac, {gain: .8})).connect(master);
  const echo = new DelayNode(ac, {delayTime: .37, maxDelayTime: 1}), feedback = new GainNode(ac, {gain: .4}), dark = new BiquadFilterNode(ac, {frequency: 1600});
  echo.connect(dark).connect(feedback).connect(echo);
  dark.connect(reverb); dark.connect(new GainNode(ac, {gain: .5})).connect(master);

  // a node's way out: dry, into the reverb, into the echo, panned
  function route(node, {dry = 1, space = .4, delay = 0, pan = 0} = {}) {
    const p = new StereoPannerNode(ac, {pan});
    node.connect(p);
    for (const [to, k] of [[master, dry], [reverb, space], [echo, delay]]) if (k) p.connect(new GainNode(ac, {gain: k})).connect(to);
  }
  // one shot: source -> filters -> envelope -> route
  function voice(source, {peak, attack = .004, length, filters = [], out, wait = 0}) {
    const t = ac.currentTime + wait, env = new GainNode(ac, {gain: 0});
    env.gain.setValueAtTime(0, t); env.gain.linearRampToValueAtTime(peak, t + attack); env.gain.exponentialRampToValueAtTime(.0001, t + attack + length);
    filters.reduce((head, f) => head.connect(f), source).connect(env);
    route(env, out);
    source.start(t); source.stop(t + attack + length + .05);
    return t;
  }
  const sweep = (param, from, to, length, wait = 0) => { const t = ac.currentTime + wait; param.setValueAtTime(from, t); param.exponentialRampToValueAtTime(to, t + length); };
  const osc = (type, from, to, length, wait) => { const o = new OscillatorNode(ac, {type}); sweep(o.frequency, from, to, length, wait); return o; };
  const noise = buf => new AudioBufferSourceNode(ac, {buffer: buf, loop: true, loopStart: Math.random()});
  function lowpass(from, to, length, q = 1) { const f = new BiquadFilterNode(ac, {Q: q}); sweep(f.frequency, from, to, length); return f; }

  // ---- engine: sub drone, thrust rumble, a quiet ambient pad ----
  const loop = (source, filters, level, out) => {
    const gain = new GainNode(ac, {gain: level});
    filters.reduce((head, f) => head.connect(f), source).connect(gain);
    route(gain, out); source.start();
    return gain;
  };
  const subs = [36, 36.6].map(f => new OscillatorNode(ac, {frequency: f}));
  const subLevel = new GainNode(ac, {gain: .22});
  for (const s of subs) { s.connect(subLevel); s.start(); }
  route(subLevel, {dry: .9, space: .1});
  const thrustFilter = new BiquadFilterNode(ac, {frequency: 300, Q: .8});
  const thrust = loop(noise(brown), [thrustFilter], .3, {dry: .8, space: .25});
  const hissFilter = new BiquadFilterNode(ac, {type: 'bandpass', frequency: 2400, Q: 2});
  const hiss = loop(noise(white), [hissFilter], .006, {dry: .5, space: .5});
  const padFilter = new BiquadFilterNode(ac, {frequency: 500, Q: 3}), lfo = new OscillatorNode(ac, {frequency: .05}), depth = new GainNode(ac, {gain: 260});
  lfo.connect(depth).connect(padFilter.frequency); lfo.start();
  const padLevel = new GainNode(ac, {gain: .045});
  for (const f of [55, 82.6, 110.4, 164.4, 220.9]) { const o = new OscillatorNode(ac, {type: 'triangle', frequency: f}); o.connect(padFilter); o.start(); }
  padFilter.connect(padLevel); route(padLevel, {dry: .25, space: 1.2, delay: .3});

  let boosting = false;
  const NOTES = [0, 3, 5, 7, 10, 12, 15, 17, 19, 22].map(n => 440 * 2 ** (n / 12));
  return {
    engine(speed, boost) {
      const t = ac.currentTime;
      thrustFilter.frequency.setTargetAtTime(110 + speed * 9, t, .25);
      thrust.gain.setTargetAtTime(.22 + speed * .004, t, .25);
      hiss.gain.setTargetAtTime(.002 + speed * .00025, t, .3);
      subs.forEach((s, i) => s.frequency.setTargetAtTime(34 + speed * .05 + i * .6, t, .5));
      if (boost && !boosting) {   // whoosh: a resonant noise sweep into the reverb
        voice(noise(white), {peak: .35, attack: .25, length: 1.1, filters: [new BiquadFilterNode(ac, {type: 'bandpass', Q: 4, frequency: 200})], out: {dry: .5, space: .7}});
        const f = new BiquadFilterNode(ac, {type: 'bandpass', Q: 4});
        sweep(f.frequency, 180, 2600, 1);
        voice(noise(white), {peak: .3, attack: .2, length: 1, filters: [f], out: {dry: .4, space: .8, delay: .2}});
      }
      boosting = boost;
    },
    // laser: two falling sines a fifth apart, thrown into the echo
    shot(pan = 0) {
      voice(osc('sine', 1600, 160, .2), {peak: .14, length: .22, out: {dry: .6, space: .35, delay: .35, pan}});
      voice(osc('triangle', 2400, 240, .16), {peak: .05, length: .17, out: {dry: .4, space: .3, delay: .2, pan}});
    },
    hit(volume = 1, pan = 0) {
      voice(noise(white), {peak: .5 * volume, length: .7, filters: [lowpass(3500, 180, .6)], out: {dry: .7, space: .7, pan}});
      voice(osc('sine', 130, 32, .8), {peak: .55 * volume, length: .8, out: {dry: .9, space: .4, pan}});
    },
    // crash: deep boom, crunch, and an inharmonic metal ring left hanging in the reverb
    crash() {
      voice(noise(brown), {peak: .9, length: 1.1, filters: [lowpass(1200, 90, 1)], out: {dry: .9, space: .6}});
      voice(osc('sine', 75, 20, 1.3), {peak: .9, length: 1.3, out: {dry: 1, space: .3}});
      for (const f of [211, 547, 893, 1301]) voice(osc('sine', f, f * .97, 1.8), {peak: .045, attack: .01, length: 1.8, out: {dry: .3, space: 1, delay: .3}});
    },
    // gate: a short rising arpeggio that climbs with the count
    gate(count = 0) {
      for (let i = 0; i < 3; i++) {
        const f = NOTES[(count + i * 2) % NOTES.length];
        voice(osc('sine', f, f, 1.4, i * .07), {peak: .12, attack: .01, length: 1.4, wait: i * .07, out: {dry: .45, space: 1, delay: .4, pan: (i - 1) * .4}});
        voice(osc('triangle', f * 2, f * 2, .6, i * .07), {peak: .03, length: .6, wait: i * .07, out: {dry: .3, space: .8}});
      }
    },
    mute: on => master.gain.setTargetAtTime(on ? 0 : LEVEL, ac.currentTime, .02),
    pause: on => on ? ac.suspend() : ac.resume()
  };
}
