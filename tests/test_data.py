"""检查手札的嵌入表，不依赖游戏、存档或 Unity。"""
import math
import unittest
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GOAL = "category name scene rule hint x y prereq"
# Atlas 和 Seats 按列号读取，列序改变也会破坏运行时数据。
SCHEMAS = {
    "rooms": "scene area subarea x y w h W H",
    "edges": "fromScene exitName toScene entryName x y",
    "gates": "fromScene exitName needs hint",
    "turns": "scene entryName exitName",
    "transport": "scene requires x y line",
    "benches": "scene marker type right area title x y rule",
    "places": "scene icon title x y cue tip",
    "trails": "scene title cue tip",
    "tactics": "scene title x y read answer rest",
    "completion": GOAL + " weight",
    **dict.fromkeys(["items", "boss", "gear", "geo"], GOAL),
}


def read_table(path, schema):
    # 与 Atlas.Rows 相同，按制表符拆分，不能自动剥掉引号和末尾空列。
    header, *lines = path.read_text(encoding="utf-8-sig").splitlines()
    keys = schema.split()
    if header.split("\t") != keys or not lines:
        raise AssertionError(f"{path.name} 列序不符或没有数据")
    rows = []
    for n, line in enumerate(lines, 2):
        values = line.split("\t")
        if len(values) != len(keys):
            raise AssertionError(f"{path.name}:{n} 列数应为 {len(keys)}")
        rows.append(dict(zip(keys, values)))
    return rows


class TestData(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data = {name: read_table(ROOT / "src/data" / (name + ".tsv"), schema)
                    for name, schema in SCHEMAS.items()}
        cls.rooms = {r["scene"]: r["area"] for r in cls.data["rooms"]}

    def unique(self, table, *keys):
        ids = [tuple(row[k] for k in keys) for row in self.data[table]]
        self.assertFalse([k for k, v in Counter(ids).items() if v > 1], table)
        return set(ids)

    def test_room_references_and_coordinates(self):
        self.unique("rooms", "scene")
        self.assertNotIn("", self.rooms)
        for name, rows in self.data.items():
            for n, row in enumerate(rows, 2):
                with self.subTest(table=name, line=n):
                    # 整组面具及容器只计完成度，没有房间或坐标。
                    if name == "completion" and not row["scene"]:
                        self.assertEqual((row["x"], row["y"]), ("", ""))
                        continue
                    for key in ("fromScene", "toScene", "scene"):
                        if key in row:
                            self.assertIn(row[key], self.rooms)
                    if name == "tactics" and row["x"] == row["y"] == "":
                        self.assertIn((row["scene"], row["title"]),
                                      {(r["scene"], r["name"]) for r in self.data["boss"]})
                        continue
                    if "x" in row:
                        self.assertTrue(all(math.isfinite(float(row[k])) for k in ("x", "y")))

    def test_field_notes(self):
        for table in ("places", "trails", "tactics"):
            self.unique(table, "title")
            for row in self.data[table]:
                self.assertLessEqual(len(row["title"]), 10)
                fields = ("read", "answer", "rest") if table == "tactics" else ("cue", "tip")
                for field in fields:
                    self.assertTrue(0 < len(row[field]) <= 49, row["title"])
        self.assertEqual(set(self.rooms.values()), {self.rooms[r["scene"]] for r in self.data["trails"]})
        self.assertEqual(sum(r["icon"] == "spring" for r in self.data["places"]), 6)
        self.assertIn(("Ruins1_24", "灵魂暴君"),
                      {(r["scene"], r["title"]) for r in self.data["tactics"] if float(r["y"] or "99") < 18})

    def test_engraved_plates(self):
        icons = {r["icon"] for r in self.data["places"]} | {"bench", "tram", "stag", "boss", "quill"}
        required = {"nocturne", "rose", "lamp", "seal", "quills", "vellum", "grove", "leaves", "stones"}
        landscapes = {p.stem for p in (ROOT / "src/art").glob("scene-*.png")}
        self.assertEqual(len(landscapes), len(set(self.rooms.values())))
        for key in required | landscapes | {"sign-" + icon for icon in icons}:
            data = (ROOT / "src/art" / (key + ".png")).read_bytes()
            self.assertEqual(data[:8], bytes.fromhex("89504e470d0a1a0a"), key)
            self.assertLessEqual(max(int.from_bytes(data[k:k + 4], "big") for k in (16, 20)), 4096, key)

    def test_exits_and_turns(self):
        exits = self.unique("edges", "fromScene", "exitName")
        entries = {(r["toScene"], r["entryName"]) for r in self.data["edges"]}
        self.assertFalse(self.unique("gates", "fromScene", "exitName") - exits)
        for scene, entry, exit_name in self.unique("turns", "scene", "entryName", "exitName"):
            self.assertIn((scene, entry), entries)
            self.assertIn((scene, exit_name), exits)
        stations = self.unique("transport", "scene", "line")
        for line, count in Counter(line for _, line in stations).items():
            self.assertGreaterEqual(count, 2, line)

    def test_bench_history(self):
        # 原版历史只保存场景名，每个收录场景必须能唯一确定一张固定长椅。
        self.unique("benches", "scene")
        verified = read_table(ROOT / "docs/来源与许可/长椅场景核对.tsv",
                              "场景 标记 关卡文件 状态机对象 AddEnabled SaveEnabled 列入手札")
        fixed = {(r["场景"], r["标记"]) for r in verified if r["列入手札"] == "是"}
        self.assertEqual(self.unique("benches", "scene", "marker"), fixed)
        for row in self.data["benches"]:
            self.assertEqual(row["type"], "1", row["scene"])
            self.assertIn(row["right"], ("0", "1"))
            self.assertEqual(row["area"], self.rooms[row["scene"]])

    def test_completion(self):
        self.unique("completion", "rule")
        weights = [int(row["weight"]) for row in self.data["completion"]]
        self.assertGreater(min(weights), 0)
        self.assertEqual(sum(weights), 112)
