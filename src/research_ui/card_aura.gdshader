shader_type canvas_item;
// 研究カードの後光: レアリティごとに、にじむ光・炎・回る光線・縁を走る光を重ねる。
// 1ドット = 2px の格子で描き、明るさを段に分ける
render_mode unshaded, blend_add;

uniform vec2 size_dots = vec2(212.0, 320.0);
uniform vec2 card_dots = vec2(108.0, 216.0);
uniform vec3 tint : source_color = vec3(0.4, 0.7, 1.0);
uniform float power : hint_range(0.0, 2.0) = 0.5;         // 明るさ
uniform float reach = 12.0;                               // 光が届く幅（ドット）
uniform float beat : hint_range(0.0, 1.0) = 0.0;          // 脈動の深さ
uniform float flame : hint_range(0.0, 1.0) = 0.0;         // 炎のゆらめき
uniform float rays : hint_range(0.0, 1.0) = 0.0;          // 回る光線
uniform float runners = 0.0;                              // 縁を走る光の数
uniform float rainbow : hint_range(0.0, 1.0) = 0.0;
uniform float phase = 0.0;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
}

void fragment() {
	vec2 cell = floor(UV * size_dots);
	vec2 p = cell + 0.5 - size_dots * 0.5;
	float t = floor((TIME + phase) * 14.0) / 14.0;
	float checker = (mod(cell.x + cell.y, 2.0) - 0.5) * 0.1;
	vec2 half_card = card_dots * 0.5;
	vec2 q = abs(p) - half_card + 7.0;
	float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - 7.0;
	float turn = atan(p.y / half_card.y, p.x / half_card.x) / TAU;   // 縁に沿った位置（0〜1）
	vec3 glow = mix(tint, hue(turn + t * 0.16), rainbow);
	float swell = 1.0 + beat * 0.35 * sin(t * 3.4);

	// 縁からにじむ光。炎は上へ流れる
	float lick = noise(vec2(p.x * 0.11, p.y * 0.075 + t * 3.2)) * 0.7 + noise(vec2(p.x * 0.27, p.y * 0.16 + t * 5.5)) * 0.3;
	float width = reach * swell * mix(1.0, 0.45 + 1.35 * lick, flame);
	float edge = clamp(1.0 - max(d, 0.0) / width, 0.0, 1.0);
	float light = edge * edge;

	// 回る光線
	float angle = atan(p.y, p.x);
	float spoke = noise(vec2(cos(angle + t * 0.22), sin(angle + t * 0.22)) * 5.0) * noise(vec2(cos(angle - t * 0.13), sin(angle - t * 0.13)) * 9.0 + 7.0);
	light += rays * smoothstep(0.16, 0.5, spoke) * clamp(1.0 - max(d, 0.0) / 50.0, 0.0, 1.0) * 0.75;

	// 縁を走る光（尾を引く）
	if (runners > 0.0) {
		float tail = fract(turn * runners - t * 0.42);
		light += step(abs(d - 1.5), 2.0) * smoothstep(0.55, 1.0, tail) * 1.1;
		light += clamp(1.0 - abs(d) / 9.0, 0.0, 1.0) * smoothstep(0.86, 1.0, tail) * 0.8;
	}

	light = floor((light + checker * step(0.02, light)) * 7.0) / 7.0;
	vec3 color = mix(glow, vec3(1.0), clamp(light - 0.75, 0.0, 0.6)) * max(light, 0.0) * power;
	COLOR = vec4(color, COLOR.a);
}
