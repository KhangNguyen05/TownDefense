import express from "express";
import bcrypt from "bcryptjs";
import jwt from "jsonwebtoken";
import { sendToAdafruit } from "./adafruit.js";

const JWT_SECRET = process.env.JWT_SECRET || "dev-secret-change-me";

export function createApp(pool) {
  const app = express();
  app.use(express.json({ limit: "256kb" }));
  app.use((req, _res, next) => { console.log(new Date().toISOString(), req.method, req.path); next(); });

  const auth = (req, res, next) => {
    const token = (req.headers.authorization || "").replace("Bearer ", "");
    try { req.user = jwt.verify(token, JWT_SECRET); next(); }
    catch { res.status(401).json({ error: "Unauthorized" }); }
  };
  const wrap = (fn) => (req, res) => fn(req, res).catch((e) => {
    console.error(e); res.status(500).json({ error: "Server error" });
  });

  app.get("/health", (_req, res) => res.json({ status: "ok", time: new Date().toISOString() }));

  // ---------- accounts ----------
  app.post("/api/register", wrap(async (req, res) => {
    const { username, password } = req.body || {};
    if (!username || !password || username.length > 32 || password.length < 4)
      return res.status(400).json({ error: "username (<=32) and password (>=4) required" });
    const exists = await pool.query("SELECT 1 FROM players WHERE username = $1", [username]);
    if (exists.rowCount) return res.status(409).json({ error: "Username taken" });
    const hash = await bcrypt.hash(password, 8);
    const { rows } = await pool.query(
      "INSERT INTO players(username, password_hash) VALUES ($1, $2) RETURNING id", [username, hash]);
    res.status(201).json({ token: jwt.sign({ id: rows[0].id, username }, JWT_SECRET), username });
  }));

  app.post("/api/login", wrap(async (req, res) => {
    const { username, password } = req.body || {};
    const { rows } = await pool.query("SELECT * FROM players WHERE username = $1", [username]);
    if (!rows.length || !(await bcrypt.compare(password || "", rows[0].password_hash)))
      return res.status(401).json({ error: "Wrong username or password" });
    res.json({ token: jwt.sign({ id: rows[0].id, username }, JWT_SECRET), username });
  }));

  // ---------- shared game config (same for every device) ----------
  app.get("/api/config", wrap(async (_req, res) => {
    const { rows } = await pool.query("SELECT key, value FROM config");
    res.json(Object.fromEntries(rows.map((r) => [r.key, r.value])));
  }));

  app.put("/api/config/:key", auth, wrap(async (req, res) => {
    const value = String(req.body?.value ?? "");
    const { rowCount } = await pool.query("UPDATE config SET value = $1 WHERE key = $2", [value, req.params.key]);
    if (!rowCount) return res.status(404).json({ error: "Unknown key" });
    res.json({ key: req.params.key, value });
  }));

  // ---------- cloud save: sync progress between devices ----------
  app.get("/api/save", auth, wrap(async (req, res) => {
    const { rows } = await pool.query("SELECT data, device, updated_at FROM saves WHERE player_id = $1", [req.user.id]);
    if (!rows.length) return res.status(404).json({ error: "No cloud save" });
    res.json(rows[0]);
  }));

  app.put("/api/save", auth, wrap(async (req, res) => {
    const data = req.body?.data;
    if (typeof data !== "string" || !data.length) return res.status(400).json({ error: "data (string) required" });
    const device = String(req.body?.device || "").slice(0, 64);
    const { rowCount } = await pool.query(
      "UPDATE saves SET data = $1, device = $2, updated_at = NOW() WHERE player_id = $3", [data, device, req.user.id]);
    if (!rowCount)
      await pool.query("INSERT INTO saves(player_id, data, device) VALUES ($1, $2, $3)", [req.user.id, data, device]);
    res.json({ saved: true });
  }));

  // ---------- stage results / history ----------
  app.post("/api/runs", auth, wrap(async (req, res) => {
    const r = req.body || {};
    const stage = r.stage | 0;
    if (stage < 0) return res.status(400).json({ error: "stage required" });
    const { rows } = await pool.query(
      `INSERT INTO runs(player_id, stage, endless, won, stars, wave_reached, base_hp, leaks, duration_sec, ai_director, ar_mode)
       VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10,$11) RETURNING id`,
      [req.user.id, stage, !!r.endless, !!r.won, r.stars | 0, r.wave_reached | 0, r.base_hp | 0, r.leaks | 0,
        Number(r.duration_sec) || 0, !!r.ai_director, !!r.ar_mode]);
    sendToAdafruit({ stage_result: r.won ? 1 : 0 }, true);
    res.status(201).json({ id: rows[0].id });
  }));

  app.get("/api/runs/me", auth, wrap(async (req, res) => {
    const { rows } = await pool.query(
      "SELECT * FROM runs WHERE player_id = $1 ORDER BY played_at DESC LIMIT 20", [req.user.id]);
    res.json(rows);
  }));

  // Endless leaderboard: best wave reached
  app.get("/api/leaderboard", wrap(async (_req, res) => {
    const { rows } = await pool.query(`
      SELECT p.username, MAX(r.wave_reached)::int AS best_wave, COUNT(r.id)::int AS runs
      FROM players p JOIN runs r ON r.player_id = p.id
      WHERE r.endless = true
      GROUP BY p.username ORDER BY best_wave DESC LIMIT 10`);
    res.json(rows);
  }));

  // Live telemetry -> Adafruit IO (the AIO key stays on the server, never in the APK).
  app.post("/api/telemetry", auth, wrap(async (req, res) => {
    const t = req.body || {};
    const sent = await sendToAdafruit({
      wave: t.wave, base_hp: t.base_hp, gold: t.gold, enemies_alive: t.enemies_alive,
    });
    res.json({ forwarded: sent });
  }));

  return app;
}
