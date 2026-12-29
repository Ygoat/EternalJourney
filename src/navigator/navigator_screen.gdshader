shader_type canvas_item;
// 通信モニターに映る指揮官用AI。絵の1ドットを単位に、画面らしい効果を重ねる

uniform float dots = 44.0;                              // 絵の一辺のドット数
uniform float power : hint_range(0.0, 1.0) = 1.0;       // 0 = 消えている。上がると上下に開く
uniform float jolt : hint_range(0.0, 1.0) = 0.0;        // 映像の乱れ（話し始めに一瞬上げる）
uniform vec3 back_color : source_color = vec3(0.02, 0.09, 0.2);
uniform vec3 line_color : source_color = vec3(0.3, 0.78, 1.0);

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453);
}

vec4 dot_at(sampler2D tex, vec2 cell) {
	if (any(lessThan(cell, vec2(0.0))) || any(greaterThanEqual(cell, vec2(dots)))) {
		return vec4(0.0);
	}
	return textureLod(tex, (cell + 0.5) / dots, 0.0);
}

void fragment() {
	vec2 cell = floor(UV * dots);
	float frame = floor(TIME * 14.0);

	// ときどき、横の帯ごとに映像がずれて色が分かれる
	float burst = max(jolt, step(0.965, hash(vec2(floor(TIME * 5.0), 3.0))) * 0.6);
	float row = floor(cell.y / 3.0);
	float shift = step(0.45, hash(vec2(row, frame))) * floor((hash(vec2(frame, row)) - 0.5) * 11.0 * burst + 0.5);
	float split = step(0.05, burst);
	vec2 at = cell + vec2(shift, 0.0);
	vec4 art = dot_at(TEXTURE, at);
	art.r = mix(art.r, dot_at(TEXTURE, at + vec2(1.0, 0.0)).r, split);
	art.b = mix(art.b, dot_at(TEXTURE, at - vec2(1.0, 0.0)).b, split);

	// 奥の画面: 下ほど明るく、格子が流れる
	float grid = max(step(mod(cell.x + 2.0, 8.0), 0.5), step(mod(cell.y + floor(TIME * 3.0), 8.0), 0.5));
	vec3 color = back_color * (0.7 + 0.9 * UV.y) + line_color * grid * 0.1;
	// 輪郭のまわりだけ、画面の光がにじむ
	float near_art = max(max(dot_at(TEXTURE, at + vec2(1.0, 0.0)).a, dot_at(TEXTURE, at - vec2(1.0, 0.0)).a),
			max(dot_at(TEXTURE, at + vec2(0.0, 1.0)).a, dot_at(TEXTURE, at - vec2(0.0, 1.0)).a));
	color = mix(color, line_color, near_art * 0.4);

	// 画面の光の色に寄せる
	float light = dot(art.rgb, vec3(0.3, 0.59, 0.11));
	vec3 lit = mix(art.rgb, light * vec3(0.5, 0.95, 1.3), 0.14) * 1.1;
	color = mix(color, lit, art.a);

	// 走査線（1ドットの下半分を暗く）・上から下へ流れる光の帯・ちらつき・四隅の暗がり
	color *= mix(1.0, 0.82, step(0.5, fract(UV.y * dots)));
	float band = cell.y - (fract(TIME * 0.22) * 1.5 - 0.2) * dots;
	color += line_color * 0.16 * step(0.0, band) * step(band, 5.0) * (band + 1.0) / 6.0;
	color *= 0.95 + 0.05 * hash(vec2(frame, 7.0));
	color += (hash(cell + frame) - 0.5) * (0.02 + 0.3 * jolt);
	vec2 edge = abs(cell + 0.5 - dots * 0.5) / (dots * 0.5);
	color *= 1.0 - 0.45 * pow(max(edge.x, edge.y), 6.0);

	// 起動: 中央の横線から上下に開く。開ききるまでは白く光る
	float open = max(step(0.01, power) / dots, power);
	float visible_part = step(edge.y, open);
	color = mix(line_color * 1.4, color, smoothstep(0.3, 1.0, power));
	COLOR = vec4(color, visible_part * step(0.001, power));
}
