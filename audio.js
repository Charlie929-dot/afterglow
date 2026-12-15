let ctx,
  gain,
  playing = false;
export function waves() {
  if (!ctx) {
    ctx = new AudioContext();
    gain = ctx.createGain();
    gain.gain.value = 0;
    gain.connect(ctx.destination);
    const buffer = ctx.createBuffer(1, ctx.sampleRate * 9, ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    for (const speed of [0.093, 0.153]) {
      const noise = ctx.createBufferSource(),
        filter = ctx.createBiquadFilter();
      noise.buffer = buffer;
      noise.loop = true;
      filter.frequency.value = 650;
      const lfo = ctx.createOscillator(),
        depth = ctx.createGain();
      lfo.frequency.value = speed;
      depth.gain.value = 480;
      lfo.connect(depth).connect(filter.frequency);
      noise.connect(filter).connect(gain);
      noise.start(0, speed * 10);
      lfo.start();
    }
  }
  ctx.resume();
  playing = !playing;
  gain.gain.setTargetAtTime(playing ? 0.21 : 0, ctx.currentTime, 0.19);
  return playing;
}
