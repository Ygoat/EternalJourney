shader_type canvas_item;
// 研究カードの窓の中: 奥行きのある台座と、立ちのぼる光・塵。1ドット = 2px の格子で描く
render_mode unshaded;

uniform vec2 size_dots = vec2(86.0, 74.0);
uniform vec3 tint : source_color = vec3(0.4, 0.7, 1.0);
uniform float power : hint_range(0.0, 1.5) = 0.4;         // 光の強さ
uniform float rainbow : hint_range(0.0, 1.0) = 0.0;
uniform float phase = 0.0;

const float HORIZON = 48.0;                               // 床の始まり（ドット）

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
}

float steps(float v, float n) {
	return floor(clamp(v, 0.0, 1.0) * n) / n;
}

void fragment() {
	vec2 p = floor(UV * size_dots);
	float t = floor((TIME + phase) * 14.0) / 14.0;
	float x = p.x + 0.5 - size_dots.x * 0.5;
	vec3 glow = mix(tint, hue(x * 0.012 + p.y * 0.006 + t * 0.18), rainbow * 0.65);
	float checker = mod(p.x + p.y, 2.0) - 0.5;

	// 奥の壁: 下ほど明るい
	vec3 color = mix(vec3(0.016, 0.022, 0.065), glow * 0.34, steps(p.y / HORIZON + checker * 0.12, 6.0) * (0.3 + 0.7 * power));
	// 上から差す光の筋
	float slant = x + p.y * 0.35;
	float ray = 0.5 + 0.5 * sin(slant * 0.23 + t * 0.5) * sin(slant * 0.11 - t * 0.33);
	color += glow * steps(ray * ray * (1.0 - p.y / 70.0) + checker * 0.08, 5.0) * 0.42 * power;

	if (p.y >= HORIZON) {
		// 床: 手前ほど間隔が広がる格子
		float depth = (p.y - HORIZON + 1.0) / (size_dots.y - HORIZON);
		float z = 5.0 / (depth + 0.12);
		float across = x / (0.35 + depth * 1.1);
		float grid = max(step(fract(z * 0.5 + t * 0.12), 0.14), step(abs(fract(across / 13.0 + 0.5) - 0.5), 0.04));
		color = mix(vec3(0.02, 0.028, 0.08), glow * 0.22, power * 0.6) + glow * grid * (0.16 + 0.4 * power) * (0.4 + depth * 0.6);
		// 紋章の足もとの光だまり
		vec2 q = vec2(x / 34.0, (p.y - 61.0) / 9.0);
		color += glow * steps(1.0 - dot(q, q) + checker * 0.1, 5.0) * (0.35 + 0.75 * power);
	}
	// 台座から立つ光
	float beam = steps((1.0 - abs(x) / (17.0 + 9.0 * p.y / size_dots.y)) * smoothstep(-20.0, 58.0, p.y) + checker * 0.06, 6.0);
	color += glow * beam * step(p.y, 61.0) * 0.55 * power;

	// 昇っていく塵
	for (int i = 0; i < 12; i++) {
		float k = float(i);
		float life = fract(t * (0.10 + 0.14 * hash(vec2(k, 3.0))) + hash(vec2(k, 9.0)));
		vec2 at = floor(vec2(hash(vec2(k, 1.0)) * size_dots.x + sin(t + k) * 3.0, size_dots.y * (1.0 - life)));
		vec2 d = abs(p - at);
		float on = step(d.x + d.y, mod(k, 3.0) < 0.5 ? 1.0 : 0.0) * step(k, 3.0 + 9.0 * power);
		color += mix(glow, vec3(1.0), 0.4) * on * sin(life * PI) * 0.9;
	}
	// 縁は暗く沈めて奥行きを出す
	vec2 e = min(p, size_dots - 1.0 - p);
	color *= 0.55 + 0.45 * steps(min(e.x, e.y) / 7.0, 3.0);
	COLOR = vec4(color, COLOR.a);
}
