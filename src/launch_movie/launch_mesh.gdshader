shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, fog_disabled, cull_disabled;
// 船・木・岩・廃墟。色の行番号を UV.x に入れておく
#include "launch_common.gdshaderinc"
uniform float row_scale = 1.0;
uniform float texel_scale = 9.0;
uniform float grain = 0.5;
uniform float sway = 0.0;
uniform float windows = 0.0;
// 1つごとの明るさのばらつき
uniform float variety = 0.0;
varying vec3 v_world;
varying vec3 v_normal;
varying float v_tone;

void vertex() {
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	v_normal = normalize(mat3(MODEL_MATRIX) * NORMAL);
	if (sway > 0.0) {
		float bend = sin(TIME * 2.2 + v_world.x * 0.35 + v_world.z * 0.25) * sway * max(VERTEX.y, 0.0);
		VERTEX.x += bend;
	}
	v_tone = COLOR.r - 0.5 + (hash(floor(MODEL_MATRIX[3].xz * 3.0)) - 0.5) * variety;
}

void fragment() {
	float dither = bayer(FRAGCOORD.xy);
	if (vanish > dither + 0.5) discard;
	v_row = UV.x * row_scale + 0.001;
	vec2 cell = texel(v_world, v_normal, texel_scale);
	v_shade = (hash(cell) - 0.5) * grain + v_tone * 1.6;
	if (windows > 0.0 && abs(v_normal.y) < 0.4) {
		// 割れた窓の並び
		vec2 w = mod(cell, vec2(5.0, 7.0));
		if (w.x >= 1.0 && w.x < 4.0 && w.y >= 2.0 && w.y < 6.0 && hash(floor(cell / vec2(5.0, 7.0))) > 0.25) {
			v_shade -= 2.4;
		}
	}
	vec4 base = ramp(v_row, 3.0);
	v_glow = base.a < 0.9 ? 1.0 : 0.0;
	v_fog = fog_at(length(VERTEX), v_world.y, dither);
	// 裏向きの面でも、作ったときの向きのまま陰影を付ける
	NORMAL = normalize((VIEW_MATRIX * vec4(v_normal, 0.0)).xyz);
	ALBEDO = vec3(1.0);
	EMISSION = fog_color * v_fog + base.rgb * v_glow * (1.0 - v_fog);
}
#include "launch_light.gdshaderinc"
