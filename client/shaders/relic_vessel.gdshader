shader_type canvas_item;
render_mode unshaded;
// The painted bronze bezel is never dimmed. Only the gemstone's interior depletes.
uniform float fill : hint_range(0.0, 1.0) = 1.0;
uniform bool is_mana = false;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
	vec4 tex = texture(TEXTURE, UV);
	float top = is_mana ? 0.224 : 0.239;
	float bottom = is_mana ? 0.785 : 0.784;
	float height = clamp((UV.y - top) / (bottom - top), 0.0, 1.0);
	// Gem-local alpha mask. Faceted shapes match the source painting and also
	// protect the engraved bronze from the fill boundary.
	float half_width;
	if (is_mana) {
		half_width = 0.25 * (1.0 - abs(height * 2.0 - 1.0));
	} else {
		half_width = min(0.237, min(height / 0.27, (1.0 - height) / 0.23) * 0.237);
	}
	float gem = (1.0 - smoothstep(half_width - 0.015, half_width + 0.008, abs(UV.x - 0.51)))
		* smoothstep(top - 0.003, top + 0.015, UV.y) * (1.0 - smoothstep(bottom - 0.015, bottom + 0.004, UV.y));
	float boundary = 1.0 - clamp(fill, 0.0, 1.0);
	float empty = (1.0 - smoothstep(boundary - 0.012, boundary + 0.012, height)) * gem;
	if (fill > 0.998) { empty = 0.0; }
	vec3 depleted = mix(tex.rgb * 0.21, vec3(dot(tex.rgb, vec3(0.3, 0.59, 0.11))) * 0.14, 0.55);
	vec3 c = mix(tex.rgb, depleted, empty);
	float line = (1.0 - smoothstep(0.0, 0.014, abs(height - boundary))) * gem;
	if (fill > 0.02 && fill < 0.98) {
		c += (is_mana ? vec3(0.25, 0.69, 0.94) : vec3(0.91, 0.19, 0.13)) * line * 0.25;
	}
	COLOR = vec4(c, tex.a) * tint;
}
