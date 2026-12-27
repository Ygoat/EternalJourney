shader_type spatial;
render_mode unshaded, shadows_disabled, depth_test_disabled, depth_draw_never, cull_disabled;
// 奥行きに応じたピンぼけと、画面の上下端のぼかし（ジオラマ風）
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear_mipmap;
uniform sampler2D depth : hint_depth_texture, repeat_disable, filter_nearest;
uniform float near_start = 7.5;
uniform float near_range = 3.0;
uniform float far_start = 22.0;
uniform float far_range = 45.0;
uniform float far_max = 0.6;
uniform float tilt = 0.55;
uniform float radius = 5.0;
void vertex() { POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0); }
float dist(vec2 uv, mat4 inv) {
	vec4 v = inv * vec4(uv * 2.0 - 1.0, texture(depth, uv).r, 1.0);
	return -v.z / v.w;
}
float coc(vec2 uv, mat4 inv) {
	float d = dist(uv, inv);
	float n = clamp((near_start - d) / near_range, 0.0, 1.0);
	float f = clamp((d - far_start) / far_range, 0.0, 1.0) * far_max;
	float t = smoothstep(0.55, 1.0, abs(uv.y * 2.0 - 1.0)) * tilt;
	return max(max(n, f), t);
}
void fragment() {
	vec2 px = 1.0 / VIEWPORT_SIZE;
	float own = coc(SCREEN_UV, INV_PROJECTION_MATRIX);
	vec3 sum = texture(screen, SCREEN_UV).rgb;
	float w = 1.0;
	// 渦巻き状に周りを拾う。手前のぼけは輪郭の外へもにじませる
	for (int i = 1; i < 28; i++) {
		float a = float(i) * 2.39996;
		float r = sqrt(float(i) / 28.0) * radius;
		vec2 uv = SCREEN_UV + vec2(cos(a), sin(a)) * r * px;
		float c = coc(uv, INV_PROJECTION_MATRIX);
		float k = step(r, max(own, c) * radius + 0.01) * step(r, c * radius + 0.75);
		sum += texture(screen, uv).rgb * k;
		w += k;
	}
	ALBEDO = sum / w;
}
