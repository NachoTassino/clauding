// Every sound is synthesized, so there are no audio files. Create it from a click: browsers block audio before one.
export function createSound() {
  const ac = new AudioContext(), master = ac.createGain();
  master.gain.value = .5; master.connect(ac.destination);
  const noise = ac.createBuffer(1, ac.sampleRate, ac.sampleRate), data = noise.getChannelData(0);
  for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;

  // source -> optional lowpass -> fading gain
  function play(source, peak, length, cutoff, delay = 0) {
    const t = ac.currentTime + delay, gain = ac.createGain();
    gain.gain.setValueAtTime(peak, t); gain.gain.exponentialRampToValueAtTime(.001, t + length);
    if (cutoff) {
      const filter = ac.createBiquadFilter();
      filter.frequency.value = cutoff; source.connect(filter).connect(gain);
    } else source.connect(gain);
    gain.connect(master); source.start(t); source.stop(t + length);
  }
  function tone(type, from, to, peak, length, delay = 0) {
    const osc = ac.createOscillator(), t = ac.currentTime + delay;
    osc.type = type;
    osc.frequency.setValueAtTime(from, t); osc.frequency.exponentialRampToValueAtTime(to, t + length);
    play(osc, peak, length, 0, delay);
  }
  const burst = (peak, length, cutoff) => play(new AudioBufferSourceNode(ac, {buffer: noise}), peak, length, cutoff);

  const hum = ac.createOscillator(), muffle = ac.createBiquadFilter(), level = ac.createGain();
  hum.type = 'sawtooth'; hum.frequency.value = 55; muffle.frequency.value = 220; level.gain.value = .12;
  hum.connect(muffle).connect(level).connect(master); hum.start();

  return {
    engine(speed) { hum.frequency.setTargetAtTime(30 + speed, ac.currentTime, .1); muffle.frequency.setTargetAtTime(100 + speed * 6, ac.currentTime, .1); },
    shot: () => tone('square', 900, 120, .12, .13),
    hit: volume => { burst(.6 * volume, .35, 1400); tone('sine', 160, 45, .4 * volume, .25); },
    crash: () => { burst(.9, .6, 600); tone('sine', 110, 30, .7, .5); },
    gate: () => { tone('triangle', 660, 660, .25, .18); tone('triangle', 990, 990, .25, .3, .09); },
    mute: on => master.gain.setTargetAtTime(on ? 0 : .5, ac.currentTime, .02),
    pause: on => on ? ac.suspend() : ac.resume()
  };
}
