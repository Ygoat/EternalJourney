shader_type spatial;
render_mode unshaded, shadows_disabled;
// 惑星: 地形のノイズと昼夜の境を、決まった色数に落とす
uniform sampler2D noise : repeat_enable, filter_linear_mipmap;
uniform vec3 sun = vec3(-0.6, 0.55, 0.45);
uniform vec3 ramp0 : source_color = vec3(0.03, 0.05, 0.16);
uniform vec3 ramp1 : source_color = vec3(0.06, 0.16, 0.40);
uniform vec3 ramp2 : source_color = vec3(0.10, 0.38, 0.66);
uniform vec3 ramp3 : source_color = vec3(0.32, 0.70, 0.84);
uniform vec3 land : source_color = vec3(0.30, 0.52, 0.42);
uniform vec3 cloud : source_color = vec3(0.86, 0.94, 1.0);
uniform vec3 rim : source_color = vec3(0.25, 0.75, 1.0);
uniform float haze = 0.45;
uniform vec3 haze_color : source_color = vec3(0.152, 0.188, 0.333);
// 1 なら恒星（自分で光る。昼夜がなく、中心ほど明るい）
uniform float star = 0.0;
float bayer(ivec2 p) {
	const int m[16] = int[](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
	return (float(m[(p.y & 3) * 4 + (p.x & 3)]) + 0.5) / 16.0 - 0.5;
}
void fragment() {
	vec3 n = normalize(NORMAL);
	float l = mix(dot(n, normalize(sun)), dot(n, normalize(VIEW)) * 0.95 - 0.12, star);
	float dith = bayer(ivec2(FRAGCOORD.xy));
	float terr = texture(noise, UV * vec2(2.0, 1.0)).r;
	float cl = texture(noise, UV * vec2(3.0, 2.0) + vec2(TIME * 0.004, 0.3)).r;
	float level = clamp(floor((l * 0.9 + 0.22) * 4.0 + dith * 0.25), 0.0, 3.0);
	vec3 c = level < 0.5 ? ramp0 : level < 1.5 ? ramp1 : level < 2.5 ? ramp2 : ramp3;
	if (terr > 0.56 && star < 0.5) c = mix(c, land * (0.18 + level * 0.32), 0.75);
	if (star > 0.5) c = mix(c, ramp3, step(0.57 + dith * 0.06, cl) * 0.6);
	else if (cl > 0.60 + dith * 0.05) c = mix(c, cloud * (0.12 + level * 0.30), 0.7);
	float f = pow(1.0 - clamp(dot(n, normalize(VIEW)), 0.0, 1.0), 3.0);
	f = floor((f + dith * 0.12) * 5.0) / 5.0;
	c += rim * f * clamp(l + 0.35, 0.0, 1.0) * 1.1;
	// 前景を読みやすくするため、全体を沈める
	ALBEDO = mix(c, haze_color, haze);
}
