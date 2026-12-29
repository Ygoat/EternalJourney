shader_type canvas_item;
// 研究カードの本体と紋章: ドット絵の法線に、動く光を当てて立体に見せる（HD-2D の質感）。
// 光は段に分けて塗り、コマ送りで動かす。sheen は斜めに走る照り返し
render_mode unshaded;

uniform vec3 light_color : source_color = vec3(1.0);
uniform float light_power : hint_range(0.0, 2.0) = 0.5;   // 動く光の強さ
uniform float sheen_power : hint_range(0.0, 2.0) = 0.0;   // 照り返しの強さ
uniform float sheen_period = 4.0;                         // 照り返しが走る間隔（秒）
uniform float rainbow : hint_range(0.0, 1.0) = 0.0;       // 照り返しを虹色にする割合
uniform float phase = 0.0;                                // カードごとのずれ（秒）

vec3 hue(float h) {
	return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
}

void fragment() {
	vec4 base = texture(TEXTURE, UV);
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 dot_at = floor(UV * size);
	vec2 p = (dot_at - size * 0.5) / size.x;
	vec3 n = normalize(texture(NORMAL_TEXTURE, UV).xyz * 2.0 - 1.0);
	float t = floor((TIME + phase) * 14.0) / 14.0;

	// カードの前をゆっくり巡る光
	vec2 light_at = vec2(cos(t * 0.9), sin(t * 0.7) * 1.3) * 0.42;
	vec3 to_light = vec3(light_at - p, 0.42);
	float fall = 1.0 / (1.0 + dot(to_light, to_light) * 1.6);
	vec3 l = normalize(to_light) * vec3(1.0, -1.0, 1.0);
	// 境目は市松で馴染ませる
	float dither = (mod(dot_at.x + dot_at.y, 2.0) - 0.5) * 0.09;
	float diffuse = floor((max(dot(n, l), 0.0) * fall + dither) * 6.0) / 6.0;
	float spec = step(0.5, pow(max(dot(n, normalize(l + vec3(0.0, 0.0, 1.0))), 0.0), 22.0) * fall * 1.5);
	float slope = 1.0 - step(0.985, n.z);                 // 斜めの面（枠の角）だけが鋭く光る
	vec3 color = base.rgb * mix(1.0, 0.72 + 0.75 * diffuse, min(light_power, 1.0));
	color += light_color * (diffuse * 0.16 + spec * slope * 0.5) * light_power;

	// 照り返し
	float across = p.x + p.y * 0.45;
	float head = mix(-1.3, 1.3 + 1.2 * sheen_period, fract(t / sheen_period));
	float gap = across - head;
	float band = step(abs(gap), 0.075) + 0.45 * step(abs(gap + 0.16), 0.03);
	float bright = max(base.r, max(base.g, base.b));
	vec3 sheen = mix(mix(light_color, vec3(1.0), 0.5), hue(across * 0.9 + t * 0.35), rainbow);
	color += sheen * band * sheen_power * (0.16 + 0.55 * bright * slope + 0.2 * bright);

	COLOR = vec4(color, COLOR.a);
}
