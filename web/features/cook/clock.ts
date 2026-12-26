/** "07:05". Rounds up, so it only shows 00:00 when the time is over. */
export function formatClock(ms: number): string {
  const seconds = Math.ceil(ms / 1000);
  const pad = (value: number) => String(value).padStart(2, "0");
  return `${pad(Math.floor(seconds / 60))}:${pad(seconds % 60)}`;
}

/** Empty in the first minute, when the end is still news. */
export function formatAgo(ms: number): string {
  const minutes = Math.floor(ms / 60_000);
  if (minutes < 1) return "";
  return minutes < 60
    ? `há ${minutes} min`
    : `há ${Math.floor(minutes / 60)} h`;
}
