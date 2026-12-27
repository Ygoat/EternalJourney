shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;
// 海と川: 波の模様・きらめき・船が立てる泡
#include "launch_common.gdshaderinc"
uniform float row_sea = 29.0;
uniform float texel_scale = 5.0;
uniform vec3 sun_dir = vec3(0.0, 0.5, -0.8);
uniform float glitter = 0.75;
uniform float swell_height = 1.0;
// 船の位置（xz）・進む向きの航跡の強さ・波紋の半径
uniform vec2 ship_at = vec2(0.0);
uniform float wake = 0.0;
uniform float ring = -1.0;
uniform float shadow = 1.0;
varying vec3 v_world;

void vertex() {
	v_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float swell = sin(v_world.x * 0.22 + TIME * 1.1) * 0.22 + sin(v_world.z * 0.31 - TIME * 1.4 + v_world.x * 0.1) * 0.2;
	VERTEX.y += swell * swell_height;
}

void fragment() {
	float dither = bayer(FRAGCOORD.xy);
	if (vanish > dither + 0.5) discard;
	float dist = length(VERTEX);
	// 遠くほど模様を粗くして、ちらつきを抑える
	float scale = dist > 45.0 ? texel_scale * 0.35 : dist > 22.0 ? texel_scale * 0.6 : texel_scale;
	vec2 p = floor(v_world.xz * scale) / scale;
	float a = vnoise(p * vec2(0.35, 0.8) + vec2(TIME * 0.5, TIME * 0.35));
	float b = vnoise(p * vec2(0.9, 1.7) - vec2(TIME * 0.6, TIME * 0.2));
	float wave = a * 0.62 + b * 0.38;
	float tone = 1.35 + (wave - 0.5) * 4.2 + dither * 0.4;
	// 波頭
	float crest = 1.0 - abs(wave - 0.62) * 22.0;
	tone += clamp(crest, 0.0, 1.0) * 1.6;
	// 太陽の照り返し
	vec3 to_eye = normalize(CAMERA_POSITION_WORLD - v_world);
	vec3 n = normalize(vec3((a - 0.5) * 0.7, 1.0, (b - 0.5) * 0.7));
	float shine = pow(clamp(dot(reflect(-to_eye, n), normalize(sun_dir)), 0.0, 1.0), 26.0) * glitter;
	vec3 color = ramp(row_sea, tone).rgb;
	if (shine > 0.35 + dither * 0.5) color = vec3(1.0);
	// 泡
	vec2 from_ship = p - ship_at;
	float froth = vnoise(p * 1.9 + vec2(0.0, TIME * 1.2));
	float foam = 0.0;
	if (wake > 0.0 && from_ship.y > -2.0) {
		float side = abs(from_ship.x);
		float arm = abs(side - 1.2 - from_ship.y * 0.30);
		float fade = clamp(1.0 - from_ship.y / 46.0, 0.0, 1.0);
		foam = max(clamp(1.0 - arm / (0.5 + from_ship.y * 0.05), 0.0, 1.0), clamp(1.0 - side / (1.0 + from_ship.y * 0.10), 0.0, 1.0) * 0.8) * fade * wake;
	}
	if (ring >= 0.0) {
		float r = length(from_ship);
		foam = max(foam, clamp(1.0 - abs(r - ring) / (0.8 + ring * 0.10), 0.0, 1.0) * clamp(1.6 - ring / 24.0, 0.0, 1.0));
		foam = max(foam, clamp(1.0 - r / max(ring * 0.8, 0.01), 0.0, 1.0) * clamp(1.5 - ring / 18.0, 0.0, 1.0));
	}
	if (foam > 0.25 + froth * 0.75) color = ramp(30.0, 3.0 + foam + dither).rgb;
	else if (foam > 0.1 + froth * 0.5) color = ramp(row_sea, 3.6).rgb;
	// 船の影
	if (length(from_ship * vec2(1.0, 0.75)) < 2.3) color *= mix(0.55, 1.0, shadow);
	float fog = fog_at(dist, v_world.y, dither);
	ALBEDO = mix(color * tint, fog_color, fog);
}
