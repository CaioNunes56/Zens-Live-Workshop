"""Builds an .excalidraw file (the format excalidraw.com opens and saves) from a diagram spec.

Usage:  python -I excalidraw_gen.py <spec.json> <out.excalidraw>

The spec says WHAT is drawn; this script decides WHERE (so the agent never hand-places coordinates and the
diagram can be regenerated after every change). Spec shape:

{
  "title": "Zen's Live Workshop: codebase overview",
  "subtitle": "as of commit abc1234 (2026-11-18)",
  "diagrams": [                                   # drawn one under the other
    {
      "title": "1. Layers",
      "note": "one line under the title (optional)",
      "columns": 3,                               # groups per row (default 3)
      "groups": [
        {
          "id": "behavior", "label": "Content/Behavior", "color": "blue",   # colour name below or "#rrggbb"
          "note": "the graph = single source of truth",                     # optional, under the label
          "nodeColumns": 2,                                                 # nodes per row in the group (default 2)
          "nodes": [
            {"id": "BehaviorRunner", "label": "BehaviorRunner", "note": "runs the graph on ONE projectile"}
          ]
        }
      ],
      "edges": [
        {"from": "SimulatorProjectile", "to": "BehaviorRunner", "label": "hosts", "style": "solid"}  # or "dashed";
        # optional "color": red / grey / blue / violet / green or "#rrggbb" (red = a dependency smell)
      ]
    }
  ]
}

Node and group ids must be unique across the WHOLE spec (edges can only join nodes of the same diagram).
Excalidraw re-binds the arrows to their boxes when the file is opened, so the user can drag boxes freely.
"""
import json
import random
import sys

COLORS = {
    "blue": "#a5d8ff", "green": "#b2f2bb", "yellow": "#ffec99", "red": "#ffc9c9", "violet": "#d0bfff",
    "orange": "#ffd8a8", "cyan": "#99e9f2", "pink": "#fcc2d7", "grey": "#e9ecef", "teal": "#96f2d7",
}
STROKE = "#1e1e1e"
FONT_FAMILY = 5          # Excalidraw's hand-drawn font; 2 = normal sans, 3 = code
CHAR_WIDTH = 0.55        # rough glyph width per font-size unit (Excalidraw re-measures on load)
LINE_HEIGHT = 1.25

NODE_FONT, NOTE_FONT, GROUP_FONT, DIAGRAM_FONT, TITLE_FONT, EDGE_FONT = 18, 14, 22, 32, 44, 14
NODE_PAD, NODE_GAP, GROUP_PAD, GROUP_GAP, DIAGRAM_GAP = 14, 30, 24, 120, 220
MIN_NODE_WIDTH, MAX_NOTE_CHARS = 180, 42

_rng = random.Random(7)   # fixed seed: the same spec gives the same file (diffable)
_elements = []
_counter = [0]


def _id(prefix):
    _counter[0] += 1
    return f"{prefix}-{_counter[0]}"


def _base(kind, x, y, w, h, **extra):
    element = {
        "id": extra.pop("id", None) or _id(kind), "type": kind, "x": x, "y": y, "width": w, "height": h,
        "angle": 0, "strokeColor": STROKE, "backgroundColor": "transparent", "fillStyle": "solid",
        "strokeWidth": 2, "strokeStyle": "solid", "roughness": 1, "opacity": 100, "groupIds": [],
        "frameId": None, "roundness": {"type": 3}, "seed": _rng.randint(1, 2**31 - 1), "version": 1,
        "versionNonce": _rng.randint(1, 2**31 - 1), "isDeleted": False, "boundElements": [],
        "updated": 1, "link": None, "locked": False,
    }
    element.update(extra)
    _elements.append(element)
    return element


def _wrap(text, max_chars):
    lines, line = [], ""
    for word in text.split():
        if line and len(line) + 1 + len(word) > max_chars:
            lines.append(line)
            line = word
        else:
            line = f"{line} {word}".strip()
    if line:
        lines.append(line)
    return lines or [""]


def _text_size(lines, font):
    width = max(len(line) for line in lines) * font * CHAR_WIDTH
    return width, len(lines) * font * LINE_HEIGHT


def _text(x, y, text, font, container=None, align="left", family=FONT_FAMILY):
    lines = text.split("\n")
    w, h = _text_size(lines, font)
    element = _base("text", x, y, w, h, text=text, originalText=text, fontSize=font, fontFamily=family,
                    textAlign=align, verticalAlign="middle" if container else "top",
                    containerId=container["id"] if container else None, autoResize=True,
                    lineHeight=LINE_HEIGHT, roundness=None, boundElements=None)
    if container is not None:
        container["boundElements"].append({"type": "text", "id": element["id"]})
    return element


def _node_box(node):
    """(width, height, text) of a node: label, then its note wrapped."""
    text = node["label"]
    lines = [node["label"]]
    if node.get("note"):
        note_lines = _wrap(node["note"], MAX_NOTE_CHARS)
        text += "\n" + "\n".join(note_lines)
        lines += note_lines
    label_w, _ = _text_size([node["label"]], NODE_FONT)
    note_w, _ = _text_size(lines[1:] or [""], NOTE_FONT)
    w = max(MIN_NODE_WIDTH, label_w, note_w) + 2 * NODE_PAD
    h = NODE_FONT * LINE_HEIGHT + (len(lines) - 1) * NOTE_FONT * LINE_HEIGHT + 2 * NODE_PAD
    return w, h, text


def _group_size(group):
    columns = max(1, group.get("nodeColumns", 2))
    boxes = [_node_box(n) for n in group.get("nodes", [])]
    cell_w = max([b[0] for b in boxes] or [MIN_NODE_WIDTH])
    rows = [boxes[i:i + columns] for i in range(0, len(boxes), columns)]
    row_heights = [max(b[1] for b in row) for row in rows]
    header_h = GROUP_FONT * LINE_HEIGHT + (len(_wrap(group.get("note", ""), 60)) * NOTE_FONT * LINE_HEIGHT if group.get("note") else 0)
    used_columns = min(columns, len(boxes)) or 1
    w = max(used_columns * cell_w + (used_columns - 1) * NODE_GAP, _text_size([group["label"]], GROUP_FONT)[0]) + 2 * GROUP_PAD
    h = header_h + GROUP_PAD + sum(row_heights) + max(0, len(rows) - 1) * NODE_GAP + 2 * GROUP_PAD
    return w, h, cell_w, row_heights, header_h


def _border_point(box, toward):
    """Where the line from the box's centre to `toward` leaves the box."""
    cx, cy = box["x"] + box["width"] / 2, box["y"] + box["height"] / 2
    dx, dy = toward[0] - cx, toward[1] - cy
    if dx == 0 and dy == 0:
        return cx, cy
    scale = min(box["width"] / 2 / abs(dx) if dx else float("inf"), box["height"] / 2 / abs(dy) if dy else float("inf"))
    return cx + dx * scale, cy + dy * scale


EDGE_COLORS = {"red": "#e03131", "grey": "#868e96", "blue": "#1971c2", "violet": "#7048e8", "green": "#2f9e44"}


def _arrow(start_box, end_box, label, style, color=None):
    start_c = (start_box["x"] + start_box["width"] / 2, start_box["y"] + start_box["height"] / 2)
    end_c = (end_box["x"] + end_box["width"] / 2, end_box["y"] + end_box["height"] / 2)
    sx, sy = _border_point(start_box, end_c)
    ex, ey = _border_point(end_box, start_c)
    arrow = _base("arrow", sx, sy, abs(ex - sx), abs(ey - sy), points=[[0, 0], [ex - sx, ey - sy]],
                  strokeStyle="dashed" if style == "dashed" else "solid", roundness={"type": 2},
                  startBinding={"elementId": start_box["id"], "focus": 0, "gap": 4},
                  endBinding={"elementId": end_box["id"], "focus": 0, "gap": 4},
                  startArrowhead=None, endArrowhead="arrow", elbowed=False, lastCommittedPoint=None,
                  strokeColor=EDGE_COLORS.get(color, color) if color else STROKE)
    start_box["boundElements"].append({"type": "arrow", "id": arrow["id"]})
    end_box["boundElements"].append({"type": "arrow", "id": arrow["id"]})
    if label:
        text = _text(sx + (ex - sx) / 2, sy + (ey - sy) / 2, label, EDGE_FONT, container=arrow, align="center")
        text["x"] -= text["width"] / 2
        text["y"] -= text["height"] / 2


def _draw_diagram(diagram, top):
    _text(0, top, diagram["title"], DIAGRAM_FONT)
    y = top + DIAGRAM_FONT * LINE_HEIGHT + 10
    if diagram.get("note"):
        _text(0, y, "\n".join(_wrap(diagram["note"], 140)), NOTE_FONT + 2)
        y += len(_wrap(diagram["note"], 140)) * (NOTE_FONT + 2) * LINE_HEIGHT + 10
    y += 20

    columns = max(1, diagram.get("columns", 3))
    groups = diagram.get("groups", [])
    sizes = [_group_size(g) for g in groups]
    col_widths = [0] * columns
    for i, size in enumerate(sizes):
        col_widths[i % columns] = max(col_widths[i % columns], size[0])

    boxes = {}
    for row_start in range(0, len(groups), columns):
        row = list(range(row_start, min(row_start + columns, len(groups))))
        row_h = max(sizes[i][1] for i in row)
        x = 0
        for i in row:
            group, (w, h, cell_w, row_heights, header_h) = groups[i], sizes[i]
            color = COLORS.get(group.get("color", "grey"), group.get("color", "#e9ecef"))
            frame = _base("rectangle", x, y, w, h, backgroundColor=color, opacity=35, strokeStyle="dashed", id=group["id"])
            _text(x + GROUP_PAD, y + GROUP_PAD / 2, group["label"], GROUP_FONT)
            if group.get("note"):
                _text(x + GROUP_PAD, y + GROUP_PAD / 2 + GROUP_FONT * LINE_HEIGHT, "\n".join(_wrap(group["note"], 60)), NOTE_FONT)
            node_columns = max(1, group.get("nodeColumns", 2))
            ny = y + GROUP_PAD + header_h + GROUP_PAD
            nodes = group.get("nodes", [])
            for r, row_h_nodes in enumerate(row_heights):
                for c in range(node_columns):
                    k = r * node_columns + c
                    if k >= len(nodes):
                        break
                    node = nodes[k]
                    nw, nh, text = _node_box(node)
                    nx = x + GROUP_PAD + c * (cell_w + NODE_GAP)
                    box = _base("rectangle", nx, ny, cell_w, row_h_nodes, backgroundColor=color, id=node["id"])
                    _text(nx + NODE_PAD, ny + NODE_PAD, text, NODE_FONT, container=box, align="center")
                    boxes[node["id"]] = box
                ny += row_h_nodes + NODE_GAP
            boxes[group["id"]] = frame
            x += col_widths[i % columns] + GROUP_GAP
        y += row_h + GROUP_GAP

    for edge in diagram.get("edges", []):
        if edge["from"] not in boxes or edge["to"] not in boxes:
            raise SystemExit(f"edge {edge['from']} -> {edge['to']}: unknown id in diagram '{diagram['title']}'")
        _arrow(boxes[edge["from"]], boxes[edge["to"]], edge.get("label"), edge.get("style", "solid"), edge.get("color"))
    return y


def main(spec_path, out_path):
    with open(spec_path, encoding="utf-8") as f:
        spec = json.load(f)
    ids = [g["id"] for d in spec["diagrams"] for g in d.get("groups", [])] + \
          [n["id"] for d in spec["diagrams"] for g in d.get("groups", []) for n in g.get("nodes", [])]
    duplicates = sorted({i for i in ids if ids.count(i) > 1})
    if duplicates:
        raise SystemExit(f"duplicate ids: {', '.join(duplicates)}")

    _text(0, -200, spec.get("title", "Diagram"), TITLE_FONT)
    if spec.get("subtitle"):
        _text(0, -200 + TITLE_FONT * LINE_HEIGHT + 6, spec["subtitle"], NOTE_FONT + 4)
    y = 0
    for diagram in spec["diagrams"]:
        y = _draw_diagram(diagram, y) + DIAGRAM_GAP

    document = {"type": "excalidraw", "version": 2, "source": "https://excalidraw.com", "elements": _elements,
                "appState": {"gridSize": 20, "viewBackgroundColor": "#ffffff"}, "files": {}}
    with open(out_path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(document, f, indent=1)
    print(f"{out_path}: {len(spec['diagrams'])} diagrams, {len(_elements)} elements")


if __name__ == "__main__":
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2])
