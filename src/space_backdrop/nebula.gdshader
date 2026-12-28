shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
// 星雲: 重ねたノイズを段階的な色に落とし、境目を市松模様で混ぜる（ドット絵の混色）
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 deep : source_color = vec3(0.012, 0.014, 0.045);
uniform vec3 mid : source_color = vec3(0.05, 0.05, 0.16);
uniform vec3 high : source_color = vec3(0.12, 0.08, 0.27);
uniform vec3 hot : source_color = vec3(0.08, 0.22, 0.36);
uniform float drift = 0.004;
// 雲の濃さ（0 で薄い。上げるほど画面を埋める）
uniform float density = 0.0;
float bayer(ivec2 p) {
	const int m[16] = int[](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
	return (float(m[(p.y & 3) * 4 + (p.x & 3)]) + 0.5) / 16.0 - 0.5;
}
void fragment() {
	vec2 uv = UV * vec2(1.0, 1.8);
	uv.y -= TIME * drift;
	float warp = texture(noise, uv * 0.5).r;
	float n = texture(noise, uv * 0.8 + warp * 0.35).r;
	float m = texture(noise, uv * 0.45 + vec2(0.37, 0.11) - warp * 0.2).r;
	float d = bayer(ivec2(FRAGCOORD.xy)) * 0.07;
	float a = smoothstep(0.42 - density, 0.80 - density, n);
	float b = smoothstep(0.52 - density, 0.86 - density, m) * a;
	a = floor((a + d) * 6.0) / 6.0;
	b = floor((b + d) * 5.0) / 5.0;
	vec3 c = mix(deep, mid, clamp(a * 1.4, 0.0, 1.0));
	c = mix(c, high, clamp(a * a, 0.0, 1.0));
	c = mix(c, hot, clamp(b, 0.0, 1.0) * 0.8);
	ALBEDO = c;
}
