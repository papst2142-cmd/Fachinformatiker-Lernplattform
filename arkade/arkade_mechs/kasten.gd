# Kasten: Tafel, die sich nicht selbst zeichnet (ARK-107). Knoepfe und Tafeln tragen ihn wie eine StyleBox; der Maler ihrer
# Ebene (maler.gd) zeichnet alle Kaesten zusammen in einem Netz. Eine StyleBoxFlat dagegen kostet je Tafel einen Zeichenaufruf.
extends StyleBox
var echt: StyleBoxFlat      # wie die Tafel aussieht
func _init(s: StyleBoxFlat = null) -> void:
	echt = s if s != null else StyleBoxFlat.new()
	for i in 4: set_content_margin(i, echt.get_content_margin(i))
func _draw(_ci: RID, _r: Rect2) -> void: pass
