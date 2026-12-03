// Adafruit IO free plan allows 30 data points / minute.
// 4 feeds every 10 s = 24 points / minute, so telemetry is throttled here.
const USER = process.env.AIO_USERNAME;
const KEY = process.env.AIO_KEY;
const GROUP = process.env.AIO_GROUP || "towerdefense";
const INTERVAL = Number(process.env.TELEMETRY_INTERVAL_MS || 10000);
let last = 0;

export async function sendToAdafruit(values, force = false) {
  if (!USER || !KEY) return false;
  const now = Date.now();
  if (!force && now - last < INTERVAL) return false;
  last = now;
  const feeds = Object.entries(values)
    .filter(([, v]) => v !== undefined && v !== null)
    // Adafruit feed keys allow only lowercase letters, digits and dashes.
    .map(([key, value]) => ({ key: key.replace(/_/g, "-"), value: String(value) }));
  try {
    const r = await fetch(`https://io.adafruit.com/api/v2/${USER}/groups/${GROUP}/data`, {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-AIO-Key": KEY },
      body: JSON.stringify({ feeds }),
    });
    if (!r.ok) console.error("Adafruit error", r.status, await r.text());
    return r.ok;
  } catch (e) {
    console.error("Adafruit unreachable", e.message);
    return false;
  }
}
