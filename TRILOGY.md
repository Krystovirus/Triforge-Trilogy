# Triforge Trilogy · 1.1.0 preview 1

Private development snapshot based on the pad-layout revision a0888ac. No cartridges, personal profiles or compiled mods are included.

## Русский

Пакет Android — io.github.krystovirus.trilogy. Он хранит свои данные отдельно. Сначала добавьте A Link to the Past (.smc или .sfc) через Game data. Затем добавьте свои файлы .nes. В каждом профиле выберите нужную игру. Для удобства можно создать три профиля. При переключении игры внутри одного профиля сохранения также разделены.

| Игра | Что можно проверить |
|---|---|
| A Link to the Past | Обычная игра, раскладка кнопок, широкий экран и вкладка «Меню Start» на нижнем дисплее. Установка StartMenuBelow не нужна. |
| The Legend of Zelda | Первый квест на движке Triforge. Требуются ресурсы A Link to the Past. Начните новый файл. Короткое нажатие L+R меняет режим камеры, удержание меняет графику. Нет второго квеста и оригинального вступления. Полное прохождение не проверено. |
| Zelda II | Только четыре карты мира. Крестовина или левый стик для движения, Start для обзора, R для смены региона. При касании нижней полосы карты выбирается один из четырёх регионов. При выходе сохраняется позиция. Нет боковых сцен, боёв, городов, дворцов, музыки NES и сюжетного прогресса. |

Первую Zelda и Zelda II лаунчер проверяет по содержимому. Поддерживаются конкретные проверенные ревизии в Cartridge.cs. Вторая игра на NES здесь остаётся прототипом. Эта сборка не готова для публичного выпуска.

## English

Add A Link to the Past under Game data first. Then add your NES files and choose a game for each profile. The three save roots are separate. The built-in Start menu is a lower-panel tab in the main engine. It does not need a mod package.

The first quest uses the Triforge world engine and requires the shared A Link to the Past assets. Create a game file, tap L+R for the camera or hold L+R to switch art. The second quest and original intro are absent. Completion is unverified. Zelda II is a native overworld prototype. Move with the D-pad or left stick, use Start for overview and R for region selection. On the second screen, use the four segments at the bottom. Position persists on exit. Combat, side-view scenes, towns, palaces, original NES audio and story progression are absent.

## Architecture and checks

* Cartridge.cs validates the header and a short list of known payloads. Both hosts load data from the selected profile. The Android package runs alongside the original.
* FirstQuest adapts cloudhaacker/Link-to-the-First 15f2fc5, studied through Lejiww/Triforge-mods PR 31. WorldSession is compiled in. WorldLifecycle plugs into the existing world registration, input and save API. External extension discovery is skipped for this cartridge. No NES CPU or audio interpreter is linked. LegendOfZeldaNESRecomp served as a reference for identifying revisions. No translated program from that project was imported.
* Adventure/World.cs and AdventureGame.cs interpret map data, never CPU instructions. Map references come from troyedwardsjr/z2rs 4c5e344. The renderer reads terrain and movement frames from the selected image. This is a partial C# port. Further work needs native side-view physics, area transitions, actors, spells, progress and save parity.
* See THIRD-PARTY-NOTICES.txt for credits and terms.
* Run dotnet run --project tools/TrilogyChecks -c Release for synthetic checks. Add -- /path/to/three-local-files for local integration checks in an isolated writable build folder. This generates local test data under bin. Keep it out of Git.
* Run dotnet build tools/TrilogyChecks/desktop -c Release to compile the desktop host without the editor and shader build. For Android see docs/dev/android.md with the application ID above. The smoke script is for a disposable CI runner and uses compiled Android fonts and shaders from a local build. Its test stops at the launcher WebView.
