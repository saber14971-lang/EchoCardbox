from __future__ import annotations

import json
import re
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
WORKSPACE = ROOT.parent
PYDEPS = WORKSPACE / ".tools" / "pydeps"
if PYDEPS.exists():
    sys.path.insert(0, str(PYDEPS))


def fail(message: str) -> None:
    print("FAIL:", message)
    raise SystemExit(1)


def require(path: Path) -> None:
    if not path.exists():
        fail(f"missing required file: {path.relative_to(ROOT)}")


def main() -> None:
    required = [
        ROOT / "Assets/Scenes/Main.unity",
        ROOT / "Assets/Scenes/Main.unity.meta",
        ROOT / "Assets/Resources/Art/hero.png",
        ROOT / "Assets/Scripts/Core/BattleState.cs",
        ROOT / "Assets/Scripts/Game/ResonanceGame.cs",
        ROOT / "Assets/Scripts/Game/RuntimeBootstrap.cs",
        ROOT / "Assets/Scripts/Presentation/DioramaBuilder.cs",
        ROOT / "Assets/Scripts/UI/ResonanceHud.cs",
        ROOT / "Packages/manifest.json",
        ROOT / "ProjectSettings/ProjectVersion.txt",
        ROOT / "ProjectSettings/EditorBuildSettings.asset",
        ROOT / "Docs/pixel_style_preview.png",
        ROOT / "Docs/enemy_lineup_preview.png",
        ROOT / "Docs/hero_hd_preview.png",
    ]
    for path in required:
        require(path)

    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    if "com.unity.modules.imgui" not in manifest.get("dependencies", {}):
        fail("Packages/manifest.json does not enable IMGUI.")

    scene_meta = (ROOT / "Assets/Scenes/Main.unity.meta").read_text(encoding="utf-8")
    build_settings = (ROOT / "ProjectSettings/EditorBuildSettings.asset").read_text(encoding="utf-8")
    match = re.search(r"guid:\s*([0-9a-f]{32})", scene_meta)
    if not match or match.group(1) not in build_settings:
        fail("Main.unity GUID is not registered in EditorBuildSettings.")

    art_files = sorted((ROOT / "Assets/Resources/Art").glob("*.png"))
    if len(art_files) < 68:
        fail(f"expected at least 68 generated pixel-art files, found {len(art_files)}")
    if not (ROOT / "Assets/Resources/Art/shadow_blob.png").exists():
        fail("missing contact-shadow sprite: shadow_blob.png")
    for extra in ("card_back", "glow_blob", "status_strength", "status_thorns", "ui_menu", "ui_deck", "cardart_ink_blade", "cardart_bell_breaker"):
        if not (ROOT / f"Assets/Resources/Art/{extra}.png").exists():
            fail(f"missing title/status/card sprite: {extra}.png")
    for region in ("archive", "garden", "forge", "belfry", "title"):
        if not (ROOT / f"Assets/Resources/Art/backdrop_{region}.png").exists():
            fail(f"missing region backdrop: backdrop_{region}.png")
    for image_path in art_files:
        with Image.open(image_path) as image:
            min_size = 24 if image_path.name.startswith(("status_", "ui_")) else 32
            if image.width < min_size or image.height < min_size:
                fail(f"asset too small: {image_path.name}")
            if image.mode != "RGBA":
                fail(f"asset is not RGBA: {image_path.name}")
    with Image.open(ROOT / "Assets/Resources/Art/hero.png") as hero:
        if hero.size != (96, 120):
            fail(f"hero HD sprite must be 96x120, found {hero.size}")

    script_files = sorted((ROOT / "Assets").rglob("*.cs"))
    if len(script_files) < 18:
        fail("runtime script set is incomplete.")

    try:
        from tree_sitter import Language, Parser
        import tree_sitter_c_sharp as csharp

        parser = Parser(Language(csharp.language()))
        for script in script_files:
            tree = parser.parse(script.read_bytes())
            if tree.root_node.has_error:
                fail(f"C# syntax error detected in {script.relative_to(ROOT)}")
    except ImportError:
        print("INFO: tree-sitter is not available; skipped parser pass.")

    database = (ROOT / "Assets/Scripts/Core/ContentDatabase.cs").read_text(encoding="utf-8")
    card_count = len(re.findall(r"\bAddCard\(", database)) - 1
    enemy_count = len(re.findall(r"\bAddEnemy\(", database)) - 1
    if card_count < 29 or enemy_count < 12:
        fail(f"content count is too small: cards={card_count}, enemies={enemy_count}")

    narrative_source = (ROOT / "Assets/Scripts/Core/NarrativeDatabase.cs").read_text(encoding="utf-8")
    achievement_source = (ROOT / "Assets/Scripts/Core/AchievementDatabase.cs").read_text(encoding="utf-8")
    page_count = len(re.findall(r"\bnew PageStoryDef\b", narrative_source))
    npc_count = len(re.findall(r"\bnew NpcEncounterDef\b", narrative_source))
    achievement_count = len(re.findall(r"\bnew AchievementDef\(", achievement_source))
    if page_count < 8 or npc_count < 8 or achievement_count < 12:
        fail(
            f"narrative or achievement content is incomplete: "
            f"pages={page_count}, npcs={npc_count}, achievements={achievement_count}"
        )

    banned = ["DoubleJump", "二段跳", "类银河", "Metroid", "wall jump", "冲刺穿墙", "钩索"]
    runtime_scripts = [script for script in script_files if "Scripts" in script.parts]
    combined = "\n".join(script.read_text(encoding="utf-8") for script in runtime_scripts)
    for word in banned:
        if word.lower() in combined.lower():
            fail(f"metroidvania-style element leaked into runtime scripts: {word}")

    print(
        "PASS: Unity project structure, scene registration, manifest, pixel assets, "
        f"{len(script_files)} C# files, {card_count} cards, {enemy_count} enemies, "
        f"{page_count} story pages, {npc_count} NPCs, {achievement_count} achievements."
    )


if __name__ == "__main__":
    main()
