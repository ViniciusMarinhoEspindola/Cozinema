const REPEAT_MS = 1500;

let context: AudioContext | undefined;

/** Browsers only allow sound after a touch or a key, so this is called on each of them. */
export function unlockSound() {
  if (typeof AudioContext === "undefined") return;
  context ??= new AudioContext();
  if (context.state !== "running") context.resume().catch(() => {});
}

function beep() {
  if (context?.state !== "running") return;
  // Two short notes, made here so there is no sound file to download.
  for (const [delay, frequency] of [
    [0, 880],
    [0.25, 1175],
  ] as const) {
    const start = context.currentTime + delay;
    const oscillator = context.createOscillator();
    const volume = context.createGain();
    oscillator.frequency.value = frequency;
    volume.gain.setValueAtTime(0.0001, start);
    volume.gain.exponentialRampToValueAtTime(0.5, start + 0.02);
    volume.gain.exponentialRampToValueAtTime(0.0001, start + 0.22);
    oscillator.connect(volume).connect(context.destination);
    oscillator.start(start);
    oscillator.stop(start + 0.25);
  }
}

/** Sound and vibration, where they exist, until the returned function is called. */
export function startAlarm(): () => void {
  const canVibrate = "vibrate" in navigator;
  const ring = () => {
    beep();
    if (canVibrate) navigator.vibrate([300, 150, 300]);
  };
  ring();
  const interval = setInterval(ring, REPEAT_MS);
  return () => {
    clearInterval(interval);
    if (canVibrate) navigator.vibrate(0);
  };
}
