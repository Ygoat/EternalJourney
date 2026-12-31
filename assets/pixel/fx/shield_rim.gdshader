shader_type canvas_item;
render_mode unshaded, blend_add;
// 船の輪郭に沿って青く光るシールド。船の絵の透明度から縁を求めるので、船の種類が変わっても形が合う
const int MAX_HITS = 6;
// 船の絵の外側へ広げて描く幅（ドット）
const float PAD = 12.0;
// 縁からの距離を調べる段の数
const int RINGS = 5;
// 当たった場所（xy は絵のドット単位、z は強さ 0〜1）
uniform vec3 hits[MAX_HITS];
// 当たらなくても、縁の全体をずっと光らせる強さ（追加HPの表示に使う）
uniform float steady = 0.0;
uniform vec4 rim_color : source_color = vec4(0.16, 0.55, 1.0, 1.0);
uniform vec4 core_color : source_color = vec4(0.7, 0.95, 1.0, 1.0);

void vertex() {
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 grown = (size + PAD * 2.0) / size;
	VERTEX *= grown;
	UV = (UV - 0.5) * grown + 0.5;
}

float solid_at(sampler2D tex, vec2 at, vec2 size) {
	bool inside = all(greaterThan(at, vec2(0.0))) && all(lessThan(at, size));
	return inside ? step(0.5, textureLod(tex, at / size, 0.0).a) : 0.0;
}

// まわり（radius ドット）に、中と外の違う場所があるか
float differs(sampler2D tex, vec2 cell, vec2 size, float radius, float solid) {
	float found = 0.0;
	for (int i = 0; i < 12; i++) {
		float angle = float(i) * TAU / 12.0;
		vec2 at = floor(cell + vec2(cos(angle), sin(angle)) * radius) + 0.5;
		found = max(found, abs(solid_at(tex, at, size) - solid));
	}
	return found;
}

void fragment() {
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	vec2 cell = floor(UV * size) + 0.5;
	float solid = solid_at(TEXTURE, cell, size);

	float glow = 0.0;
	float whole = 0.0;
	for (int i = 0; i < MAX_HITS; i++) {
		float power = hits[i].z;
		float distance_to_hit = distance(cell, hits[i].xy);
		glow += power * exp(-distance_to_hit / 34.0) * 1.3;
		// 当たった場所から、縁を伝って広がる波
		float wave = (1.0 - power) * 220.0;
		glow += power * smoothstep(22.0, 0.0, abs(distance_to_hit - wave));
		whole = max(whole, power);
	}
	float light = clamp(glow + whole * 0.6 + steady, 0.0, 1.6);

	// 縁に近いほど明るい。外側は船から少し離れた膜（3段目）をいちばん明るくする
	float edge = 0.0;
	float shell = 0.0;
	if (light > 0.02) {
		for (int i = 0; i < RINGS; i++) {
			if (differs(TEXTURE, cell, size, 1.5 + float(i) * 2.0, solid) > 0.5) {
				edge = solid > 0.5 ? max(0.0, 0.6 - float(i) * 0.2) : (i == 2 ? 1.0 : (i < 2 ? 0.8 : 0.72 - float(i - 2) * 0.22));
				shell = solid < 0.5 && i == 2 ? 1.0 : 0.0;
				break;
			}
		}
	}
	light = floor(light * 8.0 + 0.5) / 8.0;
	COLOR = vec4(mix(rim_color.rgb, core_color.rgb, clamp(glow * 0.6 + shell * 0.35 - 0.2, 0.0, 1.0)), edge * light);
}
