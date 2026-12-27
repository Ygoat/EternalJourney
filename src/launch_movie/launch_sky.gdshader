shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled, fog_disabled;
// 空: 段階的な色の変わり目・太陽や月・雲・星。space を 1 にすると宇宙になる
#include "launch_common.gdshaderinc"
uniform vec3 zenith : source_color = vec3(0.1, 0.3, 0.8);
uniform vec3 middle : source_color = vec3(0.4, 0.6, 0.9);
uniform vec3 horizon : source_color = vec3(0.9, 0.9, 1.0);
uniform vec3 cloud_light : source_color = vec3(1.0);
uniform vec3 cloud_dark : source_color = vec3(0.6, 0.7, 0.9);
uniform float clouds = 0.5;
uniform vec3 sun_dir = vec3(0.0, 0.5, -0.8);
uniform vec3 sun_color : source_color = vec3(1.0, 0.95, 0.8);
uniform float sun_size = 0.05;
// 1 にすると、クレーターのある月になる
uniform float moon = 0.0;
uniform float stars = 0.0;
uniform float space = 0.0;
varying vec3 v_dir;

void vertex() { v_dir = VERTEX; }

void fragment() {
	float dither = bayer(FRAGCOORD.xy);
	vec3 d = normalize(v_dir);
	float h = clamp(d.y, 0.0, 1.0);
	float level = floor(pow(h, 0.6) * 14.0 + dither) / 14.0;
	vec3 c = level < 0.45 ? mix(horizon, middle, level / 0.45) : mix(middle, zenith, (level - 0.45) / 0.55);
	// 太陽・月と、そのまわりの光の輪
	vec3 s = normalize(sun_dir);
	float angle = acos(clamp(dot(d, s), -1.0, 1.0));
	float halo = floor(clamp(1.0 - angle / (sun_size * 9.0), 0.0, 1.0) * 7.0 + dither) / 7.0;
	c = mix(c, sun_color, halo * halo * 0.6);
	if (angle < sun_size) {
		float crater = step(0.56, vnoise(floor((d.xy - s.xy) / sun_size * 14.0) / 14.0 * 3.2 + 7.0));
		c = sun_color * (1.0 - moon * 0.2 * crater);
	}
	if (d.y > 0.02 && clouds > 0.0) {
		vec2 p = d.xz / (d.y + 0.12) * 1.5 + vec2(TIME * 0.02, 0.0);
		p = floor(p * 26.0) / 26.0;
		float n = vnoise(p) * 0.5 + vnoise(p * 2.1) * 0.3 + vnoise(p * 4.7) * 0.2;
		float body = n - (1.0 - clouds) * 0.75;
		if (body > 0.0) {
			float lit = clamp(body * 5.0 + (vnoise(p * 2.1 + s.xz * 0.35) - 0.5) * -1.2 + dither * 0.5, 0.0, 1.0);
			c = mix(c, mix(cloud_dark, cloud_light, floor(lit * 3.0 + 0.5) / 3.0), clamp(d.y * 9.0, 0.0, 1.0) * 0.92 * smoothstep(sun_size, sun_size * 1.7, angle + dither * 0.02));
		}
	}
	// 星。宇宙に近づくほど全方位に出る
	vec3 dark = vec3(0.003, 0.004, 0.018) + vec3(0.012, 0.006, 0.04) * vnoise(d.xy * 4.0 + d.z * 3.0);
	c = mix(c, dark, clamp(floor(space * 17.0 + dither) / 16.0, 0.0, 1.0));
	vec2 q = vec2(atan(d.x, -d.z) * 60.0, d.y * 70.0);
	if (abs(d.y) > 0.75) q = d.xz * 75.0 + 300.0;
	float k = hash(floor(q));
	if (k > 0.985 && length(fract(q) - 0.5) < 0.2 + (k - 0.985) * 14.0) {
		float twinkle = 0.65 + 0.35 * sin(TIME * 3.0 + k * 900.0);
		c += vec3(0.75, 0.85, 1.0) * twinkle * max(stars * smoothstep(0.05, 0.3, d.y), space);
	}
	ALBEDO = c;
}
