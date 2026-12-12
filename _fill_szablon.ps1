# Fills Szablon.docx for the Endless Runner student project while preserving Word styles.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$src = 'C:\Users\dawid\Downloads\Szablon.docx'
$dst = 'C:\Users\dawid\My project (2)\Szablon_EndlessRunner.docx'
$work = Join-Path $env:TEMP ('szablon_fill_' + [guid]::NewGuid().ToString('N'))
$nsUri = 'http://schemas.openxmlformats.org/wordprocessingml/2006/main'

Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
[IO.Compression.ZipFile]::ExtractToDirectory($src, $work)

$path = Join-Path $work 'word\document.xml'
$x = [xml](Get-Content $path -Raw -Encoding UTF8)
$ns = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$ns.AddNamespace('w', $nsUri)

function Get-ParaText([System.Xml.XmlElement]$p) {
    return (($p.SelectNodes('.//w:t', $ns) | ForEach-Object { $_.InnerText }) -join '')
}

function Set-ParaText([System.Xml.XmlElement]$p, [string]$text) {
    $nodes = @($p.SelectNodes('.//w:t', $ns))
    if ($nodes.Count -eq 0) {
        $r = $x.CreateElement('w', 'r', $nsUri)
        $t = $x.CreateElement('w', 't', $nsUri)
        [void]$t.SetAttribute('space', 'http://www.w3.org/XML/1998/namespace', 'preserve')
        $t.InnerText = $text
        [void]$r.AppendChild($t)
        [void]$p.AppendChild($r)
        return
    }
    $nodes[0].InnerText = $text
    if ($text.StartsWith(' ') -or $text.EndsWith(' ')) {
        [void]$nodes[0].SetAttribute('space', 'http://www.w3.org/XML/1998/namespace', 'preserve')
    }
    for ($i = 1; $i -lt $nodes.Count; $i++) { $nodes[$i].InnerText = '' }
}

function Clone-ParagraphAfter([System.Xml.XmlElement]$template, [string]$text) {
    $clone = $template.CloneNode($true)
    Set-ParaText $clone $text | Out-Null
    [void]$template.ParentNode.InsertAfter($clone, $template)
    , $clone
}

function Set-CellText([System.Xml.XmlElement]$cell, [string]$text) {
    $p = $cell.SelectSingleNode('.//w:p', $ns)
    if ($null -eq $p) { return }
    Set-ParaText $p $text | Out-Null
}

function New-ParagraphLike([System.Xml.XmlElement]$template, [string]$text) {
    $clone = $template.CloneNode($true)
    Set-ParaText $clone $text | Out-Null
    , $clone
}

function New-EmptyParagraphLike([System.Xml.XmlElement]$template) {
    $clone = $template.CloneNode($true)
    Set-ParaText $clone '' | Out-Null
    , $clone
}

$bodyChildren = @($x.SelectNodes('//w:body/*', $ns))

$headerTable = $bodyChildren[1]
$headerRows = @($headerTable.SelectNodes('./w:tr', $ns))
$headerCells0 = @($headerRows[0].SelectNodes('./w:tc', $ns))
Set-CellText $headerCells0[0] ('Data: ' + (Get-Date -Format 'dd.MM.yyyy'))
Set-CellText $headerCells0[1] 'Grupa: Programowanie Systemów VR - laboratorium'
Set-CellText (@($headerRows[2].SelectNodes('./w:tc', $ns))[0]) 'Grupa projektowa: Dawid'

Set-ParaText $bodyChildren[2] 'Neon Rush – Endless Runner 3D'

Set-ParaText $bodyChildren[5] 'Lubię gry typu endless runner: niezobowiązujące, dające możliwość zapauzowania w każdym momencie i coraz trudniejsze z czasem. Neon Rush to trzypasmowy bieg w stylu synthwave, w którym gracz biegnie do przodu, zmienia pasy, skacze i ślizga się pod przeszkodami, zbiera monety oraz walczy o najlepszy wynik w lokalnej tabeli wyników. Tempo rośnie wraz z czasem gry, a przeszkody odkrywają się stopniowo – od niskich i wysokich barierek po długie i wysokie bloki wymagające szybkiej decyzji: przeskok, ślizg albo unik na sąsiedni pas.'

Set-ParaText $bodyChildren[7] 'Unity 6 (URP) pozwala szybko złożyć prototyp 3D z gotowym renderingiem, fizyką CharacterController oraz systemem animacji Humanoid – idealnie do endless runnera z chodzeniem, biegiem, skokiem i ślizgiem.'
Set-ParaText $bodyChildren[8] 'C# i architektura oparta o menedżery (GameManager, ScoreManager, DifficultyController, LevelSpawner) utrzymują czystość kodu, ułatwiają testowanie i pozwalają dokładać nowe typy przeszkód bez przepisywania sterowania postacią.'

Set-ParaText $bodyChildren[10] 'Stworzyć grywalny prototyp endless runnera z pauzą w dowolnym momencie, rosnącą trudnością, zbieraniem punktów/monet oraz tabelą wyników.'
Set-ParaText $bodyChildren[11] 'Zróżnicować przeszkody (krótkie/długie, niskie/wysokie) tak, aby każda wymagała innej reakcji: skok, ślizg albo zmiana pasa.'
Clone-ParagraphAfter $bodyChildren[11] 'Podpiąć animacje lokomocji (Idle, Walk, Run, Jump, Slide, Death) pod istniejący model postaci bez edycji samego modelu.'

Set-ParaText $bodyChildren[13] 'Studenci i gracze casualowi szukający krótkiej, niezobowiązującej sesji – wejście, wynik, kolejna próba.'
Set-ParaText $bodyChildren[14] 'Osoby lubiące arcade i rytm unikania przeszkód, które chcą móc w każdej chwili zapauzować grę (np. na komputerze w przerwie albo przy utracie fokusu okna).'

Set-ParaText $bodyChildren[16] 'Pauza (Esc / utrata fokusu okna) zatrzymuje czas gry natychmiast – idealne do niezobowiązującej rozgrywki „w międzyczasie”.'
Set-ParaText $bodyChildren[17] 'Lokalna tabela wyników (Top 10) pokazuje wynik, monety, dystans i czas – motywuje do poprawiania rekordu wraz ze wzrostem trudności.'

$reqs = @(
    'Sterowanie postacią (A/D lub strzałki = pasy, W = skok, S = ślizg) – kryterium: gracz zmienia pasy, skacze i ślizga się bez błędów kolizji z torem.',
    'Przeszkody Low/High/Tall × Short/Long – kryterium: pomarańczowe da się przeskoczyć, niebieskie da się przejechać ślizgiem, czerwone wymagają zmiany pasa.',
    'Rosnąca trudność w czasie – kryterium: prędkość i gęstość przeszkód rosną; pojawiają się kolejne typy (Tall, Long) według czasu biegu.',
    'Zbieranie punktów i monet – kryterium: dystans i monety zwiększają wynik, mnożnik rośnie wraz z poziomem trudności.',
    'Pauza w dowolnym momencie + ekran start/koniec + tabela wyników – kryterium: Esc pauzuje/wznawia; po kolizji wynik trafia do Top 10 i jest widoczny na ekranie Game Over.'
)
for ($i = 0; $i -lt 5; $i++) { Set-ParaText $bodyChildren[21 + $i] $reqs[$i] }

Set-ParaText $bodyChildren[27] 'Stabilność: brak wyjątków w konsoli podczas typowej sesji (start, bieg, pauza, game over, restart).'
Set-ParaText $bodyChildren[28] 'Czytelność: kolor przeszkody komunikuje wymaganą akcję; HUD pokazuje wynik, monety, dystans i poziom.'
Clone-ParagraphAfter $bodyChildren[28] 'Responsywność sterowania: zmiana pasa i ślizg reagują w tej samej klatce co wejście; pauza działa także przy utracie fokusu aplikacji.'

$prioTable = $bodyChildren[29]
$prioRows = @($prioTable.SelectNodes('./w:tr', $ns))
$priorities = @(
    @('Sterowanie: pasy, skok, ślizg', 'Krytyczny', 'Bez tego nie ma grywalnego runnera.'),
    @('Kolizje i typy przeszkód (jump/slide/dodge)', 'Krytyczny', 'Różnorodność uników to rdzeń zabawy i trudności.'),
    @('Pauza w dowolnym momencie', 'Krytyczny', 'Wymaganie użytkownika: niezobowiązująca gra z pauzą zawsze.'),
    @('Rosnąca trudność z czasem', 'Krytyczny', 'Bez progresji gra szybko się nudzi.'),
    @('Punkty, monety i tabela wyników', 'Wysoki', 'Motywacja do powtarzania sesji i porównywania wyników.'),
    @('Animacje Walk/Run/Slide/Jump/Death', 'Wysoki', 'Odczytywalność stanu postaci i immersja.'),
    @('Organizacja assetów i czystość kodu', 'Średni', 'Łatwiejsza rozbudowa i oddanie projektu na studia.')
)
for ($i = 0; $i -lt 7; $i++) {
    $cells = @($prioRows[$i + 1].SelectNodes('./w:tc', $ns))
    Set-CellText $cells[1] $priorities[$i][0]
    Set-CellText $cells[2] $priorities[$i][1]
    Set-CellText $cells[3] $priorities[$i][2]
}

Set-ParaText $bodyChildren[34] 'CharacterController zamiast Rigidbody – przewidywalny ruch w endless runnerze i kontrola kapsuły przy ślizgu (niższa wysokość).'
Set-ParaText $bodyChildren[35] 'Automatyczna pauza przy utracie fokusu okna – chroni wynik gracza i wspiera niezobowiązujący styl gry.'
Set-ParaText $bodyChildren[36] 'Kolorystyka przeszkód (pomarańcz/niebieski/czerwony) + zawsze co najmniej jeden przejezdny pas w rzędzie – uczciwa trudność bez „ścian śmierci”.'
Set-ParaText $bodyChildren[37] 'Animacje Humanoid generowane/podpinane bez edycji modelu Player.fbx – model i import zostają nienaruszone.'

Set-ParaText $bodyChildren[39] 'Zrzuty: ekran startu (Idle), chodzenie, ślizg, skok, bieg, pauza, game over z tabelą wyników. Po playteście wkleić zrzuty z folderu %TEMP%\RunnerPlaytest\*.png.'

Set-ParaText $bodyChildren[44] 'Warstwy: Core (GameManager, Difficulty, Score, Leaderboard, Input), Player (Controller + Animator + CameraFollow), Level (Spawner, Obstacle, Coin, GroundRecycler), UI (HUD, Pause, Start, GameOver). Scena robocza: Assets/Scenes/SampleScene_Runner.unity (kopia SampleScene).'
Set-ParaText $bodyChildren[45] 'Prefaby: PreFabs/Obstacles (6 typów), PreFabs/Coin (wariant PowerUP), PreFabs/PowerUP. Animacje: Assets/Animations (Idle, Walk, Slide, Jump, Death + Runs.fbx + PlayerRunner.controller).'

Set-ParaText $bodyChildren[47] 'Unity 6.0 URP, C#, Input System, TextMesh Pro, CharacterController, Animator (Humanoid), ObjectPool do przeszkód i monet, PlayerPrefs (JSON) dla tabeli wyników.'

Set-ParaText $bodyChildren[51] 'Kod źródłowy: Assets/Scripts (Core, Player, Level, UI). Setup edytora: Tools → Endless Runner → Setup Runner Scene. Sterowanie: Space start, WASD/strzałki, Esc pauza, R restart.'

$demoHeading = $null
foreach ($node in @($x.SelectNodes('//w:body/*', $ns))) {
    $t = Get-ParaText $node
    if ($t -like 'DEMONSTRACJA SPECYFIKACJI*') { $demoHeading = $node; break }
}

$leaderHeading = @(New-ParagraphLike $bodyChildren[19] 'TABELA WYNIKÓW (Top 10)')[-1]
$leaderIntro = @(New-ParagraphLike $bodyChildren[5] 'Po każdej sesji wynik (punkty, monety, dystans, czas) jest zapisywany lokalnie. Poniższa tabela jest wzorem prezentacji wyników w dokumencie i w UI gry (ekran Game Over).')[-1]
$leaderTable = $prioTable.CloneNode($true)
$lrows = @($leaderTable.SelectNodes('./w:tr', $ns))
$headers = @('Lp.', 'Wynik (pkt)', 'Monety', 'Dystans / czas')
$hcells = @($lrows[0].SelectNodes('./w:tc', $ns))
for ($c = 0; $c -lt 4; $c++) { Set-CellText $hcells[$c] $headers[$c] }

$sample = @(
    @('1.', '12450', '38', '820 m / 1:42'),
    @('2.', '10120', '29', '690 m / 1:28'),
    @('3.', '8750', '24', '610 m / 1:15'),
    @('4.', '6400', '18', '480 m / 0:58'),
    @('5.', '5120', '14', '410 m / 0:49'),
    @('6.', '3980', '11', '340 m / 0:41'),
    @('7.', '2500', '7', '260 m / 0:32')
)
for ($i = 0; $i -lt 7; $i++) {
    $cells = @($lrows[$i + 1].SelectNodes('./w:tc', $ns))
    for ($c = 0; $c -lt 4; $c++) { Set-CellText $cells[$c] $sample[$i][$c] }
}

$spacer = @(New-EmptyParagraphLike $bodyChildren[0])[-1]
if ($null -ne $demoHeading) {
    $parent = $demoHeading.ParentNode
    [void]$parent.InsertBefore($leaderHeading, $demoHeading)
    [void]$parent.InsertBefore($leaderIntro, $demoHeading)
    [void]$parent.InsertBefore($leaderTable, $demoHeading)
    [void]$parent.InsertBefore($spacer, $demoHeading)
}

$utf8 = New-Object System.Text.UTF8Encoding $false
[IO.File]::WriteAllText($path, $x.OuterXml, $utf8)

if (Test-Path $dst) { Remove-Item $dst -Force }
[IO.Compression.ZipFile]::CreateFromDirectory($work, $dst)
Copy-Item $dst 'C:\Users\dawid\Downloads\Szablon_EndlessRunner.docx' -Force
Remove-Item $work -Recurse -Force
Write-Host "Filled: $dst"
