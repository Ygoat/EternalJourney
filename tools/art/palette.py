"""共通パレット。材質ごとに暗い順の5色を持つ（影は青紫寄り、明部は黄寄りに色相をずらす）。"""

def _h(*codes):
    return [tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) for c in codes]

# 名前: (色の並び, 発光するか)
MATERIALS = {
    # 味方: 白・青・シアン
    "hull":   (_h("3a4466", "6b7a9e", "a3b3cc", "d5dfea", "ffffff"), False),
    "blue":   (_h("12204e", "16408c", "1d6fd0", "38a4f5", "8adcff"), False),
    "navy":   (_h("0a1030", "121c48", "1c2c62", "2a4080", "3f5da2"), False),
    "teal":   (_h("08283c", "0d4a5e", "147a86", "2cb0ac", "7ce8d0"), False),
    "steel":  (_h("1a1c30", "2f3350", "4c5374", "737d9c", "a4afc6"), False),
    "gold":   (_h("5a2c14", "9a5618", "dc9420", "ffc93c", "fff09a"), False),
    "silver": (_h("4a5468", "8e9ab0", "c6d0de", "eaf0f8", "ffffff"), False),   # スクラップ（暗い宇宙でも目立つ明るい銀）
    "orb":    (_h("8c4c14", "c87c1c", "f2b030", "ffd452", "fff4a8"), False),   # エナジーコア（影でも金色に見えるよう明るめ）
    # 敵: 紫・赤・緑・橙
    "purple": (_h("1e1038", "3c1f66", "643a9c", "9562cc", "cfa0f4"), False),
    "red":    (_h("3a0c24", "701430", "b0283a", "e85048", "ffa080"), False),
    "green":  (_h("0c2a2a", "185038", "2c8444", "62bc4c", "c0ec7c"), False),
    "orange": (_h("4a1a18", "8a3418", "cc5c1c", "f5923a", "ffd084"), False),
    "bone":   (_h("35283c", "665264", "9c8690", "cdbcb8", "f2e8dc"), False),
    "skin":   (_h("5a3038", "94543e", "cc865c", "f0b888", "ffe2bc"), False),
    # 発光
    "gcyan":  (_h("1cb4e8", "3cd8ff", "7cf0ff", "c0fbff", "ffffff"), True),
    "gred":   (_h("e02040", "ff4048", "ff7860", "ffb890", "fff0d8"), True),
    "gorange":(_h("f06a18", "ff9428", "ffc048", "ffe488", "fffbe0"), True),
    "ggold":  (_h("d88a10", "f8b828", "ffd850", "fff0a0", "ffffff"), True),
    "ggreen": (_h("30c050", "5ce860", "98ff80", "d0ffb0", "ffffff"), True),
    "gpurple":(_h("9030e0", "b858ff", "d890ff", "f0c4ff", "ffffff"), True),
    "rorb":   (_h("0f5a34", "1f9a48", "44d668", "86f48c", "dcffd0"), False),   # リペアコア
    "gwhite": (_h("ffe08c", "fff0b8", "fffbe8", "ffffff", "ffffff"), True),    # 光の刃の芯
}
NAMES = list(MATERIALS)

# 出撃ムービーの色の表（ramps.png）に載せる材質。行番号がゲーム側の LaunchRow と結び付くので、並びを変えたり途中に足したりしない
LAUNCH = ["hull", "blue", "navy", "teal", "steel", "gold", "purple", "red", "green", "orange", "bone", "skin",
          "gcyan", "gred", "gorange", "ggreen", "gpurple"]
