shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back;

uniform vec4 albedo_color : source_color = vec4(1.0, 1.0, 1.0, 1.0);
uniform bool use_texture = false;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap;
uniform vec4 shadow_tint : source_color = vec4(0.32, 0.30, 0.50, 1.0);
uniform vec4 rim_color : source_color = vec4(0.75, 0.68, 1.0, 1.0);
uniform float rim_amount = 0.22;
uniform float spec_size = 0.12;
uniform vec4 emission_color : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float emission_strength = 0.0;

void fragment() {
	vec3 col = albedo_color.rgb;
	if (use_texture) {
		col = texture(albedo_tex, UV).rgb * albedo_color.rgb;
	}
	ALBEDO = col;
	EMISSION = emission_color.rgb * emission_strength;
	ROUGHNESS = 0.72;
}

void light() {
	float ndl = dot(NORMAL, LIGHT);
	// Rich, non-blown-out 3-band anime cel ramp (Godot multiplies DIFFUSE_LIGHT by ALBEDO).
	float band = smoothstep(-0.08, 0.05, ndl) * 0.56 + smoothstep(0.42, 0.58, ndl) * 0.44;
	vec3 ramp = mix(shadow_tint.rgb, vec3(0.88), band);
	float atten = clamp(ATTENUATION, 0.0, 1.0);
	vec3 lc = clamp(LIGHT_COLOR, vec3(0.0), vec3(1.05));
	DIFFUSE_LIGHT = clamp(DIFFUSE_LIGHT + ramp * lc * atten * 0.58, vec3(0.0), vec3(0.95));
	vec3 h = normalize(LIGHT + VIEW);
	float spec = smoothstep(1.0 - spec_size, 1.0 - spec_size + 0.035, dot(NORMAL, h)) * band;
	float rim = smoothstep(0.70, 0.88, 1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0)) * smoothstep(0.0, 0.4, ndl);
	SPECULAR_LIGHT += (vec3(0.92) * spec * 0.10 + rim_color.rgb * rim * rim_amount) * lc * atten;
}
