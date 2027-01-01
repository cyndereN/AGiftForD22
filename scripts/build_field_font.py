"""Build the field UI's medium-weight subset from the bundled OFL font.
Run with Python 3 and fonttools 4.59.1 after adding new dialogue characters.
"""
from pathlib import Path

from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

root = Path(__file__).resolve().parents[1] / "assets" / "D22"
fonts = root / "UI" / "Fonts"
target = fonts / "Resources" / "D22Field.ttf"
font = TTFont(fonts / "NotoSansSC.ttf", recalcTimestamp=False)
sources = [root / "Story" / "story.json", *sorted((root / "Scripts" / "Runtime").glob("*.cs"))]
chars = set(range(32, 127))
for path in sources:
    chars.update(map(ord, path.read_text(encoding="utf-8-sig")))
options = subset.Options()
options.name_IDs += [13, 14]
options.layout_features = []
# Keep source glyph IDs so a rebuilt subset does not remap existing characters.
options.retain_gids = True
subsetter = subset.Subsetter(options)
subsetter.populate(unicodes=chars)
subsetter.subset(font)
instantiateVariableFont(font, {"wght": 500}, inplace=True)
for key, value in {1: "D22 Field", 2: "Regular", 3: "D22 Field Medium",
                   4: "D22 Field", 6: "D22Field-Regular"}.items():
    font["name"].setName(value, key, 3, 1, 0x409)
target.parent.mkdir(exist_ok=True)
font.save(target)
print(target, len(font.getBestCmap()), "characters")
