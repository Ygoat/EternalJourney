void light() {
	float dither = bayer(FRAGCOORD.xy);
	float facing = clamp(dot(NORMAL, LIGHT), 0.0, 1.0) * ATTENUATION;
	float seen = (1.0 - v_fog) * (1.0 - v_glow);
	if (LIGHT_IS_DIRECTIONAL) {
		float tone = (ambient + facing * (1.0 - ambient)) * 4.4 + v_shade + dither * 0.55;
		DIFFUSE_LIGHT += ramp(v_row, tone).rgb * tint * seen;
	} else {
		// 噴射の照り返し
		float near = floor(clamp(facing, 0.0, 1.0) * 5.0 + dither + 0.5) / 5.0;
		DIFFUSE_LIGHT += LIGHT_COLOR * ramp(v_row, 3.0).rgb * near * seen;
	}
}
