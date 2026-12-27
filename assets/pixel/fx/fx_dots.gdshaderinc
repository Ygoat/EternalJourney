// 表示の倍率に関係なく、絵を 2px のドットに揃える（粒子・スプライト共通）
uniform float dot_px = 2.0;
uniform float alpha_steps = 5.0;
uniform float tone_steps = 0.0;
varying flat vec2 dots;
varying vec4 tint;

void vertex() {
	vec2 shown = vec2(length(MODEL_MATRIX[0].xy), length(MODEL_MATRIX[1].xy)) / TEXTURE_PIXEL_SIZE;
	dots = max(round(shown / dot_px), vec2(1.0));
	tint = COLOR;
}

void fragment() {
	vec2 uv = (floor(UV * dots) + 0.5) / dots;
	vec4 c = textureLod(TEXTURE, uv, 0.0);
	c.a = round(c.a * alpha_steps) / alpha_steps;
	if (tone_steps > 0.0) {
		c.rgb = round(c.rgb * tone_steps) / tone_steps;
	}
	COLOR = c * tint;
}
