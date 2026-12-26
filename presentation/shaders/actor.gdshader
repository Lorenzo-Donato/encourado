shader_type canvas_item;
// Clarão de impacto e dissolução de baixo para cima (nascimento e cadáver).
uniform vec4 flash_color : source_color = vec4(1.0, 0.95, 0.85, 1.0);
uniform float flash : hint_range(0.0, 1.0) = 0.0;
uniform float hidden : hint_range(0.0, 1.0) = 0.0;
uniform float rows = 3.0;

void fragment() {
	vec4 c = texture(TEXTURE, UV);
	float inside = fract(UV.y * rows);
	if (inside > 1.0 - hidden) { c.a = 0.0; }
	c.rgb = mix(c.rgb, flash_color.rgb, flash);
	COLOR = c * vec4(1.0, 1.0, 1.0, COLOR.a);
}
