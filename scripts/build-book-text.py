"""Build private full text editions and public preview excerpts from supplied book pages.

Usage: python scripts/build-book-text.py
Requires Pillow, RapidOCR and wordninja. Full text JSON is written to the
git-ignored API BookMedia folder; the committed TypeScript output contains
only free preview passages. OCR output is lightly cleaned and labelled.
"""

from __future__ import annotations

import json
import re
import unicodedata
from pathlib import Path

import numpy as np
import wordninja
from PIL import Image
from rapidocr_onnxruntime import RapidOCR

ROOT = Path(__file__).resolve().parents[1]
PUBLIC = ROOT / "frontend" / "public"
OUTPUT = ROOT / "frontend" / "src" / "book-text.generated.ts"
BOOK_MEDIA = ROOT / "backend" / "src" / "Tino.Api" / "BookMedia"
TAWANDA_PAGES = BOOK_MEDIA / "if-only-i-had-known" / "pages"
DEBT_PAGES = BOOK_MEDIA / "the-debt-deeper-than-an-ocean" / "pages"

ocr = RapidOCR()
wordcost = wordninja.DEFAULT_LANGUAGE_MODEL._wordcost

CUSTOM_WORDS = {
    "tawanda", "moyo", "sekuru", "mai", "mwanangu", "rudo", "gogo",
    "brave", "homestead", "victoria", "falls", "african", "zimbabwe",
    "ndevere", "shona", "mwanangu's", "tawanda's", "moyo's", "father's",
    "unanswered", "tomorrow", "reconciliation", "forgiveness", "sacrifice",
    "responsibility", "self-control", "gratitude", "kindness", "honesty",
    "fairness", "respect", "proverbs", "wisdom", "elders", "character",
    "virtues", "foundations", "lessons", "tomorrows", "nurtured",
    "mugumo", "mutambo", "mufura", "rondavel", "gogo", "tawanda", "peter",
    "brian", "maiyo", "sekuru", "rudo", "mwanangu", "gcd",
}

CORRECTIONS = [
    (r"\bawanda\b", "Tawanda"),
    (r"\bn the\b", "In the"),
    (r"\bater\b", "Later"),
    (r"\bwritter\b", "written"),
    (r"\btry to spending\b", "try to spend"),
    (r"\blearmed\b", "learned"),
    (r"\bcommtunities\b", "communities"),
    (r"\bBULT\b", "BUILT"),
    (r"\boursrespect\b", "our respect"),
    (r"\bparents'sacrifice\b", "parents' sacrifice"),
    (r"\bwherethey\b", "where they"),
    (r"\bthelove\b", "the love"),
    (r"\bhashe\b", "has he"),
    (r"\boneof\b", "one of"),
    (r"\bthatwe\b", "that we"),
    (r"\bwithgratitude\b", "with gratitude"),
    (r"\bs the days\b", "As the days"),
    (r"\bs he grew\b", "As he grew"),
    (r"\bne morning\b", "One morning"),
    (r"\bne evening\b", "One evening"),
    (r"\bne afternoon\b", "One afternoon"),
    (r"\bne day\b", "One day"),
    (r"\bhe next\b", "The next"),
    (r"\bhat afternoon\b", "That afternoon"),
    (r"\bhat evening\b", "That evening"),
    (r"\bhe village\b", "The village"),
    (r"\bwas close\b", "It was close"),
    (r"\bfter a long\b", "After a long"),
    (r"\bfter school\b", "After school"),
    (r"\bew weeks\b", "A few weeks"),
    (r"\b few days\b", "A few days"),
    (r"\bhe following\b", "The following"),
    (r"\bhat\b", "That"),
    (r"\bratitude\b", "gratitude"),
    (r"\brat it ude\b", "gratitude"),
    (r"\bcyes\b", "eyes"),
    (r"\bIt wasa\b", "It was a"),
    (r"\bhebecam\b", "he became"),
    (r"\bmugu mo\b", "mugumo"),
    (r"\bmut ambo\b", "mutambo"),
    (r"\bGogo\b", "Gogo"),
    (r"\bs Sekuru\b", "Sekuru"),
    (r"\bs Tawanda\b", "As Tawanda"),
    (r"\bfew weeks\b", "A few weeks"),
    (r"\bfew days\b", "A few days"),
    (r"\bt was\b", "It was"),
    (r"\bhebecam\w*\b", "he became"),
    (r"\band LESS\b", "and less"),
]


def clean(text: str) -> str:
    text = unicodedata.normalize("NFKC", text)
    text = text.replace("\ufeff", "").replace("\ufffd", "")
    text = text.replace("\u2018", "'").replace("\u2019", "'")
    text = text.replace("\u201c", '"').replace("\u201d", '"')
    text = re.sub(r"\s+", " ", text).strip()
    for pattern, replacement in CORRECTIONS:
        text = re.sub(pattern, replacement, text, flags=re.IGNORECASE if pattern.islower() else 0)
    words = []
    for token in text.split(" "):
        core = token.strip('.,!?;:"()[]')
        lower = core.lower()
        if (
            core
            and "'" not in core
            and "-" not in core
            and len(core) >= 5
            and lower not in wordcost
            and lower not in CUSTOM_WORDS
        ):
            parts = wordninja.split(core)
            if len(parts) > 1 and all(len(part) >= 2 or part.lower() in CUSTOM_WORDS for part in parts):
                token = token.replace(core, " ".join(parts))
        words.append(token)
    text = " ".join(words)
    text = re.sub(r"\s+([,.;:!?])", r"\1", text)
    text = re.sub(r"([,.;:!?])(?=\S)", r"\1 ", text)
    return re.sub(r"\s+", " ", text).strip()


def read_lines(path: Path, scale: int = 2) -> tuple[list[dict], int]:
    image = Image.open(path).convert("RGB")
    arr = np.array(image.resize((image.width * scale, image.height * scale)))
    result, _ = ocr(arr)
    lines = []
    for item in result or []:
        points = np.array(item[0], dtype=float)
        text = clean(str(item[1]))
        if text and not re.fullmatch(r"\d{1,3}", text):
            lines.append(
                {
                    "x": float((points[:, 0].min() + points[:, 0].max()) / 2),
                    "y": float(points[:, 1].min()),
                    "text": text,
                }
            )
    return lines, arr.shape[1]


def blocks(lines: list[dict], gap: int = 55) -> tuple[list[str], str | None]:
    lines = sorted(lines, key=lambda line: line["y"])
    paragraphs: list[str] = []
    quote: str | None = None
    paragraph: list[str] = []
    quote_lines: list[str] = []
    previous_y = None
    in_quote = False

    def flush_paragraph() -> None:
        if paragraph:
            text = " ".join(paragraph)
            if text and text[0].islower():
                text = text[0].upper() + text[1:]
            paragraphs.append(text)
            paragraph.clear()

    def flush_quote() -> None:
        nonlocal quote, quote_lines, in_quote
        if quote_lines:
            text = " ".join(quote_lines).strip()
            quote = text.strip('"')
            quote_lines = []
        in_quote = False

    for line in lines:
        text = line["text"]
        if not text or re.search(r"Chapter\s*\d", text, re.I):
            continue
        if in_quote:
            quote_lines.append(text)
            if text.count('"') % 2 == 1 or text.rstrip().endswith('"'):
                flush_quote()
            previous_y = line["y"]
            continue
        if text.startswith('"'):
            flush_paragraph()
            quote_lines = [text]
            in_quote = True
            if text.count('"') % 2 == 1 and len(text.split()) > 3:
                flush_quote()
            previous_y = line["y"]
            continue
        if previous_y is not None and line["y"] - previous_y > gap:
            flush_paragraph()
        paragraph.append(text)
        previous_y = line["y"]
    flush_paragraph()
    flush_quote()
    return paragraphs, quote


def tawanda_page(number: int) -> dict:
    lines, width = read_lines(TAWANDA_PAGES / f"page-{number:02d}.jpeg")
    body = [line for line in lines if line["y"] > 280]
    left = [line for line in body if line["x"] < width * 0.5]
    right = [line for line in body if line["x"] >= width * 0.5]
    left_paragraphs, left_quote = blocks(left)
    right_paragraphs, right_quote = blocks(right)
    headings = {
        3: "The Things We Think Can Wait", 4: "The Promise at the Bus",
        5: "Maybe Next Month", 6: "A Growing Silence", 7: "Tuã~­¢G§²ÚîÆ­yÑ½™Ñ•¸™½É•ÑÌÝ¡…ÐÑÉÕ±äµ…ÑÑ•ÉÌ°Ñ¡¥Ì‰½½¬¥¹Ù¥Ñ•Ìå½ÔÑ¼Á…ÕÍ”°É•™±•Ð°…¹É•ÑÕÉ¸Ñ¼Ñ¡”Ù…±Õ•ÌÑ¡…Ð…¹¡½ÈÕÌ€´É•ÍÁ•Ð°¡Õµ¥±¥Ñä°™…µ¥±ä°…¹±½Ù”¸ˆ°(€€€€€€€€€€€€‰5…äÑ¡¥ÌÍÑ½Éä½Á•¸å½ÕÈ¡•…ÉÐ¸5…ä¥Ð¡•…°Ý¡…ÐÝ…Ì™½É½ÑÑ•¸¸5…ä¥Ð¥¹ÍÁ¥É”å½ÔÑ¼‰•½µ”„‰±•ÍÍ¥¹œÑ¼Ñ¡½Í”Ý¡¼™¥ÉÍÐ‰±•ÍÍ•å½Ô¸ˆ°(€€€€€€€t°(€€€€€€€€‰ÅÕ½Ñ”ˆè€‰Q¡”Í•„¡…Ì¥ÑÌÍ¡½É•Ì°‰ÕÐ„Á…É•¹ÐÌÍ…É¥™¥”¡…Ì¹¼•¹‘¥¹œ¸ˆ°(€€€ô°(€€€€Èèì(€€€€€€€€‰¡•…‘¥¹œˆè€‰AÉ•™…”ˆ°(€€€€€€€€‰Á…É…É…Á¡Ìˆèl(€€€€€€€€€€€€‰ÍÑ½Éä™½È•Ù•Éä¡•…ÉÐ¸±•ÍÍ½¸™½È•Ù•Éä•¹•É…Ñ¥½¸¸ˆ°(€€€€€€€€€€€€‰%¸„Ý½É±Ñ¡…Ðµ½Ù•Ì™…ÍÑ•È•Ù•Éä‘…ä°Ñ¡¥Ì‰½½¬¥Ì…¸¥¹Ù¥Ñ…Ñ¥½¸Ñ¼Í±½Ü‘½Ý¸°Ñ¼É•µ•µ‰•È°…¹Ñ¼É•…±¥¸½ÕÈ¡•…ÉÑÌÝ¥Ñ Ý¡…ÐÑÉÕ±äµ…ÑÑ•ÉÌ¸ˆ°(€€€€€€€€€€€€‰Q¡”ÍÑ½Éä½˜Q…Ý…¹‘„¥Ìµ½É”Ñ¡…¸„Ñ…±”€´¥Ð¥Ì„Ñ¥µ•±•ÍÌÉ•µ¥¹‘•È½˜Ñ¡”Õ¹Í••¸¡…¹‘ÌÑ¡…ÐÍ¡…Á”½ÕÈ±¥Ù•Ì¸%ÐÍÁ•…­Ì½˜±½Ù”Ñ¡…Ð‘½•Ì¹½ÐÍ••¬É•Ý…É‘Ì°½˜Á…É•¹ÑÌÝ¡¼¥Ù”•Ù•ÉåÑ¡¥¹œÍ¼Ñ¡•¥È¡¥±‘É•¸…¸¡…Ù”µ½É”¸ˆ°(€€€€€€€€€€€€‰%Ð¡…±±•¹•Ì•Ù•Éä½¹”½˜ÕÌÑ¼±½½¬‰…¬Ý¥Ñ É…Ñ¥ÑÕ‘”…¹™½ÉÝ…ÉÝ¥Ñ ÁÕÉÁ½Í”¸ˆ°(€€€€€€€€€€€€‰Ù•Éä™…µ¥±ä¡…Ì„ÍÑ½Éä¸Ù•ÉäÁ…É•¹Ð¡…Ì„Í…É¥™¥”¸Ù•Éä¡¥±¡…Ì„¡½¥”¸Q¡¥Ì‰½½¬¥Ì„µ¥ÉÉ½È€´É•™±•Ñ¥¹œÑ¡”±½Ù”Ñ¡…Ð…ÉÉ¥•ÕÌ°Ñ¡”¡…¹‘ÌÑ¡…Ð‰Õ¥±Ð½ÕÈÁ…Ñ °…¹Ñ¡”Ù…±Õ•ÌÑ¡…ÐµÕÍÐ¹•Ù•È‰”™½É½ÑÑ•¸¸ˆ°(€€€€€€€€€€€€‰%Ð¥Ì¹½Ð½¹±äÑ¡”ÍÑ½Éä½˜Q…Ý…¹‘„¸%Ð¥ÌÑ¡”ÍÑ½Éä½˜µ…¹ä¸%Ð¥Ìå½ÕÈÍÑ½Éä¸%Ð¥Ì½ÕÈÍÑ½Éä¸ˆ°(€€€€€€€€€€€€‰5…äÑ¡•Í”Á…•ÌÉ•µ¥¹ÕÌÑ¡…Ð¡½¹½ÕÈ¥Ì¹½Ð„Ý½ÉÝ”ÍÁ•…¬°‰ÕÐ„±¥™”Ý”±¥Ù”¸5…äÑ¡¥ÌÍÑ½Éä¥¹ÍÁ¥É”½¹Ù•ÉÍ…Ñ¥½¹Ì¥¸¡½µ•Ì°Õ¥‘”‘•¥Í¥½¹Ì¥¸½µµÕ¹¥Ñ¥•Ì°…¹ÍÑÉ•¹Ñ¡•¸Ñ¡”‰½¹‘ÌÑ¡…Ð¡½±ÕÌÑ½•Ñ¡•È¸1•ÐÕÌÉ¥Í”…Ì„•¹•É…Ñ¥½¸Ñ¡…Ð¡½¹½ÕÉÌ¥ÑÌÉ½½ÑÌ°¡•É¥Í¡•Ì¥ÑÌÁ•½Á±”°…¹‰Õ¥±‘Ì„±•…ä½˜±½Ù”¸ˆ°(€€€€€€€t°(€€€€€€€€‰ÅÕ½Ñ”ˆè€‰!½¹½ÕÈ¥ÌÑ¡”‰É¥‘”‰•ÑÝ••¸Ñ¡”Á…ÍÐ…¹Ñ¡”™ÕÑÕÉ”¸ˆ°(€€€ô°(€€€€ÄÜèì(€€€€€€€€‰¡•…‘¥¹œˆè€‰¹½˜Ñ¡”ÍÕÁÁ±¥••‘¥Ñ¥½¸ˆ°(€€€€€€€€‰Á…É…É…Á¡Ìˆèl‰e½Ô¡…Ù”É•…¡•Ñ¡”•¹½˜Ñ¡”€ÄÜµÁ…”‰½½¬ÍÕÁÁ±¥•™½ÈÑ¡¥Ì‘•µ¼¸‰t°(€€€€€€€€‰ÅÕ½Ñ”ˆè9½¹”°(€€€ô°)ô()=1}A€ôì(€€€€‰¡•…‘¥¹œˆè€‰Q¡”]•…±Ñ Q¡…Ð½Õ±9½Ð	”…ÉÉ¥•ˆ°(€€€€‰Á…É…É…Á¡Ìˆèl(€€€€€€€€‰Q¡•É”Ý…Ì½¹”„Á•…•™Õ°Ù¥±±…”Ý¡•É”Á•½Á±”±¥Ù•Í¥µÁ±”‰ÕÐ¡…ÁÁä±¥Ù•Ì¸Q¡•ä¡…™•ÉÑ¥±”±…¹°±½Ù¥¹œ™…µ¥±¥•Ì°±½å…°™É¥•¹‘Ì°…¹„ÍÑÉ½¹œÍ•¹Í”½˜½µµÕ¹¥Ñä¸ˆ°(€€€€€€€€‰=¹”‘…ä°„ÑÉ…Ù•±•È…ÉÉ¥Ù•™É½´„‘¥ÍÑ…¹Ð±…¹¸!”ÍÁ½­”½˜µ½Õ¹Ñ…¥¹Ì™¥±±•Ý¥Ñ ½±…¹É¥Ù•ÉÌÝ¡•É”½±‘•¸¹Õ•ÑÌ±¥ÑÑ•É•‰•¹•…Ñ Ñ¡”Ý…Ñ•È¸É¥Ù•¸‰ä‘É•…µÌ½˜Ý•…±Ñ °Ñ¡”Ù¥±±…•ÉÌ±•™ÐÑ¡•¥È¡½µ•Ì…¹™¥•±‘Ì‰•¡¥¹¸ˆ°(€€€€€€€€‰Q¡•äÉ½ÍÍ•‘•Í•ÉÑÌ°±¥µ‰•µ½Õ¹Ñ…¥¹Ì…¹¡…Í•Ñ¡”ÁÉ½µ¥Í”½˜Í½µ•Ñ¡¥¹œ‰•ÑÑ•È¸	ÕÐ¥¸Ñ¡•¥ÈÁÕÉÍÕ¥Ð½˜½±°Ñ¡•ä±½ÍÐÝ¡…Ðµ…ÑÑ•É•µ½ÍÐèÑ¥µ”Ý¥Ñ ™…µ¥±ä°µ•…¹¥¹™Õ°™É¥•¹‘Í¡¥ÁÌ°Á•…”…¹½¹Ñ•¹Ñµ•¹Ð°…¹Ñ¡”©½ä½˜Í¥µÁ±”‰±•ÍÍ¥¹Ì¸ˆ°(€€€t°(€€€€‰ÅÕ½Ñ”ˆè€‰Q¡”±½Í•ÈÑ¡•ä½ÐÑ¼½±°Ñ¡”™ÕÉÑ¡•ÈÑ¡•ä‘É¥™Ñ•™É½´¡…ÁÁ¥¹•ÍÌ¸ˆ°)ô(()‘•˜ÑÌ¡Ù…±Õ”è½‰©•Ð¤€´øÍÑÈè(€€€É•ÑÕÉ¸©Í½¸¹‘ÕµÁÌ¡Ù…±Õ”°•¹ÍÕÉ•}…Í¥¤õ…±Í”¤(()‘•˜•µ¥Ñ}Á…”¡Á…”è‘¥Ð¤€´øÍÑÈè(€€€Á…É…É…Á¡Ì€ô€ˆ±q¸ˆ¹©½¥¸ ˆ€€€€€€ˆ€¬ÑÌ¡À¤™½ÈÀ¥¸Á…•l‰Á…É…É…Á¡Ì‰t¤(€€€ÅÕ½Ñ”€ô€‰¹Õ±°ˆ¥˜Á…•l‰ÅÕ½Ñ”‰t¥Ì9½¹”•±Í”ÑÌ¡Á…•l‰ÅÕ½Ñ”‰t¤(€€€É•ÑÕÉ¸€ (€€€€€€€€ˆ€€€íq¸ˆ(€€€€€€€˜ˆ€€€€€¡•…‘¥¹œèíÑÌ¡Á…•l¡•…‘¥¹œt¥ô±q¸ˆ(€€€€€€€˜ˆ€€€€€Á…É…É…Á¡Ìèmq¹íÁ…É…É…Á¡Íõq¸€€€€€t±q¸ˆ(€€€€€€€˜ˆ€€€€€ÅÕ½Ñ”èíÅÕ½Ñ•õq¸ˆ(€€€€€€€€ˆ€€€ôˆ(€€€€¤(()‘•˜µ…¥¸ ¤€´ø9½¹”è(€€€Ñ…Ý…¹‘„€ômQ]9}59U0¹•Ð¡¸¤½ÈÑ…Ý…¹‘…}Á…”¡¸¤™½È¸¥¸É…¹” Ä°€ÈÈ¥t(€€€‘•‰Ð€ôm	Q}59U0¹•Ð¡¸¤½È‘•‰Ñ}Á…”¡¸¤™½È¸¥¸É…¹” Ä°€Äà¥t(€€€½±€ôm=1}At((€€€Ñ…Ý…¹‘…}¡…ÁÑ•ÉÌ€ôl Ä°€‰	•™½É”Ñ¡”)½ÕÉ¹•äˆ°€Ä°€È¤°€ È°€‰Q¡”Q¡¥¹Ì]”Q¡¥¹¬…¸]…¥Ðˆ°€Ì°€Ü¤°€ Ì°€‰Q¡”U¹…¹ÍÝ•É•…±°ˆ°€à°€ÄÈ¤°€ Ð°€‰Q¡”)½ÕÉ¹•ä!½µ”ˆ°€ÄÌ°€Äà¤°€ Ô°€‰%˜=¹±ä$!…-¹½Ý¸ˆ°€Ää°€ÈÄ¥t(€€€‘•‰Ñ}¡…ÁÑ•ÉÌ€ôl Ä°€‰%¹ÑÉ½‘ÕÑ¥½¸ˆ°€Ä°€È¤°€ È°€‰É…Ñ¥ÑÕ‘”ˆ°€Ì°€Ô¤°€ Ì°€‰I•ÍÁ•Ðˆ°€Ø°€ä¤°€ Ð°€‰-¥¹‘¹•ÍÌˆ°€ÄÀ°€ÄÄ¤°€ Ô°€‰…¥É¹•ÍÌˆ°€ÄÈ°€ÄÈ¤°€ Ø°€‰!½¹•ÍÑäˆ°€ÄÌ°€ÄÌ¤°€ Ü°€‰I•ÍÁ½¹Í¥‰¥±¥Ñäˆ°€ÄÐ°€ÄÐ¤°€ à°€‰M•±˜µ½¹ÑÉ½°ˆ°€ÄÔ°€ÄÔ¤°€ ä°€‰1•ÍÍ½¹Ì™½È1¥™”ˆ°€ÄØ°€ÄÜ¥t(€€€ÁÉ¥Ù…Ñ•}‰½½­Ì€ôl(€€€€€€€€ ‰¥˜µ½¹±äµ¤µ¡…µ­¹½Ý¸ˆ°ì‰¥ˆè€‰Ñ…Ý…¹‘„µÍÑ½Éäˆ°€‰Ñ¥Ñ±”ˆè€‰Q¡”1…ÍÐ=É‘¥¹…Éä5½µ•¹Ðˆ°€‰Í½ÕÉ”ˆè€‰MÕÁÁ±¥•¥±±ÕÍÑÉ…Ñ•Á…•ÌìÑ¡”Ñ•áÐ•‘¥Ñ¥½¸¥Ì=Hµ…ÍÍ¥ÍÑ•…¹¥Ì¹½Ð„É•Á±…•µ•¹Ð™½ÈÑ¡”…ÉÑÝ½É¬¸ˆ°€‰¡…ÁÑ•ÉÌˆèmì‰¹Õµ‰•Èˆè¸°€‰Ñ¥Ñ±”ˆèÑ¥Ñ±”°€‰ÍÑ…ÉÐˆèÍÑ…ÉÐ°€‰•¹ˆè•¹‘ô™½È¸°Ñ¥Ñ±”°ÍÑ…ÉÐ°•¹¥¸Ñ…Ý…¹‘…}¡…ÁÑ•ÉÍt°€‰Á…•ÌˆèÑ…Ý…¹‘…ô¤°(€€€€€€€€ ‰Ñ¡”µ‘•‰Ðµ‘••Á•ÈµÑ¡…¸µ…¸µ½•…¸ˆ°ì‰¥ˆè€‰‘•‰Ðµ½•…¸ˆ°€‰Ñ¥Ñ±”ˆè€‰Q¡”•‰Ð••Á•ÈQ¡…¸…¸=•…¸ˆ°€‰Í½ÕÉ”ˆè€‰=Hµ…ÍÍ¥ÍÑ•Ñ•áÐ™É½´Ñ¡”ÍÕÁÁ±¥•€ÄÜµÁ…”A°±¥¡Ñ±ä•‘¥Ñ•™½ÈÉ•…‘…‰¥±¥Ñä¸Q¡”¥±±ÕÍÑÉ…Ñ••‘¥Ñ¥½¸É•µ…¥¹ÌÑ¡”ÁÉ¥µ…ÉäÁÉ•Í•¹Ñ…Ñ¥½¸¸ˆ°€‰¡…ÁÑ•ÉÌˆèmì‰¹Õµ‰•Èˆè¸°€‰Ñ¥Ñ±”ˆèÑ¥Ñ±”°€‰ÍÑ…ÉÐˆèÍÑ…ÉÐ°€‰•¹ˆè•¹‘ô™½È¸°Ñ¥Ñ±”°ÍÑ…ÉÐ°•¹¥¸‘•‰Ñ}¡…ÁÑ•ÉÍt°€‰Á…•Ìˆè‘•‰Ñô¤°(€€€t(€€€™½ÈÍ±Õœ°™Õ±±}‰½½¬¥¸ÁÉ¥Ù…Ñ•}‰½½­Ìè(€€€€€€€€¡	==-}5%€¼Í±Õœ€¼€‰Ñ•áÐ¹©Í½¸ˆ¤¹ÝÉ¥Ñ•}Ñ•áÐ¡©Í½¸¹‘ÕµÁÌ¡™Õ±±}‰½½¬°•¹ÍÕÉ•}…Í¥¤õ…±Í”¤°•¹½‘¥¹œô‰ÕÑ˜´àˆ¤((€€€‘•˜‰½½¬¡‰½½­}¥èÍÑÈ°Ñ¥Ñ±”èÍÑÈ°Í½ÕÉ”èÍÑÈ°¡…ÁÑ•ÉÌè±¥ÍÑmÑÕÁ±•t°Á…•Ìè±¥ÍÑm‘¥Ñt¤€´øÍÑÈè(€€€€€€€¡…ÁÑ•É}±¥¹•Ì€ô€ˆ±q¸ˆ¹©½¥¸ (€€€€€€€€€€€˜ˆ€€€íí¹Õµ‰•Èèí¹Õµ‰•Éô°Ñ¥Ñ±”èíÑÌ¡±…‰•°¥ô°ÍÑ…ÉÐèíÍÑ…ÉÑô°•¹èí•¹‘õõôˆ(€€€€€€€€€€€™½È¹Õµ‰•È°±…‰•°°ÍÑ…ÉÐ°•¹¥¸¡…ÁÑ•ÉÌ(€€€€€€€€¤(€€€€€€€Á…•}±¥¹•Ì€ô€ˆ±q¸ˆ¹©½¥¸¡•µ¥Ñ}Á…”¡Á…”¤™½ÈÁ…”¥¸Á…•Ì¤(€€€€€€€É•ÑÕÉ¸€ (€€€€€€€€€€€€ˆ€€ˆ€¬ÑÌ¡‰½½­}¥¤€¬€ˆèíq¸ˆ(€€€€€€€€€€€˜ˆ€€€¥èíÑÌ¡‰½½­}¥¥ô±q¸ˆ(€€€€€€€€€€€˜ˆ€€€Ñ¥Ñ±”èíÑÌ¡Ñ¥Ñ±”¥ô±q¸ˆ(€€€€€€€€€€€˜ˆ€€€Í½ÕÉ”èíÑÌ¡Í½ÕÉ”¥ô±q¸ˆ(€€€€€€€€€€€˜ˆ€€€¡…ÁÑ•ÉÌèmq¹í¡…ÁÑ•É}±¥¹•Íõq¸€€€t±q¸ˆ(€€€€€€€€€€€˜ˆ€€€Á…•Ìèmq¹íÁ…•}±¥¹•Íõq¸€€€uq¸ˆ(€€€€€€€€€€€€ˆ€ôˆ(€€€€€€€€¤((€€€‰½½­Ì€ô€ˆ±q¸ˆ¹©½¥¸ (€€€€€€€l(€€€€€€€€€€€‰½½¬ (€€€€€€€€€€€€€€€€‰Ñ…Ý…¹‘„µÍÑ½Éäˆ°(€€€€€€€€€€€€€€€€‰Q¡”1…ÍÐ=É‘¥¹…Éä5½µ•¹Ðˆ°(€€€€€€€€€€€€€€€€‰MÕÁÁ±¥•¥±±ÕÍÑÉ…Ñ•Á…•Ì¸A…”€È…¹Ñ¡”=Hµ…ÍÍ¥ÍÑ•Ñ•áÐÝ•É”Ñ…­•¸™É½´Ñ¡”ÍÕÁÁ±¥•‰½½¬ìÑ¡”Ñ•áÐ•‘¥Ñ¥½¸¥Ì¹½Ð„É•Á±…•µ•¹Ð™½ÈÑ¡”…ÉÑÝ½É¬¸ˆ°(€€€€€€€€€€€€€€€l Ô°€‰%˜=¹±ä$!…-¹½Ý¸ˆ°€Ä°€È¥t°(€€€€€€€€€€€€€€€Ñ…Ý…¹‘…lÄäét°(€€€€€€€€€€€€¤°(€€€€€€€€€€€‰½½¬ (€€€€€€€€€€€€€€€€‰‘•‰Ðµ½•…¸ˆ°(€€€€€€€€€€€€€€€€‰Q¡”•‰Ð••Á•ÈQ¡…¸…¸=•…¸ˆ°(€€€€€€€€€€€€€€€€‰=Hµ…ÍÍ¥ÍÑ•Ñ•áÐ™É½´Ñ¡”ÍÕÁÁ±¥•€ÄÜµÁ…”A°±¥¡Ñ±ä•‘¥Ñ•™½ÈÉ•…‘…‰¥±¥Ñä¸Q¡”¥±±ÕÍÑÉ…Ñ••‘¥Ñ¥½¸É•µ…¥¹ÌÑ¡”ÁÉ¥µ…ÉäÁÉ•Í•¹Ñ…Ñ¥½¸¸ˆ°(€€€€€€€€€€€€€€€l Ä°€‰%¹ÑÉ½‘ÕÑ¥½¸ˆ°€Ä°€È¥t°(€€€€€€€€€€€€€€€‘•‰ÑlèÉt°(€€€€€€€€€€€€¤°(€€€€€€€€€€€‰½½¬ (€€€€€€€€€€€€€€€€‰½±µ‘¥…µ½¹‘Ìˆ°(€€€€€€€€€€€€€€€€‰%¸M•…É ½˜½±°]”1½ÍÐ¥…µ½¹‘Ìˆ°(€€€€€€€€€€€€€€€€‰MÕÁÁ±¥•™¥ÉÍÐµÁ…”ÁÉ•Ù¥•Ü½¹±ä¸9¼™ÕÉÑ¡•ÈÁ…•Ì¡…Ù”‰••¸ÍÕÁÁ±¥•¸ˆ°(€€€€€€€€€€€€€€€l Ä°€‰Q¡”¥ÉÍÐA…”ˆ°€Ä°€Ä¥t°(€€€€€€€€€€€€€€€½±°(€€€€€€€€€€€€¤°(€€€€€€€t(€€€€¤(€€€½¹Ñ•¹Ð€ô€ (€€€€€€€€ˆ¼¼•¹•É…Ñ•‰äÍÉ¥ÁÑÌ½‰Õ¥±µ‰½½¬µÑ•áÐ¹Áä¸¼¹½Ð•‘¥Ð‰ä¡…¹¹q¸ˆ(€€€€€€€€‰•áÁ½ÉÐ¥¹Ñ•É™…”Q•áÑA…”ì¡•…‘¥¹œéÍÑÉ¥¹œìÁ…É…É…Á¡ÌéÍÑÉ¥¹mtìÅÕ½Ñ”éÍÑÉ¥¹ñ¹Õ±°ìõq¸ˆ(€€€€€€€€‰•áÁ½ÉÐ¥¹Ñ•É™…”Q•áÑ¡…ÁÑ•Èì¹Õµ‰•Èé¹Õµ‰•ÈìÑ¥Ñ±”éÍÑÉ¥¹œìÍÑ…ÉÐé¹Õµ‰•Èì•¹é¹Õµ‰•Èìõq¸ˆ(€€€€€€€€‰•áÁ½ÉÐ¥¹Ñ•É™…”Q•áÑ	½½¬ì¥éÍÑÉ¥¹œìÑ¥Ñ±”éÍÑÉ¥¹œìÍ½ÕÉ”éÍÑÉ¥¹œì¡…ÁÑ•ÉÌéQ•áÑ¡…ÁÑ•ÉmtìÁ…•ÌéQ•áÑA…•mtìõq¸ˆ(€€€€€€€€‰•áÁ½ÉÐ½¹ÍÐ	==-}QaQLèI•½ÉñÍÑÉ¥¹œ°Q•áÑ	½½¬ø€ôíq¸ˆ€¬‰½½­Ì€¬€‰q¹ôíq¸ˆ(€€€€€€€€‰•áÁ½ÉÐ½¹ÍÐQaQ}	==-}%L€ô=‰©•Ð¹­•åÌ¡	==-}QaQL¤íq¸ˆ(€€€€¤(€€€=UQAUP¹ÝÉ¥Ñ•}Ñ•áÐ¡½¹Ñ•¹Ð°•¹½‘¥¹œô‰ÕÑ˜´àˆ¤(€€€ÁÉ¥¹Ð¡˜‰ÝÉ½Ñ”í=UQAUP¹É•±…Ñ¥Ù•}Ñ¼¡I==P¥ôˆ¤(€€€ÁÉ¥¹Ð ‰ÁÉ¥Ù…Ñ”Ñ•áÐ•‘¥Ñ¥½¹ÌèÑ…Ý…¹‘„ˆ°±•¸¡Ñ…Ý…¹‘„¤°€‰Á…•Ìì‘•‰Ðˆ°±•¸¡‘•‰Ð¤°€‰Á…•Ìˆ¤(€€€ÁÉ¥¹Ð ‰ÁÕ‰±¥ŒÁÉ•Ù¥•ÜÁ…•ÌèÑ…Ý…¹‘„ˆ°±•¸¡Ñ…Ý…¹‘…lÄäét¤°€ˆì‘•‰Ðˆ°±•¸¡‘•‰ÑlèÉt¤°€ˆì½±ˆ°±•¸¡½±¤¤(()¥˜}}¹…µ•}|€ôô€‰}}µ…¥¹}|ˆè(€€€µ…¥¸ ¤