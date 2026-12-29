/** "62:30" or "1:02:30" in seconds. Null when it is not a time of a video. */
export function parseClock(text: string): number | null {
  const parts = /^(?:(\d{1,2}):([0-5]\d)|(\d{1,3})):([0-5]\d)$/.exec(text);
  if (!parts) return null;
  const [, hours = "0", minutes, onlyMinutes = "0", seconds] = parts;
  return (
    Number(hours) * 3600 + Number(minutes ?? onlyMinutes) * 60 + Number(seconds)
  );
}

export function formatClock(total: number): string {
  const two = (value: number) => String(value).padStart(2, "0");
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor(total / 60) % 60;
  const seconds = two(total % 60);
  return hours > 0
    ? `${hours}:${two(minutes)}:${seconds}`
    : `${minutes}:${seconds}`;
}
