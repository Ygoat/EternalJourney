"""models の一覧から、光の向きの強さだけを取り出す（Blender なしで読むため、形を作る道具は空の関数に差し替える）"""
import sys
import types

_kit = types.ModuleType("kit")
_kit.__getattr__ = lambda name: (lambda *a, **k: None)
sys.modules.setdefault("kit", _kit)
from models import MODELS

META = {name: model[3] for name, model in MODELS.items()}
