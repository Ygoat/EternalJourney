shader_type canvas_item;
render_mode unshaded;
// 画面の端ほど背景をぼかして暗くし、中央の戦闘に目を向けさせる（背景と星だけに掛け、船・敵・UI には掛けない）
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_linear;
uniform float clear_radius = 0.55;
uniform float blur_px = 7.0;
uniform float darken = 0.45;

void fragment() {
	vec2 from_center = (UV - 0.5) * vec2(1.0, 0.9) * 2.0;
	float edge = smoothstep(clear_radius, 1.35, length(from_center));
	vec3 sum = texture(screen, SCREEN_UV).rgb;
	if (edge > 0.01) {
		for (int i = 0; i < 12; i++) {
			float a = float(i) * 2.39996;
			vec2 at = vec2(cos(a), sin(a)) * sqrt((float(i) + 0.5) / 12.0) * blur_px * edge;
			sum += texture(screen, SCREEN_UV + at / vec2(720.0, 1280.0)).rgb;
		}
		sum /= 13.0;
	}
	COLOR = vec4(sum * (1.0 - darken * edge), 1.0);
}
