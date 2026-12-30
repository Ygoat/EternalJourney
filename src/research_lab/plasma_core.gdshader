shader_type canvas_item;
// 研究コア: 器の中で渦巻くプラズマと、走る稲妻。1ドット = 2px の格子で描き、コマ送りで動かす。
// 器のまわりには円周のゲージを描く（真上から時計回りに溜まり、1周したら研究できる）。
// 溜まり具合（charge）で明るさと稲妻の本数が増え、研究できるとき（ready）は稲妻が器の外まで走る
render_mode unshaded, blend_premul_alpha;

uniform float size_dots = 120.0;      // 一辺のドット数
uniform float core_radius = 24.0;     // 器の内側の半径（ドット）
uniform float charge : hint_range(0.0, 1.0) = 0.0;
uniform float ready : hint_range(0.0, 1.0) = 0.0;
uniform vec3 deep_color : source_color = vec3(0.03, 0.04, 0.16);
uniform vec3 idle_color : source_color = vec3(0.24, 0.30, 0.95);
uniform vec3 ready_color : source_color = vec3(0.18, 0.92, 1.0);
uniform vec3 arc_color : source_color = vec3(0.86, 0.55, 1.0);

uniform float gauge_inner = 31.0;     // ゲージの内側の半径（ドット）
uniform float gauge_outer = 36.0;     // ゲージの外側の半径（ドット）
uniform float gauge_ticks = 12.0;     // ゲージの区切りの数
uniform vec3 gauge_back : source_color = vec3(0.02, 0.03, 0.09);
uniform vec3 gauge_color : source_color = vec3(1.0, 0.72, 0.22);

const int ARCS = 9;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

// 稲妻1本: 中心から外へ、折れ曲がりながら伸びる。戻り値は 0〜1 の明るさ（芯が1）
float bolt(float r, float a, float seed, float from_r, float to_r) {
	float base = hash(vec2(seed, 1.7)) * TAU;
	float offset = (noise(vec2(r * 0.22, seed * 7.3)) - 0.5) * 11.0 + (noise(vec2(r * 0.75, seed * 3.1)) - 0.5) * 4.0;
	// 根元は中心に集める
	offset *= smoothstep(from_r, from_r + 9.0, r);
	float diff = mod(a - base + PI, TAU) - PI;
	float d = abs(diff * r - offset);
	float inside = step(from_r, r) * step(r, to_r) * step(abs(diff), 1.6);
	return inside * (step(d, 0.75) + 0.38 * step(d, 1.9));
}

void fragment() {
	vec2 p = floor(UV * size_dots) + 0.5 - size_dots * 0.5;
	float r = length(p);
	float a = atan(p.y, p.x);
	float frame = floor(TIME * 14.0);
	float t = frame / 14.0;
	float power = mix(0.35 + 0.45 * charge, 1.0, ready);
	float beat = 0.5 + 0.5 * sin(t * 5.2);
	vec3 plasma = mix(idle_color, ready_color, ready);
	float inside = step(r, core_radius);

	// 渦巻くガス（明るさを段に分けてドット絵の塗りに揃える）
	float twist = a + r * 0.11 - t * (0.9 + 1.6 * ready);
	vec2 q = vec2(cos(twist), sin(twist)) * r * 0.17;
	float gas = noise(q + vec2(t * 0.7, 3.0)) * 0.65 + noise(q * 2.3 - vec2(0.0, t * 1.1)) * 0.35;
	gas = floor(clamp(gas * 1.5 - 0.3, 0.0, 1.0) * 5.0) / 5.0;
	// 器の縁のガラスらしい光
	float rim = floor(smoothstep(core_radius * 0.62, core_radius, r) * 4.0) / 4.0;
	vec3 color = deep_color + plasma * (gas * 0.75 + rim * 0.35) * power;

	// 中心核
	float heart = 5.5 + 3.0 * charge + ready * (1.5 + 1.5 * beat);
	float halo = clamp(1.0 - (r - heart) / 9.0, 0.0, 1.0);
	color += plasma * floor(halo * 4.0) / 4.0 * 0.7 * power;
	color = mix(color, mix(plasma, vec3(1.0), 0.45 + 0.5 * ready), step(r, heart) * (0.35 + 0.6 * power));
	color *= inside;

	// 稲妻（2〜3コマごとに別の形へ飛ぶ）
	float wanted = mix(2.0 + 3.0 * charge, float(ARCS), ready);
	float arcs = 0.0;
	float outer = 0.0;
	for (int i = 0; i < ARCS; i++) {
		float k = float(i);
		float slot = floor((frame + k * 1.7) / (2.0 + mod(k, 2.0)));
		float seed = hash(vec2(k, slot)) * 91.0;
		float on = step(k, wanted - 0.5) * step(0.22, hash(vec2(slot, k + 5.0)));
		// 研究できるときは、3本に1本が器の外まで走る
		float leaks = ready * step(mod(k, 3.0), 0.5);
		float reach = mix(core_radius, core_radius + 9.0 + 17.0 * hash(vec2(seed, 2.0)), step(0.5, leaks));
		float b = bolt(r, a, seed, heart * 0.6, reach) * on;
		arcs = max(arcs, b * inside);
		outer = max(outer, b * (1.0 - inside));
	}
	vec3 spark = mix(mix(idle_color, vec3(1.0), 0.45), mix(arc_color, vec3(1.0), 0.55), ready);
	color += spark * arcs * (0.55 + 0.6 * power);

	// 器の外へ漏れる光（溜まるほど広く、研究できるときは脈打つ）
	float spread = 4.0 + 6.0 * charge + ready * (13.0 + 5.0 * beat);
	float leak = clamp(1.0 - (r - core_radius) / spread, 0.0, 1.0) * (1.0 - inside);
	leak = floor(leak * leak * 6.0) / 6.0 * mix(0.25 * charge, 0.85, ready);
	color += plasma * leak;

	// 円周のゲージ（暗い溝の中を、真上から時計回りに満ちる）
	float groove = step(gauge_inner, r) * step(r, gauge_outer);
	float track = step(gauge_inner + 1.0, r) * step(r, gauge_outer - 1.0);
	float turn = fract(atan(p.x, -p.y) / TAU + 1.0);
	float filled = max(step(turn, charge) * step(0.001, charge), ready);
	// 先端の光（溜まっている途中だけ）
	float tip = filled * step((charge - turn) * TAU * r, 3.0) * (1.0 - ready);
	// 区切りの切れ目（1ドット。溜まりきったら消えて、1本の輪につながる）
	float from_tick = abs(fract(turn * gauge_ticks + 0.5) - 0.5) / gauge_ticks * TAU * r;
	float notch = step(from_tick, 0.75) * (1.0 - ready);
	vec3 full = mix(ready_color, vec3(1.0), 0.25 + 0.45 * beat);
	vec3 bar = mix(mix(gauge_color, vec3(1.0), 0.75 * tip), full, ready);
	bar *= mix(0.78, 1.0, step(gauge_inner + 2.5, r));
	vec3 lane = mix(gauge_back * 2.6, bar, filled);
	vec3 gauge = mix(gauge_back, lane, track * (1.0 - notch));
	color = mix(color, gauge, groove);

	color += spark * outer * 1.1;

	COLOR = vec4(color, max(inside * 0.94, groove));
}
