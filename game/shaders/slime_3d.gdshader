shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, specular_schlick_ggx;

uniform vec4 outer_color : source_color = vec4(0.08, 0.48, 0.94, 0.92);
uniform vec4 inner_color : source_color = vec4(0.32, 0.84, 1.0, 1.0);
uniform vec4 rim_color : source_color = vec4(0.68, 0.96, 1.0, 1.0);
uniform float wobble_speed = 4.0;
uniform float wobble_amp = 0.036;

void vertex() {
	float h = clamp(VERTEX.y + 0.3, 0.0, 1.0);
	float w = sin(TIME * wobble_speed + VERTEX.y * 5.0) * wobble_amp;
	VERTEX.x += w * (1.0 - h * 0.55);
	VERTEX.z -= w * (1.0 - h * 0.55);
	VERTEX.y += cos(TIME * wobble_speed * 1.2 + VERTEX.x * 3.0) * wobble_amp * 0.55;
}

void fragment() {
	float ndv = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float fresnel = pow(1.0 - ndv, 2.4);
	float spec_dot = smoothstep(0.92, 0.97, max(dot(reflect(-VIEW, NORMAL), normalize(vec3(0.4, 0.9, 0.5))), 0.0));
	vec3 col = mix(outer_color.rgb, inner_color.rgb, smoothstep(0.0, 0.95, ndv) * 0.62);
	col = mix(col, rim_color.rgb, fresnel * 0.68) + vec3(1.0) * spec_dot * 0.42;
	ALBEDO = col;
	EMISSION = inner_color.rgb * 0.16 + rim_color.rgb * fresnel * 0.52;
	ROUGHNESS = 0.06;
	METALLIC = 0.12;
	ALPHA = clamp(mix(0.86, 0.98, fresnel), 0.0, 1.0);
}
