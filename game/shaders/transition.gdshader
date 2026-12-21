shader_type canvas_item;

uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform int style : hint_range(0, 2) = 0;
uniform vec4 bg_color : source_color = vec4(0.043, 0.051, 0.063, 1.0);
uniform vec4 edge_color : source_color = vec4(0.545, 0.361, 0.965, 1.0);

void fragment() {
	vec2 uv = UV;
	float mask = 0.0;
	float edge = 0.0;
	if (style == 0) {
		// Diagonal JRPG blade wipe with violet energy edge.
		float d = (uv.x * 0.75 + uv.y * 0.25);
		float thresh = progress * 1.25 - 0.12;
		mask = 1.0 - smoothstep(thresh - 0.02, thresh, d);
		edge = smoothstep(0.035, 0.0, abs(d - thresh)) * step(0.005, progress) * step(progress, 0.995);
	} else if (style == 1) {
		// Centered obsidian iris close.
		vec2 p = (uv - 0.5) * vec2(1.777, 1.0);
		float r = length(p);
		float radius = (1.0 - progress) * 1.15;
		mask = smoothstep(radius - 0.025, radius + 0.015, r);
		edge = smoothstep(0.04, 0.0, abs(r - radius)) * step(0.005, progress) * step(progress, 0.995);
	} else {
		// Diamond crystal grid dissolve.
		vec2 cell = fract(uv * vec2(16.0, 9.0)) - 0.5;
		float d = abs(cell.x) + abs(cell.y);
		float wave = d + uv.x * 0.45 + uv.y * 0.2;
		float thresh = progress * 1.75;
		mask = step(wave, thresh);
		edge = smoothstep(0.08, 0.0, abs(wave - thresh)) * step(0.005, progress) * step(progress, 0.995);
	}
	vec3 col = mix(bg_color.rgb, edge_color.rgb * 1.6, edge);
	COLOR = vec4(col, clamp(mask + edge * 0.9, 0.0, 1.0));
}
