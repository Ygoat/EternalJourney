"""Blender を読み込まずに、光の向きの強さだけを models.py から取り出す"""
import ast, os
_src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "models.py"), encoding="utf-8").read()
META = {}
for node in ast.parse(_src).body:
    if isinstance(node, ast.Assign) and getattr(node.targets[0], "id", "") == "MODELS":
        for k, v in zip(node.value.keys, node.value.values):
            META[k.value] = v.elts[3].value
