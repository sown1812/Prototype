"""Vòng lặp advisor với client giả: kiểm tra nối lịch sử, gom tool_result, dừng đúng – không gọi API."""
import json
import sys
import types
from types import SimpleNamespace

from balance import advisor


class Block(SimpleNamespace):
    def model_dump(self):
        return dict(vars(self))


def _msg(content, stop):
    usage = SimpleNamespace(input_tokens=100, output_tokens=50, cache_read_input_tokens=0, cache_creation_input_tokens=0)
    return SimpleNamespace(content=content, stop_reason=stop, model=advisor.MODEL, usage=usage, stop_details=None)


def _workspace(tmp_path):
    (tmp_path / "config.json").write_text(json.dumps({
        "version": "t", "economy": {"goldPerRound": 10},
        "units": [{"id": "rat", "name": "Chuột", "attack": 1, "health": 1, "tier": 1, "ability": "buy_buff_random"}],
        "abilities": {"buy_buff_random": {"value": 1, "count": 1}}}), encoding="utf-8")
    (tmp_path / "report.json").write_text(json.dumps({"metrics": {"table": [
        {"id": "rat", "name": "Chuột", "tier": 1, "elo_eff": 52.0, "present": 900, "flag": "MẠNH", "notes": ""}]}}),
        encoding="utf-8")
    return advisor.Workspace(tmp_path, max_sims=2, log=lambda m: None)


def test_converse_runs_tools_and_stops(tmp_path, monkeypatch):
    ws = _workspace(tmp_path)
    proposal = {"title": "Chuột", "units": ["rat"], "kind": "luật", "priority": 1, "problem": "p", "cause": "c",
                "change": "x", "patch": [], "evidence": "e", "verified": False, "risk": "r"}
    replies = [
        _msg([Block(type="thinking", thinking="xem Chuột"),
              Block(type="tool_use", id="t1", name="get_unit", input={"unit_id": "rat"}),
              Block(type="tool_use", id="t2", name="record_proposal", input=proposal),
              Block(type="tool_use", id="t3", name="get_unit", input={"unit": "rat"})], "tool_use"),
        _msg([Block(type="text", text="Tổng quan xong.")], "end_turn"),
    ]
    seen = []

    class Stream:
        def __init__(self, **kw):
            seen.append([dict(m) for m in kw["messages"]])
            assert kw["model"] == advisor.MODEL and kw["fallbacks"] == "default"

        def __enter__(self):
            return self

        def __exit__(self, *a):
            return False

        def get_final_message(self):
            return replies[len(seen) - 1]

    fake = types.ModuleType("anthropic")
    fake.Anthropic = lambda: SimpleNamespace(beta=SimpleNamespace(messages=SimpleNamespace(stream=lambda **kw: Stream(**kw))))
    monkeypatch.setitem(sys.modules, "anthropic", fake)

    text, usage, model = advisor.converse(ws, "báo cáo", 5, "high", tmp_path / "t.jsonl", lambda m: None)

    assert text == "Tổng quan xong."
    assert len(ws.proposals) == 1
    second_call = seen[1]
    assert [m["role"] for m in second_call] == ["user", "assistant", "user"]
    results = second_call[-1]["content"]
    assert [r["tool_use_id"] for r in results] == ["t1", "t2", "t3"]   # mọi kết quả trong MỘT message
    assert [r["is_error"] for r in results] == [False, False, True]    # input sai → is_error, không crash
    assert usage.input == 200
