shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled;

uniform vec4 tint_color : source_color = vec4(0.65, 0.35, 1.0, 1.0);
uniform float progress : hint_range(0.0, 1.0) = 0.2;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float ang = atan(p.y, p.x);
	// Tapered crescent blade arc sweeping around the front edge.
	float arc = smoothstep(-2.1, -0.3, ang) * smoothstep(2.1, 0.3, ang);
	float thickness = mix(0.02, 0.22, arc) * (1.0 - progress * 0.45);
	float ring_pos = mix(0.55, 0.88, progress);
	float band = smoothstep(thickness, 0.0, abs(r - ring_pos)) * arc;
	float core = smoothstep(thickness * 0.32, 0.0, abs(r - ring_pos)) * arc;
	float alpha = (band * 0.85 + core * 1.1) * (1.0 - progress * progress);
	vec3 col = mix(tint_color.rgb * 1.4, vec3(1.0, 0.98, 1.0), core * 0.85);
	ALBEDO = col;
	ALPHA = clamp(alpha, 0.0, 1.0);
}
