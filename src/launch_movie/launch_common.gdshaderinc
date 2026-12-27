// 出撃ムービーの立体に共通する塗り方: 光の強さを5段階の色（ramps.png の1行）に落とし、境目を市松で混ぜる
uniform sampler2D ramps : source_color, filter_nearest, repeat_disable;
uniform vec3 tint : source_color = vec3(1.0);
uniform float ambient = 0.22;
uniform vec3 fog_color : source_color = vec3(0.5);
uniform float fog_near = 20.0;
uniform float fog_far = 80.0;
// 地面にたまる霧（この高さより下を濃くする）
uniform float mist_height = -100.0;
uniform float mist = 0.0;
// 宇宙に出たら、地上の景色を市松で抜いて消す
uniform float vanish = 0.0;

varying float v_row;
varying float v_shade;
varying float v_fog;
varying float v_glow;

float bayer(vec2 at) {
	ivec2 p = ivec2(at);
	const int m[16] = int[](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
	return (float(m[(p.y & 3) * 4 + (p.x & 3)]) + 0.5) / 16.0 - 0.5;
}

float hash(vec2 p) {
	p = fract(p * vec2(0.1031, 0.1030));
	p += dot(p, p.yx + 33.33);
	return fract((p.x + p.y) * p.x);
}

float vnoise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1.0, 0.0)), f.x), mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), f.x), f.y);
}

vec4 ramp(float row, float tone) {
	return texture(ramps, vec2((floor(clamp(tone, 0.0, 4.0)) + 0.5) / 5.0, (floor(row) + 0.5) / float(textureSize(ramps, 0).y)));
}

float fog_at(float view_distance, float height, float dither) {
	float f = clamp((view_distance - fog_near) / (fog_far - fog_near), 0.0, 1.0);
	f = max(f, mist * clamp((mist_height - height) / 6.0, 0.0, 1.0) * clamp(view_distance / 22.0, 0.0, 1.0));
	return clamp(floor(f * 12.0 + dither) / 12.0, 0.0, 1.0);
}

// 面に貼り付いた、一辺 1/scale のドットの模様
vec2 texel(vec3 world, vec3 normal, float scale) {
	vec3 a = abs(normal);
	vec2 uv = a.y > 0.6 ? world.xz : (a.x > a.z ? world.zy : world.xy);
	return floor(uv * scale);
}
