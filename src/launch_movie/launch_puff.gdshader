shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled, cull_disabled;
// 煙・水しぶき・雲の板（常にカメラを向く）。半透明は使わず、市松の抜けで薄くする
#include "launch_common.gdshaderinc"
uniform sampler2D sheet : filter_nearest, repeat_disable;
uniform float frames = 4.0;
uniform float row = 31.0;
uniform float glow_row = -1.0;
uniform float min_tone = 0.0;
// これより近い板は抜く（近づきすぎるとドットが粗くなるため）
uniform float near_cut = 2.5;
varying float v_frame;
varying float v_alpha;
varying float v_heat;
varying vec3 v_world;

void vertex() {
	float size = length(MODEL_MATRIX[0].xyz);
	v_frame = floor(fract(float(INSTANCE_ID) * 0.381) * frames);
	v_alpha = COLOR.a;
	v_heat = COLOR.r;
	v_world = MODEL_MATRIX[3].xyz;
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * size, INV_VIEW_MATRIX[1] * size, INV_VIEW_MATRIX[2] * size, MODEL_MATRIX[3]);
}

void fragment() {
	float dither = bayer(FRAGCOORD.xy);
	if (vanish > dither + 0.5) discard;
	vec4 t = texture(sheet, vec2((UV.x + v_frame) / frames, UV.y));
	float close = clamp((length(VERTEX) - near_cut) / (near_cut * 0.5), 0.0, 1.0);
	if (t.a < 0.5 || v_alpha * close < dither + 0.5) discard;
	float tone = max(floor(t.r * 5.0), min_tone);
	vec3 c = ramp(row, tone).rgb * tint;
	// 出た直後は噴射の色に光る
	if (glow_row >= 0.0 && v_heat > 0.55 + dither * 0.5) c = ramp(glow_row, tone + 0.6).rgb;
	float fog = fog_at(length(VERTEX), v_world.y, dither);
	ALBEDO = mix(c, fog_color, fog);
}
