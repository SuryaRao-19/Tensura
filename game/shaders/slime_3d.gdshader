shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, specular_schlick_ggx;

uniform vec4 outer_color : source_color = vec4(0.10, 0.50, 0.92, 0.90);
uniform vec4 inner_color : source_color = vec4(0.28, 0.78, 0.98, 1.0);
uniform vec4 rim_color : source_color = vec4(0.55, 0.92, 1.0, 1.0);
uniform float wobble_speed = 4.2;
uniform float wobble_amp = 0.04;

void vertex() {
	float w = sin(TIME * wobble_speed + VERTEX.y * 5.0) * wobble_amp;
	VERTEX.x += w * (1.0 - clamp(VERTEX.y, 0.0, 1.0));
	VERTEX.z -= w * (1.0 - clamp(VERTEX.y, 0.0, 1.0));
	VERTEX.y += cos(TIME * wobble_speed * 1.1 + VERTEX.x * 3.0) * wobble_amp * 0.5;
}

void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float fresnel = pow(1.0 - ndv, 2.6);
	float core = smoothstep(0.0, 0.95, ndv);
	vec3 col = mix(outer_color.rgb, inner_color.rgb, core * 0.58);
	col = mix(col, rim_color.rgb, fresnel * 0.65);
	ALBEDO = col;
	EMISSION = inner_color.rgb * 0.14 + rim_color.rgb * fresnel * 0.48;
	ROUGHNESS = 0.08;
	METALLIC = 0.08;
	ALPHA = clamp(mix(0.84, 0.98, fresnel), 0.0, 1.0);
}
