import pg from "pg";

// DATABASE_URL=memory -> in-memory Postgres (pg-mem) for quick tests without Docker.
export async function createPool(url = process.env.DATABASE_URL) {
  if (!url || url === "memory") {
    const { newDb } = await import("pg-mem");
    const { Pool } = newDb().adapters.createPg();
    return new Pool();
  }
  const ssl = /render\.com|railway|rds\.amazonaws/.test(url) ? { rejectUnauthorized: false } : undefined;
  return new pg.Pool({ connectionString: url, ssl });
}

export async function migrate(pool) {
  await pool.query(`
    CREATE TABLE IF NOT EXISTS players (
      id SERIAL PRIMARY KEY,
      username VARCHAR(32) UNIQUE NOT NULL,
      password_hash TEXT NOT NULL,
      created_at TIMESTAMP DEFAULT NOW()
    );
    CREATE TABLE IF NOT EXISTS runs (
      id SERIAL PRIMARY KEY,
      player_id INTEGER NOT NULL REFERENCES players(id),
      stage INTEGER NOT NULL,
      endless BOOLEAN NOT NULL,
      won BOOLEAN NOT NULL,
      stars INTEGER NOT NULL DEFAULT 0,
      wave_reached INTEGER NOT NULL DEFAULT 0,
      base_hp INTEGER NOT NULL DEFAULT 0,
      leaks INTEGER NOT NULL DEFAULT 0,
      duration_sec REAL NOT NULL DEFAULT 0,
      ai_director BOOLEAN NOT NULL DEFAULT false,
      ar_mode BOOLEAN NOT NULL DEFAULT false,
      played_at TIMESTAMP DEFAULT NOW()
    );
    CREATE TABLE IF NOT EXISTS saves (
      player_id INTEGER PRIMARY KEY REFERENCES players(id),
      data TEXT NOT NULL,
      device VARCHAR(64),
      updated_at TIMESTAMP DEFAULT NOW()
    );
    CREATE TABLE IF NOT EXISTS config (
      key VARCHAR(64) PRIMARY KEY,
      value TEXT NOT NULL
    );
  `);
  const defaults = {
    ai_director_enabled: "true",   // neural lane director on/off for every device
    ai_explore: "0.15",            // chance the director picks a random lane instead of the weakest
    enemy_hp_mult: "1.0",          // global difficulty knob
    bonus_start_gold: "0",
  };
  for (const [k, v] of Object.entries(defaults)) {
    const { rowCount } = await pool.query("SELECT 1 FROM config WHERE key = $1", [k]);
    if (!rowCount) await pool.query("INSERT INTO config(key, value) VALUES ($1, $2)", [k, v]);
  }
}
