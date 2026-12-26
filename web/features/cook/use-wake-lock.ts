import { useEffect, useState } from "react";

/** Keeps the screen on while the page is visible. Returns true when the browser does not allow it. */
export function useWakeLock(): boolean {
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let lock: WakeLockSentinel | undefined;
    let closed = false;

    async function request() {
      if (document.visibilityState !== "visible" || (lock && !lock.released))
        return;
      try {
        const next = await navigator.wakeLock.request("screen");
        if (closed) return void next.release();
        lock = next;
        setFailed(false);
      } catch {
        // Also here when "wakeLock" does not exist. Hiding the page meanwhile is not a refusal.
        if (!closed && document.visibilityState === "visible") setFailed(true);
      }
    }

    void request();
    // The browser drops the lock when the page is hidden.
    document.addEventListener("visibilitychange", request);
    return () => {
      closed = true;
      document.removeEventListener("visibilitychange", request);
      void lock?.release();
    };
  }, []);

  return failed;
}
