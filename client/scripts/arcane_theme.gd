class_name ArcaneTheme
extends RefCounted
## Bundled, unmodified OFL faces. No host system-font dependency.
const DISPLAY = preload("res://assets/fonts/Marcellus-Regular.ttf")
const BODY = preload("res://assets/fonts/AlegreyaSans-Medium.ttf")
static var _theme: Theme


static func interface_theme() -> Theme:
	if _theme == null:
		_theme = Theme.new()
		_theme.default_font = BODY
		_theme.default_font_size = 16
	return _theme
