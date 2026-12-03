import { test } from "node:test";
import assert from "node:assert";
import { createPool, migrate } from "../src/db.js";
import { createApp } from "../src/app.js";

const pool = await createPool("memory");
await migrate(pool);
const server = createApp(pool).listen(0);
const base = `http://localhost:${server.address().port}`;
const call = async (method, path, body, token) => {
  const r = await fetch(base + path, {
    method, body: body && JSON.stringify(body),
    headers: { "Content-Type": "application/json", ...(token && { Authorization: `Bearer ${token}` }) },
  });
  return { status: r.status, body: await r.json() };
};

test("accounts", async () => {
  assert.equal((await call("GET", "/health")).body.status, "ok");
  assert.equal((await call("POST", "/api/register", { username: "khang", password: "1234" })).status, 201);
  assert.equal((await call("POST", "/api/register", { username: "khang", password: "1234" })).status, 409);
  assert.equal((await call("POST", "/api/register", { username: "x", password: "1" })).status, 400);
  assert.equal((await call("POST", "/api/login", { username: "khang", password: "bad" })).status, 401);
  assert.ok((await call("POST", "/api/login", { username: "khang", password: "1234" })).body.token);
});

test("config, cloud save, runs, leaderboard, telemetry", async () => {
  const { token } = (await call("POST", "/api/login", { username: "khang", password: "1234" })).body;

  const cfg = (await call("GET", "/api/config")).body;
  assert.equal(cfg.ai_director_enabled, "true");
  assert.equal((await call("PUT", "/api/config/enemy_hp_mult", { value: "1.3" })).status, 401);
  assert.equal((await call("PUT", "/api/config/enemy_hp_mult", { value: "1.3" }, token)).status, 200);
  assert.equal((await call("GET", "/api/config")).body.enemy_hp_mult, "1.3");
  assert.equal((await call("PUT", "/api/config/nope", { value: "1" }, token)).status, 404);

  assert.equal((await call("GET", "/api/save", null, token)).status, 404);
  assert.equal((await call("PUT", "/api/save", { data: "" }, token)).status, 400);
  assert.equal((await call("PUT", "/api/save", { data: '{"UnlockedStage":3}', device: "phone" }, token)).status, 200);
  assert.equal((await call("PUT", "/api/save", { data: '{"UnlockedStage":5}', device: "pc" }, token)).status, 200);
  const save = (await call("GET", "/api/save", null, token)).body;
  assert.equal(save.data, '{"UnlockedStage":5}');
  assert.equal(save.device, "pc");

  assert.equal((await call("POST", "/api/runs", { stage: 1, won: true })).status, 401);
  assert.equal((await call("POST", "/api/runs",
    { stage: 3, won: true, stars: 3, wave_reached: 5, base_hp: 18, leaks: 2, duration_sec: 210, ai_director: true }, token)).status, 201);
  assert.equal((await call("POST", "/api/runs",
    { stage: 0, endless: true, won: false, wave_reached: 17, ai_director: true }, token)).status, 201);
  const runs = (await call("GET", "/api/runs/me", null, token)).body;
  assert.equal(runs.length, 2);
  const lb = (await call("GET", "/api/leaderboard")).body;
  assert.equal(lb[0].username, "khang");
  assert.equal(lb[0].best_wave, 17);

  assert.equal((await call("POST", "/api/telemetry", { wave: 3, base_hp: 20 }, token)).body.forwarded, false);
});

test.after(() => server.close());
