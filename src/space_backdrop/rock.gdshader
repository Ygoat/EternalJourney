shader_type spatial;
render_mode unshaded, shadows_disabled;
// 小惑星・残骸・構造物: ノイズで凹凸を付け、4色に落とす
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 sun = vec3(-0.6, 0.55, 0.45);
uniform vec3 c0 : source_color = vec3(0.045, 0.045, 0.11);
uniform vec3 c1 : source_color = vec3(0.10, 0.10, 0.20);
uniform vec3 c2 : source_color = vec3(0.19, 0.19, 0.32);
uniform vec3 c3 : source_color = vec3(0.36, 0.36, 0.50);
// 表面の荒さ（岩は大きく、金属の板は小さく）
uniform float bumps = 5.0;
// 窓明かり（a が付いている窓の割合）
uniform vec4 lamp : source_color = vec4(0.0);
void fragment() {
	vec2 e = vec2(0.03, 0.0);
	vec2 u = UV * vec2(1.6, 1.0);
	float h = texture(noise, u).r;
	vec3 n = normalize(NORMAL + (texture(noise, u + e.xy).r - h) * bumps * TANGENT + (texture(noise, u + e.yx).r - h) * bumps * BINORMAL);
	float l = dot(n, normalize(sun));
	ALBEDO = l > 0.72 ? c3 : l > 0.32 ? c2 : l > -0.05 ? c1 : c0;
	vec2 cell = UV * vec2(18.0, 24.0);
	vec2 inside = fract(cell);
	float pick = fract(sin(dot(floor(cell), vec2(12.9898, 78.233))) * 43758.5453);
	if (pick < lamp.a && inside.x > 0.3 && inside.y > 0.3) ALBEDO = lamp.rgb;
}
