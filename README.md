# Klavye Aracı

Windows için küçük, tek dosyalık bir klavye yardımcısı. Medya tuşu olmayan ya da medya tuşları için Fn'e basmayı gerektiren klavyelerde (ör. A4Tech) F1–F12'yi medya tuşu olarak kullanmayı sağlar. Bildirim alanında çalışır, kurulum gerektirmez.

## Özellikler

- **Medya modu:** F1–F12 medya tuşu gibi çalışır. **Scroll Lock** ile açılıp kapanır; kapalıyken F tuşları normal davranır.
- **Ekran bildirimi:** Caps Lock, Num Lock ve medya modu açılıp kapanınca ekranda kısa bir bildirim çıkar.
- **Pause/Break ile uyku:** Pause tuşuna tek başına basınca bilgisayar uyku moduna geçer (tuş bırakılınca, böylece bilgisayar hemen geri uyanmaz).
- **Windows açılışında başlat:** bildirim alanındaki menüden açılıp kapatılır.

Varsayılan atamalar:

| Tuş | İşlev |
|---|---|
| F1 | Medya oynatıcıyı aç |
| F2 / F3 | Sesi azalt / artır |
| F4 | Sesi kapat |
| F5 / F6 | Önceki / sonraki parça |
| F7 | Oynat / duraklat |
| F8 | Durdur |
| F9–F12 | Atanmamış |

Atamalar `%APPDATA%\KlavyeAraci\ayarlar.ini` dosyasından değiştirilir (menüde "Ayar dosyasını aç"). Kullanılabilen işlevler: `Volume_Mute`, `Volume_Down`, `Volume_Up`, `Media_Next`, `Media_Prev`, `Media_Stop`, `Media_Play_Pause`, `Launch_Mail`, `Launch_Media`, `Launch_App1`, `Launch_App2`, `Browser_Back`, `Browser_Forward`, `Browser_Refresh`, `Browser_Stop`, `Browser_Search`, `Browser_Favorites`, `Browser_Home`.

## Kurulum

[Releases](../../releases) sayfasından `KlavyeAraci.exe`'yi indirip çalıştırın. .NET Framework 4 Windows'ta hazır gelir; ek kurulum gerekmez. Kapatmak için menüden "Çıkış" ya da `KlavyeAraci.exe /kapat`.

## Derleme

Windows'taki .NET Framework derleyicisiyle:

```bat
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe -codepage:65001 -target:winexe -optimize+ KlavyeAraci.cs
```

## Lisans

[MIT](LICENSE).
