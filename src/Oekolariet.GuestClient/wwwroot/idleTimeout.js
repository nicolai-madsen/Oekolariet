
const events = ["pointerdown", "keydown", "wheel"];
let timer = null;
let dotNet = null;
let timeout = 0;

export function reset() {
  clearTimeout(timer);
  timer = setTimeout(() => dotNet?.invokeMethodAsync("OnIdle"), timeout);
}

export function start(dotNetRef, timeoutMs) {
  stop();
  dotNet = dotNetRef;
  timeout = timeoutMs;

  // capture: true = we see the event before any element handles it, also during the quiz drag
  events.forEach(e => document.addEventListener(e, reset, { capture: true, passive: true }));
  reset();
}

export function stop() {
  clearTimeout(timer);
  events.forEach(e => document.removeEventListener(e, reset, { capture: true }));
  dotNet = null;
}
