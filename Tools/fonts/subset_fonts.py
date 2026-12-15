"""Subset Noto fonts to localization characters and keep full fonts for language packs."""

from __future__ import annotations

import json
import shutil
from pathlib import Path

from fontTools.subset import Options, Subsetter
from fontTools.ttLib import TTFont

ROOT = Path(__file__).resolve().parents[2]
LOCALE_DIR = ROOT / "Assets" / "_Project" / "Resources" / "Localization"
NOTO_DIR = ROOT / "Assets" / "_Project" / "Resources" / "fonts" / "Noto"
SOURCE_DIR = ROOT / "Assets" / "_Project" / "FontSources" / "Noto"
CHARSET_DIR = ROOT / "Assets" / "_Project" / "Editor" / "FontCharsets"

LATIN_CYRILLIC = (
    "".join(chr(code) for code in range(0x20, 0x7F))
    + "".join(chr(code) for code in range(0xA0, 0x100))
    + "".join(chr(code) for code in range(0x100, 0x180))
    + "".join(chr(code) for code in range(0x400, 0x500))
)
PUNCTUATION = "–—‘’“”„…•·×÷€£¥₩₽№©®™°±≈≤≥★☆✓✔✕✖←→↑↓"

FONTS = {
    "ja": ["NotoSansJP-Regular.ttf", "NotoSansJP-Bold.ttf"],
    "ko": ["NotoSansKR-Regular.ttf", "NotoSansKR-Bold.ttf"],
    "zh-cn": ["NotoSansSC-Regular.ttf", "NotoSansSC-Bold.ttf"],
    "ar": ["NotoSansArabic-Regular.ttf", "NotoSansArabic-Bold.ttf"],
    "hi": ["NotoSansDevanagari-Regular.ttf", "NotoSansDevanagari-Bold.ttf"],
}

# Language picker shows every native name while the UI is still in another language.
PICKER_NATIVE_NAMES = "РусскийEnglishEspañolPortuguês (Brasil)Bahasa IndonesiaDeutschFrançaisTürkçe日本語한국어العربية简体中文हिन्दी"


def collect_strings(node, sink: set[str]) -> None:
    if isinstance(node, dict):
        for value in node.values():
            collect_strings(value, sink)
        return
    if isinstance(node, list):
        for value in node:
            collect_strings(value, sink)
        return
    if isinstance(node, str):
        sink.update(node)


def locale_chars(code: str) -> set[str]:
    path = LOCALE_DIR / f"{code}.json"
    data = json.loads(path.read_text(encoding="utf-8"))
    chars: set[str] = set()
    collect_strings(data, chars)
    return chars


def all_locale_chars() -> set[str]:
    chars: set[str] = set()
    for path in sorted(LOCALE_DIR.glob("*.json")):
        data = json.loads(path.read_text(encoding="utf-8"))
        collect_strings(data, chars)
    return chars


def write_charset(name: str, chars: set[str]) -> str:
    ordered = "".join(sorted(chars, key=ord))
    CHARSET_DIR.mkdir(parents=True, exist_ok=True)
    (CHARSET_DIR / f"{name}.txt").write_text(ordered, encoding="utf-8")
    return ordered


def subset_font(source: Path, destination: Path, text: str) -> None:
    font = TTFont(str(source))
    options = Options()
    options.layout_features = ["*"]
    options.glyph_names = True
    options.symbol_cmap = True
    options.legacy_cmap = True
    options.notdef_glyph = True
    options.notdef_outline = True
    options.recommended_glyphs = True
    options.name_IDs = ["*"]
    options.name_legacy = True
    options.name_languages = ["*"]
    subsetter = Subsetter(options=options)
    subsetter.populate(text=text)
    subsetter.subset(font)
    destination.parent.mkdir(parents=True, exist_ok=True)
    font.save(str(destination))
    font.close()


def main() -> None:
    SOURCE_DIR.mkdir(parents=True, exist_ok=True)
    nickname = set(LATIN_CYRILLIC) | set("0123456789")
    ui_chars = all_locale_chars() | set(LATIN_CYRILLIC) | set(PUNCTUATION)
    write_charset("nunito", ui_chars)

    for locale, files in FONTS.items():
        chars = locale_chars(locale) | nickname | set(PUNCTUATION) | set("".join(chr(c) for c in range(0x20, 0x7F))) | set(PICKER_NATIVE_NAMES)
        text = write_charset(locale, chars)
        for file_name in files:
            source = SOURCE_DIR / file_name
            current = NOTO_DIR / file_name
            if not source.exists():
                if not current.exists():
                    raise SystemExit(f"Missing font {file_name}")
                shutil.copy2(current, source)
            subset_font(source, current, text)
            print(f"{file_name}: {source.stat().st_size} -> {current.stat().st_size} bytes, chars={len(text)}")

    print(f"nunito chars={len(ui_chars)}")


if __name__ == "__main__":
    main()
