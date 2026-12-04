shader_type canvas_item;
render_mode unshaded;
uniform float phase = -0.4;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
uniform float width : hint_range(0.01, 0.3) = 0.10;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
    vec4 base = texture(TEXTURE, UV);
    float warm = smoothstep(0.08, 0.46, base.r - base.b) *
                 smoothstep(0.34, 0.83, base.g);
    float distance_to_band = (UV.x + (UV.y - 0.5) * 0.32 - phase) / width;
    float band = exp(-distance_to_band * distance_to_band * 2.0);
    vec3 gilded = mix(base.rgb, vec3(1.0, 0.95, 0.76), band * warm * strength);
    COLOR = vec4(gilded, base.a) * tint;
}
