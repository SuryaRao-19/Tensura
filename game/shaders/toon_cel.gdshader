shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

uniform vec4 albedo_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform vec4 shadow_tint : source_color = vec4(0.36, 0.34, 0.56, 1.0);
uniform vec4 rim_color : source_color = vec4(0.68, 0.58, 1.0, 1.0);
uniform float rim_amount = 0.24;
uniform float spec_size = 0.12;
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_strength = 0.0;

void fragment() {
	ALBEDO = albedo_color.rgb;
	EMISSION = emission_color.rgb * emission_strength;
	ROUGHNESS = 0.72;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	// Crisp 3-band anime cel shading (Godot multiplies DIFFUSE_LIGHT by ALBEDO automatically).
	float band = smoothstep(-0.08, 0.04, ndl) * 0.55 + smoothstep(0.45, 0.58, ndl) * 0.45;
	vec3 ramp = mix(shadow_tint.rgb, vec3(0.92), band);
	float atten = clamp(ATTENUATION, 0.0, 1.0);
	vec3 lc = clamp(LIGHT_COLOR, vec3(0.0), vec3(1.2));
	DIFFUSE_LIGHT += ramp * lc * atten * 0.68;
	vec3 h = normalize(LIGHT + VIEW);
	float spec = smoothstep(1.0 - spec_size, 1.0 - spec_size + 0.03, dot(NORMAL, h)) * band;
	float rim = smoothstep(0.68, 0.84, 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0)) * smoothstep(0.0, 0.4, ndl);
	SPECULAR_LIGHT += (vec3(0.95) * spec * 0.12 + rim_color.rgb * rim * rim_amount) * lc * atten;
}
