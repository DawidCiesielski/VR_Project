# Endless Runner – rozszerzenie (Unity)

Skrypty rozszerzające endless runnera 3D na trzech torach:

- **Chodzenie → bieg**: postać zaczyna rundę marszem, płynnie przyspiesza do biegu, a potem tempo rośnie z poziomem trudności. Animator dostaje prędkość w m/s i miesza Idle/Walk/Run w blend tree.
- **Skok, ślizg, zmiana toru**: ślizg obniża kapsułę `CharacterController` i trwa tak długo, jak długo nad głową jest przeszkoda. Ślizg w powietrzu działa jak szybkie opadanie.
- **6 typów przeszkód**: niska/wysoka/bardzo wysoka × krótka/długa. Każdą można przeskoczyć, przejść ślizgiem albo ominąć zmianą toru. Spawner pilnuje, żeby w każdym rzędzie był co najmniej jeden przejezdny tor.
- **Monety i punkty**: punkty za dystans i monety, z mnożnikiem rosnącym razem z trudnością.
- **Rosnąca trudność**: prędkość od 8 do 22 m/s, krótsze odstępy, więcej zablokowanych torów, a kolejne typy przeszkód odblokowują się z czasem.
- **Pauza w każdej chwili**: Esc/P, przycisk „II” w HUD oraz automatycznie po utracie fokusu okna.
- **Tabela wyników**: top 10 zapisywane lokalnie (PlayerPrefs), widoczne na ekranie startowym i po zakończeniu gry.

## Instalacja w „My project (2)” (Unity 6, URP, Input System)

1. Rozpakuj `EndlessRunner_MyProject2.zip` do `C:\Users\dawid\My project (2)` i zgódź się na scalenie folderów. Nowe skrypty trafią do `Assets/Scripts` obok `TextureScroller.cs`. Żaden z Twoich plików nie jest nadpisywany. Alternatywnie skopiuj ręcznie folder `Assets/Scripts` z tego repozytorium.
2. Otwórz projekt w Unity. Pojawi się okno **Endless Runner** – kliknij **Skonfiguruj teraz**. To samo robi `Tools > Endless Runner > Setup > Skonfiguruj wszystko`.
3. Jeśli Unity poprosi o *TMP Essential Resources*, kliknij Import.
4. Otwórz `Assets/Scenes/EndlessRunner.unity` i naciśnij Play. Twoje dotychczasowe sceny zostają bez zmian.

Konfiguracja automatycznie:
- znajduje model postaci (`Runs.fbx`) i przestawia jego rig z Generic na **Humanoid**. Dzięki temu bieg gra w miejscu, a animacje z Mixamo pasują do tej postaci. Jeśli Unity nie zmapuje szkieletu, rig zostaje Generic i w konsoli pojawia się ostrzeżenie;
- włącza pętle dla Run/RunLeft/RunRight;
- tworzy `Assets/Animations/PlayerRunner.controller`: blend tree Idle/Walk/Run sterowany prędkością, a w nim RunLeft/Run/RunRight sterowane parametrem `Strafe` (przechył przy zmianie toru), plus stany Jump, Slide i Death;
- tworzy scenę z torem, graczem, kamerą, systemami gry, całym UI i Twoim skyboxem `Dark Sky`, i dodaje ją do Build Settings.

## Animacje w projekcie

| Rola | Stan |
|---|---|
| Run, RunLeft, RunRight | są w `Runs.fbx` |
| Idle, Walk, Jump, Slide, Death | brak |

Gra działa bez brakujących klipów: marsz i oczekiwanie korzystają z animacji biegu, a skok, ślizg i śmierć nie mają osobnej animacji. Żeby je dodać, pobierz z [Mixamo](https://www.mixamo.com) np. *Walking*, *Idle*, *Jump*, *Running Slide*, *Dying*. Format: FBX for Unity, **In Place** zaznaczone, „Without Skin” wystarczy. Wrzuć je do `Assets/Animations` i ponownie kliknij **Skonfiguruj wszystko**. Narzędzie przypisze je po nazwie pliku.

Pozostałe przyciski okna `Tools > Endless Runner > Setup` wykonują te kroki pojedynczo. `Tools > Endless Runner > Audit Animations` wypisuje raport animacji do konsoli.

## Sterowanie

| Akcja | Klawisze |
|---|---|
| Start | Spacja / Enter / przycisk „Graj” |
| Zmiana toru | A / D, strzałki ← → |
| Skok | W / strzałka ↑ / Spacja |
| Ślizg (w powietrzu: szybkie opadanie) | S / strzałka ↓ / lewy Ctrl |
| Pauza / wznowienie | Esc / P / przycisk „II” |
| Restart | R (w pauzie i po przegranej) |

## Własne prefaby przeszkód i monet

W komponencie `LevelSpawner` każda pozycja listy *Obstacles* ma pole `prefab`. Gdy jest puste, gra generuje kolorowy prostopadłościan o zadanym rozmiarze. Prefab powinien mieć pivot w środku podstawy, wymiary zgodne z polem `size` i zwykłe (nie-triggerowe) collidery. Komponent `Obstacle` zostanie dodany automatycznie. Prefab monety potrzebuje komponentu `Coin` i collidera z zaznaczonym *Is Trigger*.

## Struktura

```
Assets/Scripts
├── Core     GameManager, GameState, DifficultyController, ScoreManager, Leaderboard, RunnerInput
├── Player   PlayerController (ruch), PlayerAnimator, CameraFollow
├── Level    LevelSpawner, ObstacleDefinition, Obstacle, Coin, GroundRecycler, PlaceholderFactory
├── UI       GameStateView (baza), HudView, StartScreenView, PauseMenuView, GameOverView, LeaderboardFormatter
└── Editor   RunnerSetup, RunnerAutoSetup, RunnerSetupWindow, AnimationAudit, AnimationImportSetup,
             AnimatorControllerBuilder, RunnerSceneBuilder, EditorAssetUtility
Docs/Dokumentacja_EndlessRunner.docx
```

## Tryb VR (OpenXR)

Projekt ma pakiety `com.unity.xr.management` 4.7.0 i `com.unity.xr.openxr` 1.18.0 (dołączone do Unity 6000.6, instalują się offline). OpenXR jest włączony dla PC (Standalone) z profilami kontrolerów Meta Quest Touch, Valve Index, HTC Vive i Khronos Simple. Gdyby ustawienia zginęły: `Tools > Endless Runner > Enable VR (OpenXR)`.

Uruchomienie: na ekranie startowym naciśnij **V** (status „Tryb VR” jest nad przyciskiem Graj). Z goglami (Quest przez Link / Air Link albo SteamVR jako środowisko OpenXR) obraz idzie do gogli. Bez gogli włącza się **symulator VR**: przytrzymaj prawy przycisk myszy i ruszaj myszą jak głową (w bok – tor, w górę – skok, w dół – ślizg). Ponowne V wyłącza VR. OpenXR nie startuje sam przy Play, więc bez gogli konsola jest czysta.

`Assets/Scripts/VR/VrRig.cs` tworzy się sam w scenie z `GameManager` i działa tylko przy aktywnych goglach:

| Akcja | Ciało | Kontroler |
|---|---|---|
| Start | – | A / X lub spust |
| Zmiana toru | wychylenie w bok (~18 cm) | gałka w lewo / prawo |
| Skok | podskok (~12 cm) | A / X, gałka w górę |
| Ślizg | kucnięcie (~25 cm) | gałka w dół |
| Pauza / wznowienie | zdjęcie gogli pauzuje | Menu |
| Restart | – | B / Y (w pauzie i po przegranej) |
| Kalibracja pozycji | automatycznie przy starcie i wznowieniu | wciśnięcie gałki |

Widok: pierwsza osoba (kamera w oczach biegacza, ciało ukryte, zostaje tylko cień). Komfort: gra nigdy nie obraca kamery, skok unosi widok tylko w 60%, ślizg płynnie obniża go do ok. 0,55 m, obrót tylko z ruchu głowy. UI przechodzi z overlay na panel w przestrzeni świata ok. 1,2 m przed graczem. Kontrolery wibrują przy monecie i zderzeniu. F12 zapisuje zrzut ekranu do Docs/Screenshots.
