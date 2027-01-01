shader_type canvas_item;
// 敵の機体に、被弾の穴と亀裂を刻む。機体と同じドットに揃え、機体の形からはみ出さない
// 絵の作り方は tools/art/fx.py の hull_damage()
uniform sampler2D damage_sheet : filter_nearest;
uniform vec4 gash_color : source_color = vec4(0.06, 0.04, 0.07, 1.0);
uniform vec4 heat_low : source_color = vec4(0.55, 0.12, 0.08, 1.0);
uniform vec4 heat_mid : source_color = vec4(1.0, 0.46, 0.12, 1.0);
uniform vec4 heat_high : source_color = vec4(1.0, 0.85, 0.45, 1.0);
// 1 なら大破寸前（穴が増え、裂け目の奥が燃える）
uniform float critical = 0.0;
// 傷の向き（1 か -1）。同じ敵が並んでも、傷が同じに見えないようにする
uniform vec2 flip = vec2(1.0, 1.0);
varying vec4 tint;

void vertex() {
	tint = COLOR;
}

void fragment() {
	vec2 size = 1.0 / TEXTURE_PIXEL_SIZE;
	float longest = max(size.x, size.y);
	// 機体の大きさに合う絵の、1辺のドット数と置き場所
	float cell = longest <= 28.0 ? 24.0 : longest <= 56.0 ? 48.0 : 96.0;
	vec2 origin = longest <= 28.0 ? vec2(48.0, 96.0) : longest <= 56.0 ? vec2(0.0, 96.0) : vec2(0.0);
	vec2 dot_at = floor((floor(UV * size) + 0.5 - floor(size * 0.5)) * flip) + cell * 0.5;
	if (all(greaterThanEqual(dot_at, vec2(0.0))) && all(lessThan(dot_at, vec2(cell)))) {
		vec3 mark = texelFetch(damage_sheet, ivec2(origin + dot_at), 0).rgb;
		if (mark.r > 0.0 && mark.g <= critical) {
			vec3 hull = COLOR.rgb;
			if (mark.r < 0.5) {
				hull *= 0.5;
			} else if (mark.r < 0.9) {
				hull = hull * 1.2 + 0.06 * tint.rgb;
			} else {
				// 奥の火は、ゆっくり段階的に揺らぐ
				float heat = mark.b * critical * (0.92 + 0.12 * sin(floor(TIME * 8.0) * 1.9 + dot(dot_at, vec2(0.7, 1.3))));
				vec3 inside = heat < 0.28 ? gash_color.rgb : heat < 0.52 ? heat_low.rgb : heat < 0.84 ? heat_mid.rgb : heat_high.rgb;
				hull = inside * tint.rgb;
			}
			COLOR.rgb = hull;
		}
	}
}
