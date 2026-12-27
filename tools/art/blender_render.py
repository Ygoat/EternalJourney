import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from models import MODELS
args = sys.argv[sys.argv.index("--") + 1:]
out, names = os.path.abspath(args[0]), args[1:] or list(MODELS)
for n in names:
    w, h, build, _, *zoom = MODELS[n]
    kit.reset()
    build()
    kit.render(os.path.join(out, n), w, h, ao=8.0 if max(w, h) > 60 else 4.0, zoom=zoom[0] if zoom else 1.0)
    print("RENDERED", n, flush=True)
