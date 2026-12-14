# Caldas Launcher · Windows x64

The native WPF launcher opens in English and remembers the selection in **Settings → Language**. Switch back from **Definições → Idioma**. The language setting affects the interface only.

O lançador usa inglês por predefinição. Abre **Settings → Language → Português** para mudar o idioma. Podes voltar a inglês em **Definições → Idioma → English**. O idioma do jogo é independente.

## Run / Iniciar

Keep `Caldas.exe` next to the `runtime` folder, which contains `vodka.exe` and `shader-replace`. The app needs the .NET 8 Desktop Runtime for Windows x64, your installed VODKA runtime libraries and your own game files. It detects the paths in the VODKA launcher configuration. To change them, use **Settings → Installation**. **Verify** checks the loading of modules without starting gameplay.

Mantém `Caldas.exe` ao lado da pasta `runtime`, que contém o executável do fork e os shaders. É necessário o .NET 8 Desktop Runtime para Windows x64, as bibliotecas do VODKA e os teus próprios ficheiros de jogo. O Caldas lê os caminhos da configuração do VODKA. Em **Definições → Instalação** podes alterá-los e verificar o carregamento dos módulos sem jogar.

## Local data / Dados locais

- **Graphics / Gráficos** saves each change for the next launch. **Default / Predefinição** removes the corresponding picture override.
- **Mods** imports DLL and ASI files disabled. Enable an individual plugin and the main switch to load it. Native plugins run with the permissions of your account. Only enable trusted files. Press F5 after manual folder changes.
- **Saves** starts from a copy of the main VODKA profile on first use. Manual and automatic backups are stored locally. Restoring progress preserves the launcher picture overrides and keeps a copy of the previous data.
- **Ctrl + 1–5** opens each page. **Esc** returns home. **F9** changes the in-game performance overlay.
- The profile, backups, native plugins and logs are stored under `%LOCALAPPDATA%\CaldasLauncher`. The existing test cache at `%LOCALAPPDATA%\CaldasTextureLab1\cache` is reused. Keep test sessions and the main game closed while using the launcher. Backups have no expiry. Manage disk space from the backups folder. Never upload local profiles, session logs or caches.
- O perfil fica em `%LOCALAPPDATA%\CaldasLauncher`. Os gráficos são guardados automaticamente. Os mods entram desativados e precisam de autorização individual e do interruptor geral. Ativa apenas ficheiros de confiança. A primeira utilização copia o perfil principal VODKA. O progresso posterior fica separado. A reposição de um save preserva uma cópia do anterior. As cópias não expiram. A cache de testes é reutilizada.

## Build

In this directory with the .NET 8 SDK installed, run `dotnet publish Caldas.csproj -c Release -o bin/desktop`. The framework-dependent single-file output contains the interface and artwork. For a full package including the Rust runtime follow the project root instructions in CALDAS.md, including the .NET SDK requirement. For a local developer check use a disposable writable directory containing the launcher and its adjacent runtime. `Caldas.exe --selftest` creates a private test profile there, renders both languages, checks settings and backup round trips and runs a module preflight. It may copy local saves and settings. Do not distribute that directory.

Changes made on 2026-12-14. GPL-3.0-or-later. Original upstream credits and licensing are in the project root. Drive.png was generated for this interface with the built-in OpenAI image generation tool. Mark.ico is the Caldas application mark.

### Artwork prompt

Create one original art asset, a wide panoramic cinematic key art background illustration for a premium gaming dashboard. Ultra-wide 2.5:1 landscape banner. No text, no typography, no interface, no logos, no badges, no watermarks. Miami-inspired tropical coastal city at a dramatic Miami sunset, viewed from the middle of a palm-lined elevated causeway gently curving to the right over water. Main focal point at x=73%, y=61% is a sleek vintage dark petrol-blue 1980s exotic sports coupe with wide tires and black louvers seen from low rear 3/4, luminous cherry red tail lights and glossy edges catching hot peach and purple light. The car is completely visible, occupies about 31 percent of frame width. Detailed skyline across the bay with warm luminous windows, vibrant apricot sun low near the skyline in the right half, coral pink and violet swirling sky, reflections and long road shadows. Dark palm silhouettes on both sides. Hand-painted polished editorial poster illustration with distinctive large graphic color shapes, rich shading, confident crisp edges and delicate screen print texture, luxury retro travel poster, mature and stylish. No people, no readable signage. Essential composition: all action and detail in the RIGHT 60 percent of image; leave LEFT 40 percent mostly shadowy indigo negative space with palm silhouettes for later UI text overlay. Keep the car within the middle 60 percent of the height to survive cropping. Full bleed.
