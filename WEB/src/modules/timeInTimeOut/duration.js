// Break and working durations as the Time In - Out card writes them: "27s", "3m 47s", "1h 15m", "1h 5m 12s".
// Exact to the second; zero seconds are left out once there are minutes or hours ("1h 15m", "3m").
// Used by the card and by the Movement Register, so a break reads the same everywhere.
export function durationText (seconds) {
  const total = Math.max(0, Math.floor(Number(seconds) || 0));
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const secs = total % 60;
  const parts = [];
  if (hours) parts.push(`${hours}h`);
  if (minutes || hours) parts.push(`${minutes}m`);
  if (secs || !parts.length) parts.push(`${secs}s`);
  return parts.join(" ");
}
