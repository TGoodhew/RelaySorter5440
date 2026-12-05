"""Checks that the DigiKey BOM table in docs/JIG-BOM.md §6 matches docs/digikey-bom.csv row for row.

The CSV is the source: edit it, then run with --fix to rewrite the §6 table from it.

Usage: python tools/check_digikey_bom.py [--fix]   (exit code 0 = in sync, 1 = they differ)
"""
import csv
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
DOC = ROOT / "docs" / "JIG-BOM.md"
CSV = ROOT / "docs" / "digikey-bom.csv"
SECTION = re.compile(r"^## 6\..*?(?=^## |\Z)", re.S | re.M)
TABLE = re.compile(r"(?:^\|.*\|[ \t]*\n?)+", re.M)


def section(doc: str) -> re.Match:
    m = SECTION.search(doc)
    if not m:
        sys.exit("JIG-BOM.md has no '## 6.' section")
    return m


def table_rows(doc: str) -> list[list[str]]:
    lines = [l for l in section(doc).group(0).splitlines() if l.startswith("|")]
    rows = [[c.strip() for c in l.strip().strip("|").split("|")] for l in lines]
    return [r for r in rows if not all(set(c) <= set("-: ") for c in r)]


def fix(doc: str, rows: list[list[str]]) -> str:
    """Replaces the table in §6 with one built from the CSV rows."""
    lines = ["| " + " | ".join(rows[0]) + " |", "|" + "---|" * len(rows[0])]
    lines += ["| " + " | ".join(r) + " |" for r in rows[1:]]
    sec = section(doc)
    body = sec.group(0)
    old = TABLE.search(body)
    if old is None:
        body = body.rstrip("\n") + "\n\n" + "\n".join(lines) + "\n"
    else:
        body = body[:old.start()] + "\n".join(lines) + "\n" + body[old.end():]
    return doc[:sec.start()] + body + doc[sec.end():]


def main() -> int:
    with CSV.open(newline="", encoding="utf-8") as f:
        rows = [[c.strip() for c in r] for r in csv.reader(f)]
    if "--fix" in sys.argv:
        DOC.write_text(fix(DOC.read_text(encoding="utf-8"), rows), encoding="utf-8", newline="")
    table = table_rows(DOC.read_text(encoding="utf-8"))
    if table == rows:
        print(f"In sync: {len(rows) - 1} parts.")
        return 0
    print("JIG-BOM.md §6 and digikey-bom.csv differ:")
    for i in range(max(len(table), len(rows))):
        t = table[i] if i < len(table) else None
        c = rows[i] if i < len(rows) else None
        if t != c:
            print(f"  row {i}: doc {t}\n         csv {c}")
    return 1


if __name__ == "__main__":
    sys.exit(main())
