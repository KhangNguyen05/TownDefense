"""
AI Wave Director - deep learning part of the Tower Defense project.

The model predicts, for ONE enemy about to be spawned on ONE lane, the probability that it
leaks through the defence (reaches the base). In game, the director scores every lane with this
model and sends the enemy to the lane most likely to break through.

Features (computed exactly the same way in Unity, see TDLaneDirector.cs):
  f0 log1p(expected_damage / enemy_hp)        expected_damage = sum over towers that can hit it of
                                              dps * time the enemy spends inside the tower's range
  f1 covering_towers / 8
  f2 (lane_length / enemy_speed) / 40         seconds to walk the lane
  f3 alive_enemies_on_lane / 20               towers are busy with them (crowding)
  f4 log1p(alive_hp_on_lane / enemy_hp) / 4
  f5 is_flying
  f6 log1p(enemy_hp) / 6

Labels come from a simulator that reproduces the game rules that a simple formula misses:
towers shoot one target at a time with a cooldown, pick the nearest enemy, damage comes in chunks.

Run:  python train_director.py
      -> ../Game/Assets/Resources/AI/lane_director.onnx  and  report_director.json
"""
import json, math, os, random
import numpy as np
import torch
import torch.nn as nn

HERE = os.path.dirname(os.path.abspath(__file__))
OUT_ONNX = os.path.join(HERE, "..", "Game", "Assets", "Resources", "AI", "lane_director.onnx")
rng = np.random.default_rng(7); random.seed(7); torch.manual_seed(7)

# Real stats from the game's blueprints (Stage scenes)
TOWERS = [  # range, cooldown, damage, canHitAir
    (4.2, 0.85, 4, 1), (3.4, 1.05, 8, 0), (4.8, 1.1, 7, 1), (3.2, 0.5, 3, 0),
    (6.2, 1.05, 7, 1), (4.6, 1.15, 4, 1), (4.5, 1.25, 6, 1)]
ENEMIES = [  # hp, speed, flying
    (10, 2.5, 0), (18, 1.9, 0), (32, 1.3, 0), (8, 3.0, 1), (15, 2.3, 1), (11, 2.6, 1), (28, 1.5, 1),
    (55, 1.55, 0), (110, 1.1, 0), (72, 2.0, 1), (135, 0.95, 0), (120, 1.65, 0), (185, 1.05, 0), (22, 2.45, 1)]
N_FEAT = 7
DT = 0.05


def make_lane():
    length = rng.uniform(25, 60)
    towers = []
    for _ in range(rng.integers(0, 9)):
        r, cd, dmg, air = TOWERS[rng.integers(len(TOWERS))]
        lvl = rng.uniform(1.0, 3.5)                    # upgrades
        r *= rng.uniform(1.0, 1.25)
        towers.append(dict(pos=rng.uniform(0, length), off=rng.uniform(0.3, r * 0.9), r=r,
                           cd=cd * rng.uniform(0.6, 1.0), dmg=dmg * lvl, air=air, timer=0.0))
    return dict(length=length, towers=towers, enemies=[])


def in_range_len(t, length):
    half = math.sqrt(max(t["r"] ** 2 - t["off"] ** 2, 0))
    return max(0.0, min(length, t["pos"] + half) - max(0.0, t["pos"] - half))


def features(lane, hp, speed, flying):
    exp_dmg, covering = 0.0, 0
    for t in lane["towers"]:
        if flying and not t["air"]:
            continue
        L = in_range_len(t, lane["length"])
        if L <= 0:
            continue
        covering += 1
        exp_dmg += t["dmg"] / t["cd"] * (L / speed)
    alive = [e for e in lane["enemies"] if e["alive"]]
    alive_hp = sum(e["hp"] for e in alive)
    return [math.log1p(exp_dmg / hp), covering / 8, (lane["length"] / speed) / 40, len(alive) / 20,
            math.log1p(alive_hp / hp) / 4, float(flying), math.log1p(hp) / 6]


def step(lane):
    """Advance one lane by DT. Returns number of enemies that leaked this step."""
    leaked = 0
    for e in lane["enemies"]:
        if not e["alive"]:
            continue
        e["x"] += e["speed"] * DT
        if e["x"] >= lane["length"]:
            e["alive"] = False; e["leaked"] = True; leaked += 1
    for t in lane["towers"]:
        t["timer"] -= DT
        if t["timer"] > 0:
            continue
        best, best_d = None, t["r"]
        for e in lane["enemies"]:
            if not e["alive"] or (e["flying"] and not t["air"]):
                continue
            d = math.hypot(e["x"] - t["pos"], t["off"])
            if d <= best_d:
                best, best_d = e, d
        if best is not None:
            best["hp"] -= t["dmg"]; t["timer"] = t["cd"]
            if best["hp"] <= 0:
                best["alive"] = False
    return leaked


def spawn(lane, kind, hp_mult, record=None):
    hp0, speed, flying = ENEMIES[kind]
    hp = hp0 * hp_mult
    e = dict(x=0.0, hp=hp, speed=speed, flying=flying, alive=True, leaked=False)
    if record is not None:
        record.append((features(lane, hp, speed, flying), e))
    lane["enemies"].append(e)


def run_wave_dataset(n_waves):
    X, Y = [], []
    for _ in range(n_waves):
        lane = make_lane()
        rec = []
        kinds = rng.integers(len(ENEMIES), size=rng.integers(1, 4))
        hp_mult = rng.uniform(0.6, 3.0)
        count, interval = rng.integers(4, 26), rng.uniform(0.4, 1.6)
        t, spawned = 0.0, 0
        while spawned < count or any(e["alive"] for e in lane["enemies"]):
            if spawned < count and t >= spawned * interval:
                spawn(lane, int(kinds[spawned % len(kinds)]), hp_mult, rec); spawned += 1
            step(lane); t += DT
        for f, e in rec:
            X.append(f); Y.append(1.0 if e["leaked"] else 0.0)
    return np.array(X, np.float32), np.array(Y, np.float32)


model = nn.Sequential(nn.Linear(N_FEAT, 32), nn.ReLU(), nn.Linear(32, 32), nn.ReLU(), nn.Linear(32, 1), nn.Sigmoid())


def predict(f):
    with torch.no_grad():
        return model(torch.tensor([f], dtype=torch.float32)).item()


def director_benchmark(n_trials=150):
    """2-3 lanes with unequal defences. Same waves, enemies routed by round-robin vs by the model."""
    out = {"round_robin": 0, "neural_director": 0, "heuristic_director": 0}
    total = 0
    for _ in range(n_trials):
        seed_lanes = [make_lane() for _ in range(rng.integers(2, 4))]
        kinds = rng.integers(len(ENEMIES), size=rng.integers(1, 4))
        hp_mult, count, interval = rng.uniform(0.8, 2.5), int(rng.integers(10, 30)), rng.uniform(0.5, 1.2)
        total += count
        for mode in out:
            lanes = [dict(length=l["length"], towers=[dict(t, timer=0.0) for t in l["towers"]], enemies=[])
                     for l in seed_lanes]
            t, spawned, robin = 0.0, 0, 0
            while spawned < count or any(e["alive"] for l in lanes for e in l["enemies"]):
                if spawned < count and t >= spawned * interval:
                    k = int(kinds[spawned % len(kinds)]); hp0, sp, fl = ENEMIES[k]
                    if mode == "round_robin":
                        idx = robin % len(lanes); robin += 1
                    elif mode == "neural_director":
                        idx = int(np.argmax([predict(features(l, hp0 * hp_mult, sp, fl)) for l in lanes]))
                    else:  # simple formula: lane with least expected damage per hp
                        idx = int(np.argmin([features(l, hp0 * hp_mult, sp, fl)[0] for l in lanes]))
                    spawn(lanes[idx], k, hp_mult); spawned += 1
                for l in lanes:
                    out[mode] += step(l)
                t += DT
    return {k: round(100.0 * v / total, 1) for k, v in out.items()}


if __name__ == "__main__":
    print("Simulating waves...")
    Xtr, Ytr = run_wave_dataset(4000)
    Xte, Yte = run_wave_dataset(800)
    print(f"train {len(Xtr)} samples ({Ytr.mean() * 100:.0f}% leaks), test {len(Xte)}")

    Xt, Yt = torch.tensor(Xtr), torch.tensor(Ytr).unsqueeze(1)
    opt = torch.optim.Adam(model.parameters(), lr=2e-3)
    lossf = nn.BCELoss()
    for epoch in range(40):
        perm = torch.randperm(len(Xt))
        for i in range(0, len(perm), 256):
            idx = perm[i:i + 256]
            opt.zero_grad(); loss = lossf(model(Xt[idx]), Yt[idx]); loss.backward(); opt.step()
        if epoch % 10 == 9:
            print(f"epoch {epoch + 1}  BCE {loss.item():.4f}")

    with torch.no_grad():
        p = model(torch.tensor(Xte)).squeeze(1).numpy()
    acc_nn = float(((p > 0.5) == (Yte > 0.5)).mean())
    acc_formula = float(((Xte[:, 0] < math.log1p(1.0)) == (Yte > 0.5)).mean())  # leak if exp dmg < hp
    print("Benchmarking director on multi-lane maps...")
    bench = director_benchmark()
    report = {
        "test_samples": int(len(Xte)),
        "leak_rate_in_data": round(float(Yte.mean()), 3),
        "accuracy_formula_expected_damage_lt_hp": round(acc_formula, 3),
        "accuracy_neural_net": round(acc_nn, 3),
        "leak_percent_by_routing (higher = harder for player)": bench,
    }
    print(json.dumps(report, indent=2))
    json.dump(report, open(os.path.join(HERE, "report_director.json"), "w"), indent=2)

    os.makedirs(os.path.dirname(OUT_ONNX), exist_ok=True)
    torch.onnx.export(model, torch.zeros(1, N_FEAT), OUT_ONNX, input_names=["features"],
                      output_names=["leak_prob"], opset_version=15, dynamo=False)
    print("Saved", os.path.normpath(OUT_ONNX))
