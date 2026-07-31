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
    "uiBoomHeadshotVoice": {
        "english": "Voice",
        "german": "Stimme",
        "spanish": "Voz",
        "french": "Voix",
        "italian": "Voce",
        "japanese": "ボイス",
        "koreana": "음성",
        "polish": "Głos",
        "brazilian": "Voz",
        "russian": "Голос",
        "turkish": "Ses",
        "schinese": "语音",
        "tchinese": "語音",
    },
    # The selector shows its raw values (Gears does not localize allowedValues), so the
    # tooltip is where "Custom" gets explained.
    "tipBoomHeadshotVoice": {
        "english": "Which voice shouts. Custom plays your own WAV files from the BOOMHEADSHOT "
                   "folder in the 7 Days to Die user data directory - with several files in "
                   "there, one is drawn at random every time.",
        "german": "Welche Stimme ruft. Custom spielt deine eigenen WAV-Dateien aus dem Ordner "
                  "BOOMHEADSHOT im 7-Days-to-Die-Benutzerdatenverzeichnis - liegen mehrere "
                  "drin, wird jedes Mal neu ausgelost.",
        "spanish": "Qué voz grita. Custom reproduce tus propios archivos WAV desde la carpeta "
                   "BOOMHEADSHOT en el directorio de datos de usuario de 7 Days to Die; si hay "
                   "varios, se elige uno al azar cada vez.",
        "french": "Quelle voix crie. Custom joue vos propres fichiers WAV depuis le dossier "
                  "BOOMHEADSHOT du répertoire de données utilisateur de 7 Days to Die ; s'il y "
                  "en a plusieurs, un est tiré au hasard à chaque fois.",
        "italian": "Quale voce urla. Custom riproduce i tuoi file WAV dalla cartella "
                   "BOOMHEADSHOT nella directory dati utente di 7 Days to Die; se ce ne sono "
                   "più di uno, ogni volta ne viene estratto uno a caso.",
        "japanese": "どの声で叫ぶか。Custom は 7 Days to Die のユーザーデータフォルダー内の "
                    "BOOMHEADSHOT フォルダーにある自分の WAV ファイルを再生します。複数ある場合は"
                    "毎回ランダムに選ばれます。",
        "koreana": "어떤 목소리로 외칠지 선택합니다. Custom은 7 Days to Die 사용자 데이터 폴더의 "
                   "BOOMHEADSHOT 폴더에 있는 내 WAV 파일을 재생하며, 여러 개가 있으면 매번 "
                   "무작위로 하나를 고릅니다.",
        "polish": "Który głos krzyczy. Custom odtwarza twoje własne pliki WAV z folderu "
                  "BOOMHEADSHOT w katalogu danych użytkownika 7 Days to Die - jeśli jest ich "
                  "kilka, za każdym razem losowany jest jeden.",
        "brazilian": "Qual voz grita. Custom reproduz os seus próprios arquivos WAV da pasta "
                     "BOOMHEADSHOT no diretório de dados de usuário do 7 Days to Die; havendo "
                     "vários, um é sorteado a cada vez.",
        "russian": "Какой голос кричит. Custom воспроизводит ваши собственные WAV-файлы из папки "
                   "BOOMHEADSHOT в каталоге пользовательских данных 7 Days to Die; если файлов "
                   "несколько, каждый раз выбирается случайный.",
        "turkish": "Hangi sesin bağıracağı. Custom, 7 Days to Die kullanıcı verisi klasöründeki "
                   "BOOMHEADSHOT klasöründen kendi WAV dosyalarını çalar; birden fazla varsa her "
                   "seferinde rastgele biri seçilir.",
        "schinese": "由哪个声音喊出。Custom 会播放 7 Days to Die 用户数据目录下 BOOMHEADSHOT "
                    "文件夹中你自己的 WAV 文件；放多个时每次随机抽一个。",
        "tchinese": "由哪個聲音喊出。Custom 會播放 7 Days to Die 使用者資料目錄下 BOOMHEADSHOT "
                    "資料夾中你自己的 WAV 檔案；放多個時每次隨機抽一個。",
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
    # In-game popup shown when voice = Custom but the file is missing or unusable.
    # {0} is filled by the mod with the technical reason (English, includes the path).
    # Keep the placeholder: the text goes through String.Format, and a stray { or }
    # anywhere in a translation would throw instead of showing the message.
    # The line break is the two-character sequence \n, not a real newline - that is the
    # vanilla convention (1399 rows in the game's own Localization.csv use it) and the
    # CSV reader is line based, so an embedded newline would break the row.
    "msgBoomHeadshotCustomFailed": {
        "english": "BOOM HEADSHOT: your custom sound cannot be used, playing the male voice instead.\\n{0}",
        "german": "BOOM HEADSHOT: Dein eigener Sound ist nicht nutzbar, es spielt die männliche Stimme.\\n{0}",
        "spanish": "BOOM HEADSHOT: tu sonido personalizado no se puede usar; suena la voz masculina.\\n{0}",
        "french": "BOOM HEADSHOT : votre son personnalisé est inutilisable, la voix masculine est jouée.\\n{0}",
        "italian": "BOOM HEADSHOT: il tuo suono personalizzato non è utilizzabile, viene riprodotta la voce maschile.\\n{0}",
        "japanese": "BOOM HEADSHOT: カスタムサウンドを使用できないため、男性ボイスを再生します。\\n{0}",
        "koreana": "BOOM HEADSHOT: 사용자 지정 사운드를 사용할 수 없어 남성 음성을 재생합니다.\\n{0}",
        "polish": "BOOM HEADSHOT: twojego własnego dźwięku nie da się użyć, odtwarzany jest głos męski.\\n{0}",
        "brazilian": "BOOM HEADSHOT: seu som personalizado não pode ser usado; a voz masculina será tocada.\\n{0}",
        "russian": "BOOM HEADSHOT: ваш собственный звук использовать нельзя, играет мужской голос.\\n{0}",
        "turkish": "BOOM HEADSHOT: kendi sesin kullanılamıyor, erkek ses çalınıyor.\\n{0}",
        "schinese": "BOOM HEADSHOT：无法使用你的自定义音效，改为播放男声。\\n{0}",
        "tchinese": "BOOM HEADSHOT：無法使用你的自訂音效，改為播放男聲。\\n{0}",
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
