shader_type canvas_item;
render_mode unshaded;
// Troca o mundo inteiro para a paleta cordel-16 da hora. A interface fica em camadas acima e não passa por aqui.
// Perto de um lampião a cor volta para a paleta do dia, em faixas pontilhadas: a luz também é cordel.
uniform sampler2D screen : hint_screen_texture, repeat_disable, filter_nearest;
uniform sampler2D lut_from : repeat_disable, filter_nearest;
uniform sampler2D lut_to : repeat_disable, filter_nearest;
uniform float from_day = 1.0;
uniform float to_day = 1.0;
uniform float blend : hint_range(0.0, 1.0) = 1.0;
uniform vec2 origin;
uniform vec2 view_size = vec2(640.0, 360.0);
uniform vec3 lights[16]; // x, y do mundo e raio
uniform int light_count = 0;

vec3 look(sampler2D lut, vec3 c) {
	ivec3 q = ivec3(c * 255.0 + 0.5) / 8;
	return texelFetch(lut, ivec2(q.r + q.b * 32, q.g), 0).rgb;
}

float bayer(ivec2 p) {
	const int m[16] = int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
	return (float(m[(p.x & 3) + (p.y & 3) * 4]) + 0.5) / 16.0;
}

void fragment() {
	vec3 c = texture(screen, SCREEN_UV).rgb;
	vec3 a = from_day > 0.5 ? c : look(lut_from, c);
	vec3 b = to_day > 0.5 ? c : look(lut_to, c);
	vec3 graded = mix(a, b, blend);
	vec2 world = floor(origin + SCREEN_UV * view_size);
	float lit = 0.0;
	for (int i = 0; i < light_count; i++) {
		vec2 d = world - lights[i].xy;
		lit = max(lit, 1.0 - length(vec2(d.x, d.y * 1.35)) / lights[i].z);
	}
	if (lit * 2.6 > bayer(ivec2(world) + ivec2(4096))) { graded = c; }
	COLOR = vec4(graded, 1.0);
}
