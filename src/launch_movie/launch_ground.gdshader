shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, fog_disabled;
// 地面: 上を向いた面と崖で色を変え、崖には地層、地割れには溶岩を出す
#include "launch_common.gdshaderinc"
uniform float row_top = 17.0;
uniform float row_side = 18.0;
uniform float row_patch = 19.0;
uniform float patches = 0.35;
uniform float strata = 0.0;
uniform float cracks = 0.0;
uniform float row_crack = 24.0;
uniform float texel_scale = 6.0;
// 不時着した船が削った跡（x = 手前の端の z、y = 奥の端の z、z = 深さ）
uniform vec3 furrow = vec3(0.0);
varying vec3 v_world;
varying vec3 v_normal;
varying float v_dug;

// ひび割れ（いちばん近い2点からの距離の差）
float crack(vec2 p) {
	vec2 i = floor(p);
	float a = 9.0;
	float b = 9.0;
	for (int y = -1; y <= 1; y++) {
		for (int x = -1; x <= 1; x++) {
			vec2 c = i + vec2(float(x), float(y));
			float d = distance(p, c + vec2(hash(c), hash(c + 17.3)));
			if (d < a) { b = a; a = d; } else if (d < b) { b = d; }
		}
	}
	return b - a;
}

void vertex() {
	v_dug = 0.0;
	if (furrow.z > 0.0) {
		float inside = smoothstep(furrow.x - 1.5, furrow.x + 1.0, VERTEX.z) * (1.0 - smoothstep(furrow.y - 5.0, furrow.y, VERTEX.z));
		float side = abs(VERTEX.x) + sin(VERTEX.z * 1.3) * 0.3;
		float rim = (side - 4.0) / 1.0;
		v_dug = inside * (1.0 - smoothstep(2.4, 4.2, side));
		VERTEX.y += (exp(-rim * rim) * 0.75 - (1.0 - smoothstep(1.4, 3.2, side))) * furrow.z * inside;
	}
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_normal = NORMAL;
}

void fragment() {
	float dither = bayer(FRAGCOORD.xy);
	if (vanish > dither + 0.5) discard;
	vec3 n = normalize(v_normal);
	vec2 cell = texel(v_world, n, texel_scale);
	float grain = hash(cell);
	v_glow = 0.0;
	v_shade = (grain - 0.5) * 0.9;
	if (n.y > 0.78 + (grain - 0.5) * 0.12) {
		float spot = vnoise(cell * 0.035) * 0.7 + vnoise(cell * 0.13) * 0.3;
		v_row = spot + (grain - 0.5) * 0.1 < patches ? row_patch : row_top;
		v_shade += (vnoise(cell * 0.08) - 0.5) * 1.2;
		if (grain > 0.985) v_shade -= 2.0;
	} else {
		v_row = row_side;
		float band = floor(v_world.y * 1.6 + vnoise(cell * 0.05) * 1.5);
		v_shade += (hash(vec2(band, 3.0)) - 0.5) * 2.2 * strata;
	}
	// 掘り返された土は、崖の色を暗くして出す
	if (v_dug > 0.35 + dither * 0.4) {
		v_row = row_side;
		v_shade -= 0.9 + 0.6 * v_dug;
	}
	if (cracks > 0.0) {
		float c = crack(cell / texel_scale * 0.32);
		float heat = clamp(vnoise(v_world.xz * 0.06) * 1.5 - 0.25, 0.0, 1.0) * cracks;
		if (c < 0.05 + 0.10 * heat) {
			v_shade -= 1.8;
			if (c < 0.10 * heat) {
				v_row = row_crack;
				v_glow = 1.0;
			}
		}
	}
	v_fog = fog_at(length(VERTEX), v_world.y, dither);
	ALBEDO = vec3(1.0);
	float pulse = 2.4 + sin(TIME * 1.7 + v_world.x * 0.4 + v_world.z * 0.3) * 1.2 + dither;
	EMISSION = fog_color * v_fog + ramp(v_row, pulse).rgb * v_glow * (1.0 - v_fog);
}
#include "launch_light.gdshaderinc"
