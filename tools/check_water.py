"""Validate the packaged synthetic two-water-level example."""
from pathlib import Path
import json
import struct
import sys

import numpy as np


def check(path):
    report = json.loads((path / "report.json").read_text(encoding="utf-8-sig"))
    labels = {(row["name"], row.get("local")) for row in report["labels"]}
    expected = {("湖心岛", "Island"), ("内湖", "Lake"), ("外海", "Sea")}
    if labels != expected:
        raise ValueError(f"Unexpected labels {labels}")
    levels = {row["kind"]: row["level_m"] for row in report["water"]}
    if levels != {"sea": 0, "lake": 160}:
        raise ValueError(f"Unexpected levels {levels}")
    grid = np.load(path / "height.npy", allow_pickle=False)
    if not np.isfinite(grid).all() or list(grid.shape) != report["grid_rows_cols"]:
        raise ValueError("Height grid does not match the report")
    for layer in report["water"]:
        if np.count_nonzero(grid == layer["level_m"]) < layer["grid_samples"]:
            raise ValueError("Water level does not cover the reported cells")
    glb = path / "terrain.glb"
    with glb.open("rb") as stream:
        magic, version, size = struct.unpack("<4sII", stream.read(12))
    if (magic, version, size) != (b"glTF", 2, glb.stat().st_size):
        raise ValueError("Invalid GLB header")
    if (path / "index.html").stat().st_size == 0:
        raise ValueError("Empty HTML")
    print("OK", grid.shape, len(labels), "labels", levels)


if __name__ == "__main__":
    check(Path(sys.argv[1]))
