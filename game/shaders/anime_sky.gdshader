shader_type sky;

uniform vec3 zenith_color : source_color = vec3(0.16, 0.24, 0.56);
uniform vec3 mid_color : source_color = vec3(0.56, 0.36, 0.62);
uniform vec3 horizon_color : source_color = vec3(1.0, 0.66, 0.42);
uniform vec3 ground_color : source_color = vec3(0.12, 0.14, 0.22);
uniform vec3 sun_dir = vec3(-0.45, 0.24, -0.86);
uniform vec3 sun_color : source_color = vec3(1.0, 0.90, 0.68);
uniform vec3 cloud_lit : source_color = vec3(1.0, 0.92, 0.80);
uniform vec3 cloud_shadow : source_color = vec3(0.46, 0.34, 0.58);
uniform float cloud_amount = 0.52;
uniform float star_amount = 0.35;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
		mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
		u.y
	);
}

float fbm(vec2 p) {
	float v = 0.0;
	float a = 0.5;
	for (int i = 0; i < 4; i++) {
		v += a * noise(p);
		p = p * 2.06 + vec2(17.1, 31.7);
		a *= 0.5;
	}
	return v;
}

void sky() {
	vec3 dir = normalize(EYEDIR);
	float y = dir.y;
	vec3 col;
	if (y >= 0.0) {
		float h = clamp(pow(y, 0.55), 0.0, 1.0);
		col = mix(horizon_color, mid_color, smoothstep(0.0, 0.42, h));
		col = mix(col, zenith_color, smoothstep(0.32, 0.95, h));
	} else {
		col = mix(horizon_color * 0.72, ground_color, clamp(-y * 3.0, 0.0, 1.0));
	}

	// Twinkling high-altitude stars.
	if (y > 0.06 && star_amount > 0.01) {
		vec2 suv = dir.xz / (y + 0.35) * 38.0;
		float st = hash21(floor(suv));
		float spark = smoothstep(0.986, 0.998, st) * (0.65 + 0.35 * sin(TIME * 2.4 + st * 90.0));
		col += vec3(0.92, 0.95, 1.0) * spark * star_amount * smoothstep(0.08, 0.45, y);
	}

	// Glowing sun/moon disc & soft anime atmospheric halo.
	float sdot = max(dot(dir, normalize(sun_dir)), 0.0);
	float halo = pow(sdot, 10.0) * 0.42 + pow(sdot, 96.0) * 0.65;
	float disc = smoothstep(0.9984, 0.9992, sdot);
	col += sun_color * (halo + disc * 2.2) * smoothstep(-0.08, 0.06, y);

	// Painterly drifting anime cumulus clouds.
	if (y > 0.02 && cloud_amount > 0.01) {
		vec2 cuv = dir.xz / (y + 0.22) * 1.15 + vec2(TIME * 0.014, TIME * 0.006);
		float n = fbm(cuv);
		float c = smoothstep(1.0 - cloud_amount, 1.0 - cloud_amount + 0.22, n);
		float rim = smoothstep(1.0 - cloud_amount - 0.04, 1.0 - cloud_amount + 0.14, fbm(cuv + normalize(sun_dir).xz * 0.12));
		vec3 cc = mix(cloud_shadow, cloud_lit, clamp(rim * 0.85 + pow(sdot, 3.0) * 0.55, 0.0, 1.0));
		float fade = smoothstep(0.02, 0.18, y) * (1.0 - smoothstep(0.82, 1.0, y) * 0.4);
		col = mix(col, cc, c * 0.82 * fade);
	}

	COLOR = col;
}
