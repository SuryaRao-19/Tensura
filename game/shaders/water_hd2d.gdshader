shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, specular_schlick_ggx;

uniform vec4 deep_color : source_color = vec4(0.03, 0.14, 0.28, 0.88);
uniform vec4 shallow_color : source_color = vec4(0.11, 0.56, 0.72, 0.78);
uniform vec4 glow_color : source_color = vec4(0.55, 0.95, 1.0, 1.0);
uniform float wave_speed = 1.25;
uniform float caustic_scale = 5.5;

float hash21(vec2 p) {
	p = fract(p * vec2(234.34, 435.345));
	p += dot(p, p + 34.23);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = hash21(i);
	float b = hash21(i + vec2(1.0, 0.0));
	float c = hash21(i + vec2(0.0, 1.0));
	float d = hash21(i + vec2(1.0, 1.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
	float w1 = sin(VERTEX.x * 1.4 + TIME * wave_speed) * 0.035;
	float w2 = cos(VERTEX.z * 1.8 - TIME * wave_speed * 0.85) * 0.025;
	VERTEX.y += w1 + w2;
}

void fragment() {
	vec2 uv = UV * caustic_scale;
	float t = TIME * 0.42;
	float n1 = noise(uv + vec2(t, t * 0.6));
	float n2 = noise(uv * 1.7 - vec2(t * 0.8, -t * 0.5));
	float caustics = smoothstep(0.58, 0.92, abs(n1 - n2) * 2.1);

	float fresnel = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	float edge_foam = smoothstep(0.42, 0.5, max(abs(UV.x - 0.5), abs(UV.y - 0.5)));

	vec3 base = mix(deep_color.rgb, shallow_color.rgb, n1 * 0.55 + fresnel * 0.45);
	base = mix(base, glow_color.rgb, caustics * 0.48 + edge_foam * 0.35);

	ALBEDO = base;
	EMISSION = glow_color.rgb * (caustics * 0.55 + fresnel * 0.35 + edge_foam * 0.25);
	ROUGHNESS = mix(0.08, 0.22, n2);
	METALLIC = 0.25;
	ALPHA = clamp(mix(deep_color.a, 0.96, fresnel + edge_foam * 0.3), 0.0, 1.0);
	NORMAL_MAP = normalize(vec3((n1 - 0.5) * 0.35, (n2 - 0.5) * 0.35, 1.0)) * 0.5 + 0.5;
}
