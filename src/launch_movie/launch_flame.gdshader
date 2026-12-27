shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled, cull_disabled;
// 噴射の炎（UV.y = 0 が根元、1 が先端）
uniform float power = 1.0;
uniform vec3 core : source_color = vec3(1.0, 0.98, 0.85);
uniform vec3 mid : source_color = vec3(1.0, 0.72, 0.25);
uniform vec3 tip : source_color = vec3(0.95, 0.32, 0.10);
void vertex() {
	float flick = 0.85 + 0.15 * sin(TIME * 71.0) + 0.1 * sin(TIME * 43.0);
	VERTEX.y *= power * flick;
	VERTEX.xz *= 0.7 + 0.3 * min(power, 1.4);
}
void fragment() {
	ivec2 p = ivec2(FRAGCOORD.xy);
	float dither = float((p.x + p.y) & 1) * 0.5 - 0.25;
	float v = UV.y + dither * 0.16;
	if (power < 0.03 || v > 0.92) discard;
	ALBEDO = v < 0.34 ? core : v < 0.66 ? mid : tip;
}
