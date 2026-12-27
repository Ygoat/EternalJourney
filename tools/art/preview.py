import sys
from PIL import Image
out, scale, *files = sys.argv[1:]
s = int(scale); ims = [Image.open(f).convert("RGBA") for f in files]
W = sum(i.width * s + 16 for i in ims); H = max(i.height * s for i in ims) + 16
c = Image.new("RGBA", (W, H), (24, 22, 40, 255)); x = 8
for i in ims:
    j = i.resize((i.width * s, i.height * s), 0); c.alpha_composite(j, (x, 8)); x += j.width + 16
c.save(out)
