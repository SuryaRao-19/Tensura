shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled;

uniform vec4 core_color : source_color = vec4(0.55, 0.36, 0.96, 1.0);
uniform vec4 rim_color : source_color = vec4(0.42, 0.95, 1.0, 1.0);
uniform float speed = 2.0;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float angle = atan(p.y, p.x);

	float outer_ring = smoothstep(0.055, 0.0, abs(r - 0.84));
	float inner_ring = smoothstep(0.04, 0.0, abs(r - 0.56));
	float runes = smoothstep(0.2, 0.85, sin(angle * 8.0 + TIME * speed)) * smoothstep(0.09, 0.0, abs(r - 0.70));
	float pulse = 0.65 + 0.35 * sin(TIME * 3.0);
	float core_glow = smoothstep(0.95, 0.0, r) * 0.22;

	float mask = (outer_ring + inner_ring * 0.7 + runes * 0.9 + core_glow) * pulse * step(r, 1.0);
	vec3 col = mix(core_color.rgb, rim_color.rgb, smoothstep(0.3, 0.9, r));
	ALBEDO = col * 1.45;
	ALPHA = clamp(mask, 0.0, 1.0);
}
