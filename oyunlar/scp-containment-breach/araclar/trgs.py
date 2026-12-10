import re
from pathlib import Path

SRC = Path(r'C:\Program Files (x86)\Steam\steamapps\common\SCP Containment Breach Multiplayer\workshop\languages\sources\ES.gs')
OUT = Path(r'C:\Users\yakup\AppData\Local\Temp\opencode\tr.gs')

raw = SRC.read_bytes()
text = raw.decode('latin-1')

TR = {
    "Media:": "Medya:",
    "LAUNCH": "BAŞLAT",
    "EXIT": "ÇIKIŞ",
    "Current Resolution: ": "Geçerli Çözünürlük: ",
    "Resolution:": "Çözünürlük:",
    "Fullscreen": "Tam ekran",
    "Borderless": "Kenarsız pencere",
    "windowed mode": "pencereli mod",
    "16 Bit": "16 Bit",
    "Use launcher": "Başlatıcıyı kullan",
    "LOADING": "YÜKLENİYOR",
    "Load": "Yükle",
    "Delete": "Sil",
    "BACK": "GERİ",
    "MULTIPLAYER": "ÇOK OYUNCULU",
    "NEW GAME": "YENİ OYUN",
    "LOAD GAME": "OYUN YÜKLE",
    "OPTIONS": "SEÇENEKLER",
    "QUIT": "ÇIKIŞ",
    "Quit": "Çık",
    "PRESS ANY KEY TO CONTINUE": "DEVAM ETMEK İÇİN BİR TUŞA BASIN",
    "Move Backward": "Geri git",
    "Back": "Geri",
    "Page": "Sayfa",
    "OFFICIAL": "RESMİ",
    "HISTORY": "GEÇMİŞ",
    "FAVORITES": "FAVORİLER",
    "LOCAL": "YEREL",
    "Servers": "Sunucular",
    "Players": "Oyuncular",
    "Map seed:": "Harita tohumu:",
    "Ping": "Ping",
    "JOIN SERVER": "SUNUCUYA KATIL",
    "REFRESH SERVER": "SUNUCULARI YENİLE",
    "DIRECT CONNECT": "DOĞRUDAN BAĞLAN",
    "SETTINGS": "AYARLAR",
    "CREATE LOBBY": "LOBİ OLUŞTUR",
    "DELETE SERVER": "SUNUCU SİL",
    "ADD SERVER": "SUNUCU EKLE",
    "Name:": "Ad:",
    "Name change not available": "Ad değiştirme kullanılamıyor",
    "Enable intro sequence:": "Giriş sahnesini aç:",
    "Difficulty:": "Zorluk:",
    "Safe": "Safe",
    "Euclid": "Euclid",
    "Keter": "Keter",
    "Custom": "Özel",
    "RESTART VOICE": "SESİ YENİDEN BAŞLAT",
    "START GAME": "OYUNU BAŞLAT",
    "SERVER IS RESTARTING": "SUNUCU YENİDEN BAŞLIYOR",
    "START": "BAŞLAT",
    "See players HUD": "Oyuncuları HUD'da göster",
    "See players HP Bar": "Oyuncu can barlarını göster",
    "Download speed (bytes/ms)": "İndirme hızı (bayt/ms)",
    "Voice chat": "Sesli sohbet",
    "Players volume:": "Oyuncu sesi:",
    "Reload server list": "Sunucu listesini yenile",
    "VOICE": "SES",
    "Current input": "Geçerli giriş",
    "Connect": "Bağlan",
    "Close": "Kapat",
    "Open": "Aç",
    "Version": "Sürüm",
    "Web URL": "Web adresi",
    "No Cheat": "Hile yok",
    "Max players": "Maks. oyuncu",
    "Jump mode": "Zıplama modu",
    "Gravity": "Yerçekimi",
    "Keep inventory": "Envanteri koru",
    "CREATE": "OLUŞTUR",
    "Refresh": "Yenile",
    "Server:": "Sunucu:",
    "DISCONNECT": "BAĞLANTIYI KES",
    "Not Ready": "Hazır değil",
    "READY": "HAZIR",
    "Ready": "Hazır",
    "Nickname": "Takma ad",
    "CHECK MICROPHONE": "MİKROFONU TEST ET",
    "Resume": "Devam et",
    "Achievements": "Başarımlar",
    "Options": "Seçenekler",
    "Suicide": "İntihar et",
    "PAUSED": "DURAKLATILDI",
    "Player volume:": "Oyuncu sesi:",
    "Friends can join": "Arkadaşlar katılabilir",
    "Private room": "Özel oda",
    "RECEIVING DATA": "VERİ ALINIYOR",
    "ACHIEVEMENTS": "BAŞARIMLAR",
    "QUIT?": "ÇIKILSIN MI?",
    "YOU DIED": "ÖLDÜNÜZ",
    "GRAPHICS": "GRAFİK",
    "Enable bump mapping:": "Bump mapping aç:",
    "VSync:": "Dikey eşitleme:",
    "Anti-aliasing:": "Kenar yumuşatma:",
    "Enable room lights:": "Oda ışıkları aç:",
    "Screen gamma": "Ekran gaması",
    "Particle amount:": "Parçacık miktarı:",
    "Texture LOD Bias:": "Doku LOD sapması:",
    "Cameras quality:": "Kamera kalitesi:",
    "Disable gamma update:": "Gama güncellemesini kapat:",
    "Save textures in the VRAM": "Dokuları VRAM'de tut",
    "Cameras update interval:": "Kamera güncelleme aralığı:",
    "AUDIO": "SES",
    "Music volume:": "Müzik sesi:",
    "Sound volume:": "Efekt sesi:",
    "Sound auto-release:": "Sesi otomatik bırak:",
    "Enable user tracks:": "Kullanıcı parçalarını aç:",
    "User track mode": "Kullanıcı parça modu",
    "Scan for User Tracks": "Parçaları tara",
    "CONTROLS": "KONTROLLER",
    "Mouse sensitivity:": "Fare hassasiyeti:",
    "Invert mouse Y-axis:": "Fare Y eksenini ters çevir:",
    "Mouse smoothing:": "Fare yumuşatma:",
    "Control configuration": "Kontrol ayarları",
    "Move Forward": "İleri git",
    "Strafe Left": "Sola yan git",
    "Strafe Right": "Sağa yan git",
    "Quick Save": "Hızlı kaydet",
    "Chat": "Sohbet",
    "Jump": "Zıpla",
    "Manual Blink": "Elle göz kırp",
    "Sprint": "Koş",
    "Open/Close Inventory": "Envanteri aç/kapat",
    "Crouch": "Eğil",
    "Open/Close Console": "Konsolu aç/kapat",
    "Voice": "Ses",
    "(Muted)": "(Sessiz)",
    "Server list is clear": "Sunucu listesi boş",
    "Local servers are searched only on": "Yerel sunucular yalnızca şurada aranır:",
    "port 50021": "50021 portu",
    "ADVANCED": "GELİŞMİŞ",
    "Show HUD": "HUD'u göster",
    "Enable console": "Konsolu aç",
    "Open console on error": "Hatada konsolu aç",
    "Achievement popups": "Başarım bildirimleri",
    "Show FPS": "FPS göster",
    "Framelimit:": "Kare sınırı:",
    "Antialiased text:": "Yumuşatılmış yazı:",
    "'E' button interaction": "'E' tuşu etkileşimi",
    "COMMUNITY": "TOPLULUK",
}

missing = []


def repl(m):
    en, es = m.group(1), m.group(2)
    tr = TR.get(en)
    if tr is None:
        missing.append(en)
        return m.group(0)
    return 'RedirectText("%s", "%s")' % (en, tr)


out = re.sub(r'RedirectText\("([^"]*)",\s*"([^"]*)"\)', repl, text)

out = out.replace('// SPANISH', '// TURKISH (Yamalik)')
out = out.replace('#define LANGUAGE_NAME "ESPANOL"', '#define LANGUAGE_NAME "TURKCE"')
out = out.replace('SetScriptLanguage(getscriptpath()+"\\sources\\es.png")',
                  'SetScriptLanguage(getscriptpath()+"\\sources\\tr.png")')
out = out.replace('InitLoadingScreens(getscriptpath()+"\\sources\\esloadingscreens.ini")',
                  'InitLoadingScreens(getscriptpath()+"\\sources\\trloadingscreens.ini")')
out = out.replace('InitInfoClues(getscriptpath()+"\\sources\\esclues.ini")',
                  'InitInfoClues(getscriptpath()+"\\sources\\trclues.ini")')

if 'if LANGUAGE_NAME == "ENGLISH" then' in out:
    out = re.sub(
        r'\t\tif LANGUAGE_NAME == "ENGLISH" then\r?\n\t\t\tf = WriteWorkshopFile\(SAVE_FILE\)\r?\n\t\t\tWriteLine\(f, LANGUAGE_NAME\)\r?\n\t\t\tCloseFile\(f\)\r?\n\t\t\tShouldUseLanguage = 1\r?\n\t\t\tlaunchlang\(\)\r?\n\t\tend\r?\n\t\treturn',
        '\t\tf = WriteWorkshopFile(SAVE_FILE)\n\t\tWriteLine(f, LANGUAGE_NAME)\n\t\tCloseFile(f)\n\t\tShouldUseLanguage = 1\n\t\tlaunchlang()\n\t\treturn',
        out,
    )

if 'if LANGUAGE_NAME == "ENGLISH" then' in out:
    raise SystemExit('InitLanguage blogu degistirilemedi')

# Oyun motoru tek bayt kodlama bekliyor (diger diller gibi: IT/PT latin-1, RUS cp1251).
data = out.encode('cp1254')
OUT.write_bytes(data)
print('yazildi:', OUT, len(data), 'bayt (cp1254)')
print('cevrilmeyen:', sorted(set(missing)))
print('TURKCE:', out.count('TURKCE'), '| tr.png:', out.count('tr.png'))
