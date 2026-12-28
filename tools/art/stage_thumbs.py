"""ステージ選択画面の絵を作る。

各ステージの背景だけを 720x1280 で撮った画像から、見どころを切り出して縮める。
使い方: python stage_thumbs.py <撮った画像のフォルダ(bg0.png〜bg3.png)> <出力先(assets/pixel/ui)>
"""
import sys
from pathlib import Path

from PIL import Image

# ステージの名前と、切り出す位置（1ドット単位の左上）
STAGES = [("asteroid", (78, 62)), ("nebula", (80, 190)), ("graveyard", (30, 190)), ("fortress", (108, 96))]
CROP = (248, 144)


def main() -> None:
    src, out = Path(sys.argv[1]), Path(sys.argv[2])
    for i, (name, (x, y)) in enumerate(STAGES):
        dots = Image.open(src / f"bg{i}.png").convert("RGB").resize((360, 640), Image.NEAREST)
        small = dots.crop((x, y, x + CROP[0], y + CROP[1])).resize((CROP[0] // 2, CROP[1] // 2), Image.BOX)
        # 小さくすると沈んで見えるため、少し明るくする
        small = small.point(lambda v: min(255, int(v * 1.35)))
        small = small.quantize(32, dither=Image.Dither.NONE).convert("RGB")
        frame = Image.new("RGB", (small.width + 2, small.height + 2), (120, 190, 235))
        frame.paste(small, (1, 1))
        frame.resize((frame.width * 2, frame.height * 2), Image.NEAREST).save(out / f"stage_{name}.png")


if __name__ == "__main__":
    main()
