shader_type canvas_item;
// たくさん出る弾の明滅（SpriteFlicker と同じ見え方）。ノードを増やさず、材質を共有するだけで全部の弾が揺らぐ
uniform float speed = 22.0;
uniform float brightness_min = 0.8;
uniform float brightness_max = 1.35;
uniform float scale_jitter = 0.06;
varying flat float brightness;

void vertex() {
	// 一斉に同じ明滅をしないよう、場所で時間をずらす
	float t = TIME * speed + dot(MODEL_MATRIX[3].xy, vec2(0.011, 0.017));
	// 2つの波を重ねて不規則に見せる（0〜1）
	float wave = 0.5 + 0.5 * (0.6 * sin(t) + 0.4 * sin(t * 2.7 + 1.3));
	brightness = mix(brightness_min, brightness_max, wave);
	VERTEX *= 1.0 + scale_jitter * (wave * 2.0 - 1.0);
}

void fragment() {
	COLOR.rgb *= brightness;
}
