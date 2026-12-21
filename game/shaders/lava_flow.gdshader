shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, unshaded;

uniform vec4 crust_color : source_color = vec4(0.16, 0.04, 0.04, 1.0);
uniform vec4 lava_color : source_color = vec4(1.0, 0.28, 0.04, 1.0);
uniform vec4 hot_color : source_color = vec4(1.0, 0.84, 0.24, 1.0);
uniform float flow_speed = 0.22;

float hash21(vec2 p) {
	p = fract(p * vec2(127.1, 311.7));
	p += dot(p, p + 34.5);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash21(i), hash21(i + vec2(1, 0)), u.x),
	           mix(hash21(i + vec2(0, 1)), hash21(i + vec2(1, 1)), u.x), u.y);
}

void fragment() {
	vec2 uv = UV * 7.5 + vec2(TIME * flow_speed * 0.45, TIME * flow_speed * 0.18);
	float n = noise(uv) * 0.6 + noise(uv * 2.1 - vec2(TIME * 0.2, 0.0)) * 0.4;
	float crack = smoothstep(0.32, 0.62, n);
	float hot = smoothstep(0.62, 0.86, n);
	vec3 col = mix(crust_color.rgb, lava_color.rgb, crack);
	col = mix(col, hot_color.rgb, hot);
	ALBEDO = col;
	EMISSION = col * (1.2 + hot * 1.1);
}
