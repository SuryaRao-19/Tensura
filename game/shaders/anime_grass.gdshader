shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;

uniform vec4 base_color : source_color = vec4(0.10, 0.34, 0.15, 1.0);
uniform vec4 tip_color : source_color = vec4(0.42, 0.76, 0.24, 1.0);
uniform float wind_speed = 2.0;
uniform float wind_strength = 0.20;

void vertex() {
	float h = clamp(1.0 - UV.y, 0.0, 1.0);
	vec3 wp = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float sway = sin(TIME * wind_speed + wp.x * 0.65 + wp.z * 0.45) * wind_strength * (h * h);
	VERTEX.x += sway;
	VERTEX.z += sway * 0.55;
}

void fragment() {
	float h = clamp(1.0 - UV.y, 0.0, 1.0);
	float x = UV.x;
	// Paint 3 delicate curved tapered anime grass blades (discard empty alpha!).
	float b1 = abs(x - (0.24 - h * 0.10)) - (1.0 - h) * 0.085;
	float b2 = abs(x - (0.50 + h * h * 0.06)) - (1.0 - h) * 0.095;
	float b3 = abs(x - (0.76 + h * 0.10)) - (1.0 - h) * 0.080;
	if (min(b1, min(b2, b3)) > 0.0 || h > 0.98) {
		discard;
	}
	ALBEDO = mix(base_color.rgb, tip_color.rgb, smoothstep(0.05, 0.92, h));
	ROUGHNESS = 0.76;
	SPECULAR = 0.10;
}
