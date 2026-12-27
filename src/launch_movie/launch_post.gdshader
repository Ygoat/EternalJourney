shader_type spatial;
render_mode unshaded, shadows_disabled, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled;
// 仕上げ: 奥行きと画面の上下のピンぼけ（ジオラマ風）・明るい所のにじみ・太陽からの光の筋・周辺減光
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform sampler2D depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform float focus = 14.0;
uniform float focus_range = 9.0;
uniform float far_blur = 0.42;
uniform float tilt = 0.7;
uniform float radius = 4.5;
uniform float bloom = 0.4;
uniform float rays = 0.0;
// これより奥（値が小さい）なら空とみなす
uniform float sky_depth = 0.0008;
uniform vec2 sun_uv = vec2(0.5, 0.3);
uniform vec3 ray_color : source_color = vec3(1.0, 0.9, 0.7);

void vertex() { POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0); }

float coc(vec2 uv, mat4 inv) {
	vec4 v = inv * vec4(uv * 2.0 - 1.0, texture(depth, uv).r, 1.0);
	float d = -v.z / v.w;
	float n = clamp((focus - focus_range * 0.6 - d) / (focus * 0.6), 0.0, 1.0);
	float f = clamp((d - focus - focus_range) / (focus_range * 4.0), 0.0, 1.0) * far_blur;
	float t = smoothstep(0.62, 1.0, abs(uv.y * 2.0 - 1.0)) * tilt;
	return max(max(n, f), t);
}

vec3 bright(vec2 uv) {
	vec3 c = texture(screen, uv).rgb;
	return c * smoothstep(0.72, 1.0, max(c.r, max(c.g, c.b)));
}

void fragment() {
	vec2 px = 1.0 / VIEWPORT_SIZE;
	float own = coc(SCREEN_UV, INV_PROJECTION_MATRIX);
	vec3 sum = texture(screen, SCREEN_UV).rgb;
	float w = 1.0;
	vec3 glow = vec3(0.0);
	for (int i = 1; i < 24; i++) {
		float a = float(i) * 2.39996;
		float r = sqrt(float(i) / 24.0);
		vec2 way = vec2(cos(a), sin(a));
		vec2 uv = SCREEN_UV + way * r * radius * px;
		float c = coc(uv, INV_PROJECTION_MATRIX);
		float k = step(r, max(own, c) + 0.002) * step(r, c + 0.17);
		sum += texture(screen, uv).rgb * k;
		w += k;
		glow += bright(SCREEN_UV + way * r * 15.0 * px) * (1.0 - r * 0.6);
	}
	vec3 color = sum / w + glow / 23.0 * bloom;
	if (rays > 0.0) {
		vec3 shaft = vec3(0.0);
		vec2 step_uv = (sun_uv - SCREEN_UV) / 18.0;
		vec2 at = SCREEN_UV;
		for (int i = 0; i < 18; i++) {
			at += step_uv;
			vec2 u = clamp(at, vec2(0.002), vec2(0.998));
			shaft += step(texture(depth, u).r, sky_depth) * vec3(1.0 - float(i) / 24.0);
		}
		color += ray_color * shaft / 18.0 * rays * (1.0 - smoothstep(0.1, 1.1, distance(SCREEN_UV, sun_uv)));
	}
	vec2 v = SCREEN_UV - 0.5;
	color *= 1.0 - dot(v, v) * 0.75;
	ALBEDO = color;
}
