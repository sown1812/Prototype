"""Đọc output của BalanceSim (`runs/<ver>/games.jsonl` + `config.json`)."""
from __future__ import annotations

import json
from dataclasses import dataclass
from pathlib import Path

import numpy as np
import pandas as pd

DRAW, A_WINS, B_WINS = 0, 1, 2  # = Game.Logic.BattleOutcome
MAX_SLOTS = 5


@dataclass
class Battle:
    seed: int
    round: int
    ghost: bool
    winner: int
    turns: int
    a: list[tuple[str, int, int, int]]  # (id, lvl, atk, hp), ô 0 = đầu hàng
    b: list[tuple[str, int, int, int]]


@dataclass
class Run:
    dir: Path
    version: str
    config: dict
    units: pd.DataFrame  # index id: name, tier, ability, zodiac, attack, health
    battles: list[Battle]
    players: pd.DataFrame  # seed, id, agent, placement, hp, wins, final (tuple id), fielded (dict)

    @property
    def unit_ids(self) -> list[str]:
        return list(self.units.index)

    @property
    def agents(self) -> list[str]:
        return sorted(self.players["agent"].unique())


def _board(raw) -> list[tuple[str, int, int, int]]:
    return [(u["id"], u["lvl"], u["atk"], u["hp"]) for u in raw]


def load_run(run_dir: str | Path) -> Run:
    run_dir = Path(run_dir)
    config = json.loads((run_dir / "config.json").read_text(encoding="utf-8"))
    units = pd.DataFrame(
        [u for u in config["units"] if u.get("enabled", True) and u["tier"] >= 1]
    ).set_index("id")

    battles: list[Battle] = []
    players = []
    with open(run_dir / "games.jsonl", encoding="utf-8") as f:
        for line in f:
            m = json.loads(line)
            for p in m["players"]:
                players.append({
                    "seed": m["seed"], "id": p["id"], "agent": p["agent"], "placement": p["placement"],
                    "hp": p["hp"], "wins": p["wins"],
                    "final": tuple(u["id"] for u in p["finalBoard"]),
                    "fielded": p.get("fielded") or {},
                })
            for b in m.get("battles") or ():
                battles.append(Battle(m["seed"], b["round"], b["ghost"], b["winner"], b["turns"],
                                      _board(b["boardA"]), _board(b["boardB"])))

    if not battles:
        raise SystemExit(f"{run_dir}/games.jsonl không có trận lẻ – chạy lại BalanceSim với --battles.")
    return Run(run_dir, config.get("version", run_dir.name), config, units, battles, pd.DataFrame(players))


def outcome_rows(battles: list[Battle]) -> tuple[np.ndarray, np.ndarray, np.ndarray]:
    """
    Nhãn + trọng số cho mô hình nhị phân: thắng/thua = 1 dòng trọng số 1; hoà = 2 dòng (y=1, y=0) trọng số 0.5.
    Trả về (chỉ số trận gốc, y, w) – dùng để nhân bản ma trận đặc trưng.
    """
    idx, y, w = [], [], []
    for i, b in enumerate(battles):
        if b.winner == DRAW:
            idx += [i, i]; y += [1.0, 0.0]; w += [0.5, 0.5]
        else:
            idx.append(i); y.append(1.0 if b.winner == A_WINS else 0.0); w.append(1.0)
    return np.asarray(idx), np.asarray(y), np.asarray(w)


def round_band(r: int) -> str:
    return "1-4" if r <= 4 else "5-8" if r <= 8 else "9+"


BANDS = ["1-4", "5-8", "9+"]
