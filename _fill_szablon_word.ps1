$ErrorActionPreference = "Stop"
$template = "C:\Users\dawid\Downloads\Szablon.docx"
$out = "C:\Users\dawid\Downloads\Szablon_EndlessRunner.docx"
$proj = "C:\Users\dawid\My project (2)\Szablon_EndlessRunner.docx"

function Set-RangeText($range, [string]$text) {
    $range.End = $range.End - 1
    $range.Text = $text
}

$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
$doc = $null
try {
    $doc = $word.Documents.Open($template, $false, $false)

    $groups = @{}
    foreach ($p in @($doc.Paragraphs)) {
        $key = ($p.Range.Text -replace "[`r`n`a]", "").Trim()
        if (-not $groups.ContainsKey($key)) { $groups[$key] = New-Object System.Collections.Generic.List[object] }
        [void]$groups[$key].Add($p)
    }

    Set-RangeText $groups["Data:"][0].Range ("Data: " + (Get-Date -Format "dd.MM.yyyy"))
    Set-RangeText $groups["Grupa:"][0].Range "Grupa: laboratorium VR"
    Set-RangeText $groups["Grupa projektowa:"][0].Range "Grupa projektowa: Dawid"
    Set-RangeText $groups["Nazwa projektu"][0].Range "Neon Rush – Endless Runner 3D"

    Set-RangeText $groups["Opis"][0].Range "Lubię gry typu endless runner: niezobowiązujące, dające możliwość zapauzowania w każdym momencie i coraz trudniejsze z czasem. Neon Rush to trzypasmowy bieg, w którym gracz biegnie do przodu, zmienia pasy, skacze i ślizga się, zbiera monety i walczy o wynik w lokalnej tabeli. Tempo postaci rośnie z czasem, a na torze od startu są płotki, belki na słupkach i tocząca się kula."
    Set-RangeText $groups["Argument 1"][0].Range "Unity 6 (URP) składa prototyp 3D z CharacterController i animacją Humanoid: bieg, skok i ślizg bez ręcznego rigowania modelu."
    Set-RangeText $groups["Argument 2"][0].Range "C# i podział na GameManager, ScoreManager, DifficultyController oraz LevelSpawner pozwalają dokładać przeszkody bez przepisywania sterowania."

    Set-RangeText $groups["Cel 1"][0].Range "Zrobić grywalny endless runner z pauzą w dowolnym momencie, rosnącą trudnością, punktami i tabelą wyników."
    Set-RangeText $groups["Cel 2"][0].Range "Zróżnicować przeszkody: płotek do skoku, belka na słupkach do ślizgu, kula do zmiany pasa."
    $groups["Cel 2"][0].Range.InsertParagraphAfter()
    Set-RangeText $groups["Cel 2"][0].Next().Range "Podpiąć bieg, skok, ślizg i śmierć pod istniejący model, bez edycji samego pliku postaci. Prędkość rośnie, a klip biegu się nie restartuje."

    Set-RangeText $groups["Grupa odbiorców 1"][0].Range "Studenci i gracze casualowi, którzy chcą krótkiej sesji: start, wynik, kolejna próba."
    Set-RangeText $groups["Grupa odbiorców 2"][0].Range "Osoby, które lubią arcade i muszą móc zapauzować grę w każdej chwili."

    Set-RangeText $groups["Przykład 1"][0].Range "Esc albo utrata fokusu okna zatrzymuje grę od razu."
    Set-RangeText $groups["Przykład 2"][0].Range "Tabela Top 10 pokazuje punkty, monety, dystans i czas i zostaje na dysku między sesjami."

    $reqs = @(
        "Sterowanie (A/D pasy, W skok, S ślizg). Kryterium: zmiana pasa, skok i ślizg działają na torze.",
        "Płotek, belka na słupkach i tocząca się kula. Kryterium: płotek da się przeskoczyć, pod belką da się przejechać ślizgiem, kulę omija się pasem.",
        "Rosnąca trudność. Kryterium: postać przyspiesza z czasem, a rzędy przeszkód są gęstsze. Animacja biegu zostaje na jednym klipie.",
        "Punkty i monety. Kryterium: dystans i monety podbijają wynik, mnożnik rośnie z poziomem.",
        "Pauza, ekran końca i tabela wyników. Kryterium: Esc pauzuje i wznawia, a po kolizji wynik wpada do Top 10."
    )
    for ($i = 0; $i -lt $reqs.Count; $i++) {
        Set-RangeText $groups["Wymaganie - kryterium akceptacji"][$i].Range $reqs[$i]
    }

    Set-RangeText $groups["Wymaganie"][0].Range "Stabilność: typowa sesja (start, bieg, pauza, koniec, restart) nie wyrzuca wyjątków."
    Set-RangeText $groups["Wymaganie"][1].Range "Czytelność: płotek, belka i kula da się odróżnić kształtem. HUD pokazuje wynik, monety, dystans i poziom."
    $groups["Wymaganie"][1].Range.InsertParagraphAfter()
    Set-RangeText $groups["Wymaganie"][1].Next().Range "Animacja: przyspieszanie postaci nie restartuje klipu biegu."

    $prio = @(
        @("Sterowanie: pasy, skok, ślizg", "Krytyczny", "Bez tego nie ma grywalnego runnera."),
        @("Płotek, belka i kula", "Krytyczny", "Trzy różne uniki są rdzeniem rozgrywki."),
        @("Pauza w dowolnym momencie", "Krytyczny", "Gra ma być niezobowiązująca i dać się przerwać zawsze."),
        @("Rosnąca prędkość bez psucia animacji", "Krytyczny", "Trudność ma rosnąć, a bieg nie może wyglądać jak błąd."),
        @("Punkty, monety i tabela wyników", "Wysoki", "Powód, żeby zagrać jeszcze raz."),
        @("Animacje biegu, skoku, ślizgu i śmierci", "Wysoki", "Widać, co postać właśnie robi."),
        @("Czysty układ sceny i assetów", "Średni", "Łatwiej oddać projekt i dokładać grafikę później.")
    )
    $table = $doc.Tables.Item(2)
    for ($i = 0; $i -lt 7; $i++) {
        for ($c = 0; $c -lt 3; $c++) {
            $cell = $table.Cell($i + 2, $c + 2)
            Set-RangeText $cell.Range $prio[$i][$c]
        }
    }

    $decisions = @(
        "CharacterController zamiast Rigidbody: przewidywalny bieg, skok i niższa kapsuła przy ślizgu.",
        "Pauza przy utracie fokusu okna, żeby wynik nie ginął po kliknięciu poza grę.",
        "Każdy rząd zostawia przejście: skok, ślizg albo wolny pas. Nie ma ściany na trzy pasy naraz.",
        "Prędkość ruchu rośnie, a parametr animacji biegu jest stały, więc klip się nie restartuje."
    )
    for ($i = 0; $i -lt 4; $i++) {
        Set-RangeText $groups["Decyzja projektowa"][$i].Range $decisions[$i]
    }

    Set-RangeText $groups["Zrzuty ekranu poszczególnych funkcjonalności wraz z krótkim opisem"][0].Range "Ekran startu, bieg, ślizg, skok, pauza i koniec gry z tabelą. Zrzuty: Docs\PlaytestScreenshots."
    Set-RangeText $groups["Zrzuty ekranu poszczególnych elementów wraz z krótkim opisem"][0].Range "Warstwy: Core (stan gry, trudność, wynik, tabela, wejście), Player (ruch, animacja, kamera), Level (spawner, płotek, belka, kula, moneta, tor), UI (HUD, pauza, start, koniec). Scena: Assets\Scenes\SampleScene_Runner.unity."
    Set-RangeText $groups["Opis"][1].Range "Unity 6, URP, C#, Input System, TextMesh Pro, CharacterController, Animator Humanoid, pule obiektów, PlayerPrefs (JSON) na tabelę wyników."
    Set-RangeText $groups["Zrzuty ekranu poszczególnych funkcjonalności wraz z krótkim opisem"][1].Range "Kod: Assets\Scripts (Core, Player, Level, UI). Odświeżenie sceny: Tools, Endless Runner, Setup Runner Scene. Sterowanie: Space start, WASD, Esc pauza, R restart."

    $demo = $groups["DEMONSTRACJA SPECYFIKACJI I KODU ŹRÓDŁOWEGO PROJEKTU"][0]
    $rng = $demo.Range
    $rng.Collapse(1)
    $rng.Text = "TABELA WYNIKÓW (Top 10)`rPo każdej sesji wynik (punkty, monety, dystans, czas) zapisuje się lokalnie. Poniżej wzór tabeli z ekranu końca gry.`r"
    $rng.Collapse(0)
    $board = $doc.Tables.Add($rng, 8, 4)
    $headers = @("Lp.", "Wynik (pkt)", "Monety", "Dystans / czas")
    for ($c = 0; $c -lt 4; $c++) { Set-RangeText $board.Cell(1, $c + 1).Range $headers[$c] }
    $sample = @(
        @("1.", "12450", "38", "820 m / 1:42"),
        @("2.", "10120", "29", "690 m / 1:28"),
        @("3.", "8750", "24", "610 m / 1:15"),
        @("4.", "6400", "18", "480 m / 0:58"),
        @("5.", "5120", "14", "410 m / 0:49"),
        @("6.", "3980", "11", "340 m / 0:41"),
        @("7.", "2500", "7", "260 m / 0:32")
    )
    for ($i = 0; $i -lt 7; $i++) {
        for ($c = 0; $c -lt 4; $c++) { Set-RangeText $board.Cell($i + 2, $c + 1).Range $sample[$i][$c] }
    }

    if (Test-Path $out) { Remove-Item $out -Force }
    $doc.SaveAs2($out, 16)
    $doc.Close($false)
    Copy-Item $out $proj -Force
    "SAVED $out"
}
finally {
    if ($doc -ne $null) { try { $doc.Close($false) } catch {} }
    $word.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($word) | Out-Null
}
