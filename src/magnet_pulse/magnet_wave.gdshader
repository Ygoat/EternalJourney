shader_type canvas_item;
// 磁気パルスの波。1ドット = 2px の格子で描く。
// 広がる間は、光る縁の輪・後ろに引く光の帯・船へ向かう矢印と、届く範囲の点線を出す。
// 広がり終えると（fade が 0 → 1）、矢印が船へ吸い込まれながら消える
render_mode unshaded, blend_add;

uniform float size = 700.0;      // 一辺の長さ（px）
uniform float radius = 0.0;      // 今の半径（px）
uniform float reach = 340.0;     // 届く距離（px）
uniform float opacity : hint_range(0.0, 1.0) = 0.35;  // 濃さ（戦闘の邪魔にならないよう薄くする）
uniform float fade : hint_range(0.0, 1.0) = 0.0;
uniform vec3 edge_color : source_color = vec3(0.75, 1.0, 1.0);
uniform vec3 wave_color : source_color = vec3(0.1, 0.75, 1.0);
uniform float band = 90.0;       // 光の帯の幅（px）
uniform float arrows = 18.0;     // 円周に並ぶ矢印の数

void fragment() {
	vec2 p = (floor(UV * size / 2.0) + 0.5) * 2.0 - size * 0.5;
	float r = length(p);
	float a = atan(p.y, p.x);
	float behind = radius - r;
	float inside = step(0.0, behind);
	float left = 1.0 - fade;

	// 縁の輪（2本の線）
	float edge = step(abs(behind - 3.0), 3.0) + 0.5 * step(abs(behind - 12.0), 1.5);

	// 後ろに引く光の帯（明るさを段に分ける）
	float tail = inside * clamp(1.0 - behind / band, 0.0, 1.0);
	tail = floor(tail * tail * 5.0 + 0.5) / 5.0;

	// 船へ向かう矢印（く の字）。帯の中に2列並び、消えるときは船へ流れ込む
	float sector = TAU / arrows;
	float pulled = fade * 110.0;
	float arrow = 0.0;
	for (int row = 0; row < 2; row++) {
		float turn = a + float(row) * sector * 0.5;
		float side = abs(mod(turn, sector) - sector * 0.5) * r;
		// 真ん中ほど船に近い
		float from_edge = behind - pulled - 34.0 - float(row) * 34.0 + side;
		arrow = max(arrow, step(abs(from_edge), 4.0) * step(side, 13.0) * (1.0 - 0.35 * float(row)));
	}
	// 船体の中には出さない
	arrow *= smoothstep(60.0, 130.0, r);

	// 届く範囲の点線（波が着くと光る）
	float near = smoothstep(reach - 120.0, reach, radius);
	float limit = step(abs(r - reach), 1.5) * step(0.5, fract(a / TAU * 60.0)) * mix(0.3, 1.0, near);

	vec3 color = edge_color * (edge * 0.9 + arrow * 0.95) + wave_color * (tail * 0.85 + limit);
	// 戦闘の画面は透明な下地に描いて背景へ重ねるので、光らない所の不透明度は 0 にする
	float strength = clamp(max(color.r, max(color.g, color.b)), 0.0, 1.0);
	COLOR = vec4(color / max(strength, 0.001), strength * left * opacity);
}
