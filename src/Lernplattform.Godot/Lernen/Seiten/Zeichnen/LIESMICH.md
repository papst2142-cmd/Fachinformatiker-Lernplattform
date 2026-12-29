# Zeichnen (U3, GU 73: gezeichnete Anlagen des echten Formats, noch nicht eingehaengt)

- `Zeichnen.cs`: Nachbau der Avalonia-Zeichentypen (Point, Size, Rect, Brushes, SolidColorBrush, Pen, DashStyle, StreamGeometry mit ArcTo, FormattedText ueber Godots TextParagraph, DrawingContext auf einem CanvasItem), damit die gezeichneten Bilder der App fast wortgleich uebernommen werden koennen. Was ein Bild braucht und hier fehlt, kommt hierher (gleiche Avalonia-Namen), nicht in die Bilder.
- `EchtBild.cs`: Godot-Grundklasse EchtBild (Planen, Breiten, Render wie die App), Bildkasten (wischbar, "→ wischen"), Fabrik EchtBilder (Anlage, Diagramm, Struktogramm, MitText).
- Kopien der App (Views/, je App-Datei eine Datei, gleiche Namen, Rechnung unveraendert; nur `internal sealed partial`, Godot nur ueber den Alias `GD`):
  - `EchtBilder.cs`: NetzplanBild, MonitorBild, DiagrammBild.
  - `StruktogrammBild.cs`: StruktogrammBild.
  - `EchtBilder2026.cs`: TabelleBild, SequenzBild, AchsenBild, ProjektnetzBild, SkizzenFlaeche (Maus und Finger ueber GuiInput), Fabrik EchtBilder2026, SinnbildListe (Godot-Container statt Panel).
- `EchtAnlagenBlatt.cs`: Blaetter der neuen Anlagen als Godot-Controls nachgebaut (EchtAnlagenBlatt, ZeilenKasten, CodeBlatt, CsvTabelle, AnlageGross).
- Alle Fabriken nehmen die Farbwelt (`Palette`) als ersten Wert. Eingehaengt in EchtFormatTeil wird in einem eigenen Schritt.
