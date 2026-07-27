#!/usr/bin/env python3
"""Generate BOOMHEADSHOT/Config/Localization.csv.

7DTD loads a mod's localization ONLY from <mod>/Config/Localization.csv (verified in
Localization.LoadPatchDictionaries, which tests exactly that filename). The file is real
RFC-4180 CSV: an unquoted comma inside a value silently shifts every later language
column, so generate it with csv.QUOTE_MINIMAL instead of hand-editing.

All strings here are menu strings shown by Gears, which is reachable from the main menu,
so every row sets UsedInMainMenu = 'x'.

    python src/audio/gen_localization.py
"""

import csv
import pathlib

LANGUAGES = [
    "german", "spanish", "french", "italian", "japanese", "koreana",
    "polish", "brazilian", "russian", "turkish", "schinese", "tchinese",
]

HEADER = ["Key", "File", "Type", "UsedInMainMenu", "NoTranslate",
          "english", "Context / Alternate Text"] + LANGUAGES

# key -> {language: text}; "english" is mandatory, missing languages fall back to it.
ENTRIES = {
    "uiBoomHeadshotTab": {
        "english": "BOOM HEADSHOT",
        # Product name, intentionally left untranslated in every language.
        **{lang: "BOOM HEADSHOT" for lang in LANGUAGES},
    },
    "tipBoomHeadshotTab": {
        "english": "Settings for the BOOM HEADSHOT sound bite.",
        "german": "Einstellungen für den BOOM HEADSHOT Soundbite.",
        "spanish": "Ajustes del sonido BOOM HEADSHOT.",
        "french": "Réglages du son BOOM HEADSHOT.",
        "italian": "Impostazioni del suono BOOM HEADSHOT.",
        "japanese": "BOOM HEADSHOT サウンドの設定。",
        "koreana": "BOOM HEADSHOT 사운드 설정.",
        "polish": "Ustawienia dźwięku BOOM HEADSHOT.",
        "brazilian": "Configurações do som BOOM HEADSHOT.",
        "russian": "Настройки звука BOOM HEADSHOT.",
        "turkish": "BOOM HEADSHOT sesinin ayarları.",
        "schinese": "BOOM HEADSHOT 音效设置。",
        "tchinese": "BOOM HEADSHOT 音效設定。",
    },
    "uiBoomHeadshotCategory": {
        "english": "Sound",
        "german": "Sound",
        "spanish": "Sonido",
        "french": "Son",
        "italian": "Suono",
        "japanese": "サウンド",
        "koreana": "사운드",
        "polish": "Dźwięk",
        "brazilian": "Som",
        "russian": "Звук",
        "turkish": "Ses",
        "schinese": "音效",
        "tchinese": "音效",
    },
    "tipBoomHeadshotCategory": {
        "english": "When and how loud the sound bite is played.",
        "german": "Wann und wie laut der Soundbite abgespielt wird.",
        "spanish": "Cuándo y a qué volumen se reproduce el sonido.",
        "french": "Quand et à quel volume le son est joué.",
        "italian": "Quando e a che volume viene riprodotto il suono.",
        "japanese": "サウンドを再生するタイミングと音量。",
        "koreana": "사운드가 재생되는 시점과 음량.",
        "polish": "Kiedy i jak głośno odtwarzany jest dźwięk.",
        "brazilian": "Quando e em que volume o som é reproduzido.",
        "russian": "Когда и насколько громко воспроизводится звук.",
        "turkish": "Sesin ne zaman ve ne kadar yüksek çalınacağı.",
        "schinese": "音效在何时播放以及音量大小。",
        "tchinese": "音效在何時播放以及音量大小。",
    },
    "uiBoomHeadshotEnabled": {
        "english": "Enabled",
        "german": "Aktiviert",
        "spanish": "Activado",
        "french": "Activé",
        "italian": "Attivo",
        "japanese": "有効",
        "koreana": "활성화",
        "polish": "Włączone",
        "brazilian": "Ativado",
        "russian": "Включено",
        "turkish": "Etkin",
        "schinese": "启用",
        "tchinese": "啟用",
    },
    "tipBoomHeadshotEnabled": {
        "english": "Turns the sound bite on or off completely.",
        "german": "Schaltet den Soundbite komplett ein oder aus.",
        "spanish": "Activa o desactiva el sonido por completo.",
        "french": "Active ou désactive complètement le son.",
        "italian": "Attiva o disattiva completamente il suono.",
        "japanese": "サウンドを完全にオン/オフします。",
        "koreana": "사운드를 완전히 켜거나 끕니다.",
        "polish": "Całkowicie włącza lub wyłącza dźwięk.",
        "brazilian": "Liga ou desliga o som completamente.",
        "russian": "Полностью включает или выключает звук.",
        "turkish": "Sesi tamamen açar veya kapatır.",
        "schinese": "完全开启或关闭音效。",
        "tchinese": "完全開啟或關閉音效。",
    },
    "uiBoomHeadshotChance": {
        "english": "Chance (%)",
        "german": "Chance (%)",
        "spanish": "Probabilidad (%)",
        "french": "Chance (%)",
        "italian": "Probabilità (%)",
        "japanese": "確率 (%)",
        "koreana": "확률 (%)",
        "polish": "Szansa (%)",
        "brazilian": "Chance (%)",
        "russian": "Шанс (%)",
        "turkish": "Şans (%)",
        "schinese": "几率 (%)",
        "tchinese": "機率 (%)",
    },
    "tipBoomHeadshotChance": {
        "english": "Chance that a headshot kill plays the sound bite. Default 10%.",
        "german": "Wahrscheinlichkeit, dass ein Headshot-Kill den Soundbite abspielt. Standard 10%.",
        "spanish": "Probabilidad de que una muerte por disparo a la cabeza reproduzca el sonido. Por defecto 10%.",
        "french": "Chance qu'une élimination par tir à la tête déclenche le son. Par défaut 10%.",
        "italian": "Probabilità che un'uccisione con colpo alla testa riproduca il suono. Predefinito 10%.",
        "japanese": "ヘッドショットキル時にサウンドが再生される確率。既定値は10%。",
        "koreana": "헤드샷 처치 시 사운드가 재생될 확률. 기본값 10%.",
        "polish": "Szansa, że zabójstwo strzałem w głowę odtworzy dźwięk. Domyślnie 10%.",
        "brazilian": "Chance de uma morte com tiro na cabeça reproduzir o som. Padrão 10%.",
        "russian": "Шанс, что убийство выстрелом в голову воспроизведёт звук. По умолчанию 10%.",
        "turkish": "Kafa vuruşuyla öldürmede sesin çalma şansı. Varsayılan %10.",
        "schinese": "爆头击杀时播放音效的几率。默认 10%。",
        "tchinese": "爆頭擊殺時播放音效的機率。預設 10%。",
    },
    "uiBoomHeadshotVolume": {
        "english": "Volume (%)",
        "german": "Lautstärke (%)",
        "spanish": "Volumen (%)",
        "french": "Volume (%)",
        "italian": "Volume (%)",
        "japanese": "音量 (%)",
        "koreana": "음량 (%)",
        "polish": "Głośność (%)",
        "brazilian": "Volume (%)",
        "russian": "Громкость (%)",
        "turkish": "Ses seviyesi (%)",
        "schinese": "音量 (%)",
        "tchinese": "音量 (%)",
    },
    "tipBoomHeadshotVolume": {
        "english": "Volume of the sound bite. Scales on top of the game master volume.",
        "german": "Lautstärke des Soundbites. Wirkt zusätzlich zur Gesamtlautstärke des Spiels.",
        "spanish": "Volumen del sonido. Se aplica sobre el volumen general del juego.",
        "french": "Volume du son. S'applique en plus du volume général du jeu.",
        "italian": "Volume del suono. Si applica oltre al volume generale del gioco.",
        "japanese": "サウンドの音量。ゲームの全体音量にさらに掛かります。",
        "koreana": "사운드 음량. 게임 전체 음량에 추가로 적용됩니다.",
        "polish": "Głośność dźwięku. Działa dodatkowo do ogólnej głośności gry.",
        "brazilian": "Volume do som. Aplica-se sobre o volume geral do jogo.",
        "russian": "Громкость звука. Действует поверх общей громкости игры.",
        "turkish": "Sesin seviyesi. Oyunun genel ses seviyesinin üzerine uygulanır.",
        "schinese": "音效音量。在游戏总音量的基础上叠加。",
        "tchinese": "音效音量。在遊戲總音量的基礎上疊加。",
    },
}

OUT = pathlib.Path(__file__).resolve().parents[2] / "BOOMHEADSHOT" / "Config" / "Localization.csv"


def main() -> None:
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with OUT.open("w", encoding="utf-8", newline="") as fh:
        writer = csv.writer(fh, quoting=csv.QUOTE_MINIMAL, lineterminator="\n")
        writer.writerow(HEADER)
        for key, texts in ENTRIES.items():
            english = texts["english"]
            row = [key, "UI", "Menu", "x", "", english, ""]
            row += [texts.get(lang, english) for lang in LANGUAGES]
            writer.writerow(row)
    print(f"wrote {OUT} ({len(ENTRIES)} keys, {len(LANGUAGES)} languages)")


if __name__ == "__main__":
    main()
