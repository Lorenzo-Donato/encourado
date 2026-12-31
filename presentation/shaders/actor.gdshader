shader_type canvas_item;
// Clarão de impacto e dissolução de baixo para cima (nascimento e cadáver).
uniform vec4 flash_color : source_color = vec4(1.0, 0.95, 0.85, 1.0);
uniform float flash : hint_range(0.0, 1.0) = 0.0;
uniform float hidden : hint_range(0.0, 1.0) = 0.0;
uniform float rows = 3.0;
// Bicho zumbificado: couro morto, esverdeado, com o que era vermelho aceso.
uniform float zombie : hint_range(0.0, 1.0) = 0.0;

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	float inside = fract(UV.y * rows);
	if (inside > 1.0 - hidden) { c.a = 0.0; }
	float grey = dot(c.rgb, vec3(0.3, 0.59, 0.11));
	vec3 dead = grey < 0.12 ? c.rgb : mix(vec3(0.18, 0.14, 0.2), vec3(0.62, 0.78, 0.5), smoothstep(0.05, 0.85, grey));
	if (c.r > 0.45 && c.r > c.g * 2.2) { dead = vec3(0.91, 0.35, 0.2); }
	c.rgb = mix(c.rgb, dead, zombie);
	c.rgb = mix(c.rgb, flash_color.rgb, flash);
	COLOR = c * vec4(1.0, 1.0, 1.0, COLOR.a);
}
