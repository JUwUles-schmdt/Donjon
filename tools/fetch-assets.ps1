<#
.SYNOPSIS
    Recupere les modeles et les sons libres decrits par assets-manifest.json.

.DESCRIPTION
    Le manifeste dit quel fichier de quelle source devient quel role ; ce script se contente de
    le rejouer. Il ne connait aucune autre liste, et n'invente jamais un role.

    Ce qu'il ne fait pas, et ne doit jamais faire :
      - ecrire, modifier ou supprimer un .meta. C'est Unity, ouvert par Jules, qui les produit ;
        un .meta ecrit a la main casse les GUID, et ce depot l'a deja paye une fois.
      - supprimer un fichier qu'il n'a pas pose.
      - commiter les archives : elles vivent dans un cache hors du depot.

    Rejouable : relance, il ne retelecharge rien et se contente d'ecraser ses propres copies.

.PARAMETER Cache
    Ou vivent archives et extractions. Hors du depot par defaut, et c'est voulu.

.PARAMETER Force
    Retelecharge meme ce qui est deja en cache.
#>

[CmdletBinding()]
param(
    [string]$Repo = (Split-Path -Parent $PSScriptRoot),
    [string]$Cache = (Join-Path $env:LOCALAPPDATA "Donjon\assets-cache"),
    [switch]$Force
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

# Lire une entree d'archive sans tout extraire : les zips d'ambientCG pesent dix megaoctets pour une
# carte de couleur qu'on garde, et cinq autres qu'on ne garde pas.
Add-Type -AssemblyName System.IO.Compression.FileSystem

$manifestPath = Join-Path $PSScriptRoot "assets-manifest.json"
$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json

$modelsRoot = Join-Path $Repo $manifest.destinations.modeles
$soundsRoot = Join-Path $Repo $manifest.destinations.sons
$uiRoot     = Join-Path $Repo $manifest.destinations.interfaces
$texRoot    = Join-Path $Repo $manifest.destinations.textures

# Les seules licences acceptees. Toute autre — usage non commercial, pas de modification —
# arrete le script au lieu d'etre copiee.
$allowed = @("CC0 1.0", "CC-BY 3.0", "CC-BY 4.0")

$copied = New-Object System.Collections.ArrayList
$refused = New-Object System.Collections.ArrayList

function Write-Utf8 {
    # Sans marque d'ordre d'octets : Set-Content -Encoding utf8 en pose une sous PowerShell 5.1,
    # et le jeu lirait un caractere invisible en tete de ses credits.
    param([string]$Path, [string]$Text)
    [System.IO.File]::WriteAllText($Path, $Text, (New-Object System.Text.UTF8Encoding($false)))
}

function New-Folder {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) {
        New-Item -ItemType Directory -Path $Path -Force | Out-Null
    }
}

function Assert-Licence {
    param([string]$What, [string]$Announced, [string]$Found)

    if ($allowed -notcontains $Announced) {
        throw "$What : le manifeste annonce « $Announced », hors des licences acceptees ($($allowed -join ', '))."
    }

    # Releve a la source, jamais presume d'apres le site : poly.pizza melange les licences.
    if ($Found -and ($Found -ne $Announced)) {
        throw "$What : le manifeste annonce « $Announced » mais la source dit « $Found ». Corriger le manifeste avant de copier."
    }
}

function Get-KenneyArchive {
    param([string]$Pack, [string]$Page)

    $zip = Join-Path $Cache "$Pack.zip"

    if ((Test-Path -LiteralPath $zip) -and (-not $Force)) {
        return $zip
    }

    Write-Host "  telechargement de $Pack..."
    $html = (Invoke-WebRequest -UseBasicParsing -Uri $Page -TimeoutSec 60).Content

    # L'URL porte un condensat qui change a chaque republication : elle se releve, jamais se fige.
    $m = [regex]::Match($html, 'https://kenney\.nl/media/pages/assets/[^"'']*\.zip')
    if (-not $m.Success) { throw "$Pack : aucune archive trouvee sur $Page." }

    Invoke-WebRequest -UseBasicParsing -Uri $m.Value -OutFile $zip -TimeoutSec 300
    return $zip
}

function Expand-KenneyPack {
    param([string]$Pack, [string]$Page)

    $root = Join-Path $Cache "extrait\$Pack"
    if ((Test-Path -LiteralPath $root) -and (-not $Force)) { return $root }

    $zip = Get-KenneyArchive -Pack $Pack -Page $Page
    if (Test-Path -LiteralPath $root) { Remove-Item -LiteralPath $root -Recurse -Force }
    New-Folder $root
    Expand-Archive -LiteralPath $zip -DestinationPath $root -Force
    return $root
}

function Get-KenneyLicence {
    param([string]$Root)

    $file = Get-ChildItem -LiteralPath $Root -Filter "License.txt" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $file) { return "" }

    $text = Get-Content -Raw -LiteralPath $file.FullName
    if ($text -match 'Creative Commons Zero|CC0') { return "CC0 1.0" }
    if ($text -match 'CC-BY 4') { return "CC-BY 4.0" }
    if ($text -match 'CC-BY') { return "CC-BY 3.0" }
    return "inconnue"
}

function Copy-Vendored {
    param([string]$Root, [string]$Pack, [string]$Into)

    $file = Get-ChildItem -LiteralPath $Root -Filter "License.txt" -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $file) { return }

    $folder = Join-Path $Into "LICENSES"
    New-Folder $folder
    # Telle quelle, sans la reecrire : une licence resumee n'est plus une licence.
    Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $folder "$Pack-License.txt") -Force
}

function Get-PolyModel {
    param([string]$Id)

    $glb = Join-Path $Cache "poly\$Id.glb"
    $licenceFile = Join-Path $Cache "poly\$Id.licence.txt"

    if ((Test-Path -LiteralPath $glb) -and (Test-Path -LiteralPath $licenceFile) -and (-not $Force)) {
        return [pscustomobject]@{ Path = $glb; Licence = (Get-Content -Raw -LiteralPath $licenceFile).Trim() }
    }

    New-Folder (Join-Path $Cache "poly")
    Write-Host "  telechargement de poly.pizza/$Id..."

    # Par le HTML de la fiche, jamais par api.poly.pizza qui exige une cle.
    $html = (Invoke-WebRequest -UseBasicParsing -Uri "https://poly.pizza/m/$Id" -TimeoutSec 60).Content

    $file = [regex]::Match($html, 'https://static\.poly\.pizza/[0-9a-fA-F-]+\.glb')
    if (-not $file.Success) { throw "poly.pizza/$Id : aucun .glb sur la fiche." }

    $licence = "inconnue"
    if ($html -match 'CC0 1\.0') { $licence = "CC0 1.0" }
    elseif ($html -match 'CC-BY 4\.0') { $licence = "CC-BY 4.0" }
    elseif ($html -match 'CC-BY 3\.0') { $licence = "CC-BY 3.0" }

    Invoke-WebRequest -UseBasicParsing -Uri $file.Value -OutFile $glb -TimeoutSec 300
    Set-Content -LiteralPath $licenceFile -Value $licence -Encoding utf8

    return [pscustomobject]@{ Path = $glb; Licence = $licence }
}

function Get-AmbientCgLicence {
    # ambientCG ne porte pas la licence sur chaque fiche : elle est une pour tout le site, et c'est
    # la page de documentation qui l'enonce. On la relit quand meme, plutot que de la presumer.
    $page = (Invoke-WebRequest -UseBasicParsing -Uri $manifest.ambientCG.licencePage -TimeoutSec 60).Content

    if ($page -match 'CC0\s*1\.0' -or $page -match 'CC0 1\.0 Universal') { return "CC0 1.0" }
    return "inconnue"
}

function Get-AmbientCgColor {
    param([string]$Id)

    $folder = Join-Path $Cache "ambientcg"
    New-Folder $folder

    $zip = Join-Path $folder "${Id}_1K-JPG.zip"

    if ((-not (Test-Path -LiteralPath $zip)) -or $Force) {
        Write-Host "  telechargement de ambientcg/$Id..."
        Invoke-WebRequest -UseBasicParsing -Uri ($manifest.ambientCG.zip -f $Id) -OutFile $zip -TimeoutSec 600
    }

    # Seule la carte de couleur sort de l'archive. Le jeu complet - normales, rugosite, deplacement,
    # occlusion, plus un .blend - pese cinq a dix fois plus, et le shader triplanaire n'en lit aucune.
    $wanted = $manifest.ambientCG.carte -f $Id
    $archive = [System.IO.Compression.ZipFile]::OpenRead($zip)

    try {
        $entry = $archive.Entries | Where-Object { $_.Name -eq $wanted } | Select-Object -First 1
        if (-not $entry) { throw "ambientcg/$Id : $wanted absent de l'archive." }

        $out = Join-Path $folder $wanted
        [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $out, $true)
        return $out
    }
    finally {
        $archive.Dispose()
    }
}

function Add-Copied {
    param([string]$Role, [string]$Destination, [string]$Auteur, [string]$Licence, [string]$Source, [string]$Page, [string]$Titre)

    $item = Get-Item -LiteralPath $Destination
    [void]$copied.Add([pscustomobject]@{
        Role        = $Role
        Fichier     = $Destination.Substring($Repo.Length + 1).Replace('\', '/')
        Titre       = $Titre
        Auteur      = $Auteur
        Licence     = $Licence
        Source      = $Source
        Page        = $Page
        Octets      = $item.Length
    })
}

function Assert-Roles {
    # Un role mal capitalise ne provoque aucune erreur : il rend simplement le fichier invisible
    # au pont, et l'on cherche longtemps pourquoi un mur reste un cube. Verifie donc ici, contre
    # les seules sources de verite : les materiaux et WeaponType pour l'art, SoundRoles pour le son.
    $arts = @(Get-ChildItem -LiteralPath (Join-Path $Repo "Assets\Art\Materials") -Filter *.mat |
              ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Name) })

    # Les armes n'ont pas de materiau a elles : une epee est un assemblage dont chaque morceau
    # porte le role de sa matiere, partage avec les trois autres armes. Le role qui designe une
    # epee est le nom du type d'arme, et CatalogBuilder.PaintedRoles le lit au meme endroit.
    $weaponFile = Get-Content -Raw -LiteralPath (Join-Path $Repo "Assets\Scripts\Core\Economy\WeaponType.cs")
    $arts += @([regex]::Matches($weaponFile, '(?m)^\s{8}(\w+) = \d') | ForEach-Object { $_.Groups[1].Value })

    $rolesFile = Get-Content -Raw -LiteralPath (Join-Path $Repo "Assets\Scripts\Core\Audio\SoundRoles.cs")
    $sounds = @([regex]::Matches($rolesFile, 'public const string \w+ = "(\w+)"') |
                ForEach-Object { $_.Groups[1].Value })

    $unknown = New-Object System.Collections.ArrayList

    foreach ($entry in $manifest.modeles) {
        if ($arts -cnotcontains $entry.role) { [void]$unknown.Add("modele : $($entry.role)") }
    }

    foreach ($entry in $manifest.sons) {
        if ($sounds -cnotcontains $entry.role) { [void]$unknown.Add("son : $($entry.role)") }
    }

    # Le vocabulaire de l'interface est declare dans UiSkin, qui porte aussi les bordures de
    # decoupe : un role copie sans y figurer serait un fichier que rien n'irait chercher.
    $skinFile = Get-Content -Raw -LiteralPath (Join-Path $Repo "Assets\Scripts\Editor\UiSkin.cs")
    $skins = @([regex]::Matches($skinFile, 'public const string \w+ = "(\w+)"') |
               ForEach-Object { $_.Groups[1].Value })

    foreach ($entry in $manifest.interfaces) {
        if ($skins -cnotcontains $entry.role) { [void]$unknown.Add("interface : $($entry.role)") }
    }

    # Les familles de matiere, declarees dans MaterialFamilies : une texture copiee sous un nom que
    # le montage ne cherche pas resterait un fichier mort dans le depot.
    $famFile = Get-Content -Raw -LiteralPath (Join-Path $Repo "Assets\Scripts\Editor\MaterialFamilies.cs")
    $familles = @([regex]::Matches($famFile, 'public const string \w+ = "(\w+)"') |
                  ForEach-Object { $_.Groups[1].Value })

    foreach ($entry in $manifest.textures) {
        if ($familles -cnotcontains $entry.famille) { [void]$unknown.Add("texture : $($entry.famille)") }
    }

    foreach ($v in $manifest.vides) {
        foreach ($role in $v.roles) {
            if (($arts -cnotcontains $role) -and ($sounds -cnotcontains $role)) {
                [void]$unknown.Add("vide : $role")
            }
        }
    }

    if ($unknown.Count -gt 0) {
        throw "Roles inconnus dans le manifeste (casse comprise) :`r`n  " + ($unknown -join "`r`n  ")
    }

    Write-Output "Roles verifies : $($manifest.modeles.Count) modeles, $($manifest.sons.Count) sons, $($manifest.interfaces.Count) elements d'interface."
}

Write-Output "Cache : $Cache"
New-Folder $Cache
Assert-Roles

# ---------------------------------------------------------------- modeles

Write-Output ""
Write-Output "== Modeles =="

$packsSeen = @{}

foreach ($entry in $manifest.modeles) {
    if ($entry.source -eq "kenney") {
        $pack = $manifest.kenney.packs.($entry.pack)
        $root = Expand-KenneyPack -Pack $entry.pack -Page $pack.page

        if (-not $packsSeen.ContainsKey($entry.pack)) {
            Assert-Licence -What "kenney/$($entry.pack)" -Announced $pack.licence -Found (Get-KenneyLicence -Root $root)
            Copy-Vendored -Root $root -Pack $entry.pack -Into $modelsRoot

            # L'atlas voyage avec ses modeles, dans le dossier du kit : cinq kits nomment leur
            # texture colormap.png, et un dossier commun les ferait toutes se resoudre a la meme.
            foreach ($texture in $pack.textures) {
                $from = Join-Path $root $texture
                if (Test-Path -LiteralPath $from) {
                    $into = Join-Path $modelsRoot "$($entry.pack)\Textures"
                    New-Folder $into
                    Copy-Item -LiteralPath $from -Destination (Join-Path $into (Split-Path -Leaf $texture)) -Force
                }
            }

            $packsSeen[$entry.pack] = $true
        }

        $from = Join-Path $root $entry.fichier
        if (-not (Test-Path -LiteralPath $from)) { throw "$($entry.role) : $($entry.fichier) absent de $($entry.pack)." }

        $into = Join-Path $modelsRoot $entry.pack
        New-Folder $into
        $destination = Join-Path $into ($entry.role + [System.IO.Path]::GetExtension($entry.fichier))
        Copy-Item -LiteralPath $from -Destination $destination -Force

        Add-Copied -Role $entry.role -Destination $destination -Auteur $pack.auteur -Licence $pack.licence `
                   -Source "Kenney" -Page $pack.page -Titre (Split-Path -Leaf $entry.fichier)
    }
    elseif ($entry.source -eq "poly") {
        $model = Get-PolyModel -Id $entry.id
        Assert-Licence -What "poly.pizza/$($entry.id) ($($entry.titre))" -Announced $entry.licence -Found $model.Licence

        $into = Join-Path $modelsRoot $manifest.polyPizza.dossier
        New-Folder $into
        $destination = Join-Path $into "$($entry.role).glb"
        Copy-Item -LiteralPath $model.Path -Destination $destination -Force

        Add-Copied -Role $entry.role -Destination $destination -Auteur $entry.auteur -Licence $entry.licence `
                   -Source "poly.pizza" -Page "https://poly.pizza/m/$($entry.id)" -Titre $entry.titre
    }
    else {
        throw "$($entry.role) : source inconnue « $($entry.source) »."
    }

    Write-Output "  $($entry.role)"
}

# ---------------------------------------------------------------- sons

Write-Output ""
Write-Output "== Sons =="

New-Folder $soundsRoot

foreach ($entry in $manifest.sons) {
    $pack = $manifest.kenney.packs.($entry.pack)
    $root = Expand-KenneyPack -Pack $entry.pack -Page $pack.page

    if (-not $packsSeen.ContainsKey($entry.pack)) {
        Assert-Licence -What "kenney/$($entry.pack)" -Announced $pack.licence -Found (Get-KenneyLicence -Root $root)
        Copy-Vendored -Root $root -Pack $entry.pack -Into $soundsRoot
        $packsSeen[$entry.pack] = $true
    }

    $index = 0
    foreach ($file in $entry.fichiers) {
        $from = Join-Path $root $file
        if (-not (Test-Path -LiteralPath $from)) { throw "$($entry.role) : $file absent de $($entry.pack)." }

        # La convention de SoundDresser : <Role>, puis <Role>1, <Role>2... jusqu'a la premiere absente.
        $name = $entry.role
        if ($index -gt 0) { $name = "$($entry.role)$index" }

        $destination = Join-Path $soundsRoot ($name + [System.IO.Path]::GetExtension($file))
        Copy-Item -LiteralPath $from -Destination $destination -Force

        Add-Copied -Role $name -Destination $destination -Auteur $pack.auteur -Licence $pack.licence `
                   -Source "Kenney" -Page $pack.page -Titre (Split-Path -Leaf $file)
        $index++
    }

    Write-Output "  $($entry.role) ($($entry.fichiers.Count))"
}

# ---------------------------------------------------------------- interface

Write-Output ""
Write-Output "== Interface =="

New-Folder $uiRoot

foreach ($entry in $manifest.interfaces) {
    $pack = $manifest.kenney.packs.($entry.pack)
    $root = Expand-KenneyPack -Pack $entry.pack -Page $pack.page

    if (-not $packsSeen.ContainsKey($entry.pack)) {
        Assert-Licence -What "kenney/$($entry.pack)" -Announced $pack.licence -Found (Get-KenneyLicence -Root $root)
        Copy-Vendored -Root $root -Pack $entry.pack -Into $uiRoot
        $packsSeen[$entry.pack] = $true
    }

    $from = Join-Path $root ($entry.fichier -replace '/', '\')
    if (-not (Test-Path -LiteralPath $from)) { throw "$($entry.role) : $($entry.fichier) absent de $($entry.pack)." }

    # Le nom du fichier devient le role : UiSkin ne cherche que <Role>.png sous son dossier.
    $destination = Join-Path $uiRoot "$($entry.role).png"
    Copy-Item -LiteralPath $from -Destination $destination -Force

    Add-Copied -Role $entry.role -Destination $destination -Auteur $pack.auteur -Licence $pack.licence `
               -Source "Kenney" -Page $pack.page -Titre (Split-Path -Leaf $entry.fichier)

    Write-Output "  $($entry.role)"
}

# ---------------------------------------------------------------- textures

Write-Output ""
Write-Output "== Textures =="

New-Folder $texRoot
Assert-Licence -What "ambientCG" -Announced $manifest.ambientCG.licence -Found (Get-AmbientCgLicence)

foreach ($entry in $manifest.textures) {
    $color = Get-AmbientCgColor -Id $entry.id

    # Le nom du fichier devient la famille : MaterialBuilder ne cherche que <Famille>.jpg.
    $destination = Join-Path $texRoot "$($entry.famille).jpg"
    Copy-Item -LiteralPath $color -Destination $destination -Force

    Add-Copied -Role $entry.famille -Destination $destination -Auteur "ambientCG" -Licence $manifest.ambientCG.licence `
               -Source "ambientCG" -Page "https://ambientcg.com/view?id=$($entry.id)" -Titre $entry.id

    Write-Output "  $($entry.famille) ($($entry.id))"
}

# ---------------------------------------------------------------- credits

function Write-Credits {
    $lines = New-Object System.Collections.ArrayList

    [void]$lines.Add("# Credits des assets")
    [void]$lines.Add("")
    [void]$lines.Add("Produit par ``tools/fetch-assets.ps1`` a partir de ``tools/assets-manifest.json``.")
    [void]$lines.Add("Ne pas modifier a la main : corriger le manifeste et relancer le script.")
    [void]$lines.Add("")
    [void]$lines.Add("Releve le $(Get-Date -Format 'yyyy-MM-dd').")
    [void]$lines.Add("")
    [void]$lines.Add("| Role | Fichier | Origine | Auteur | Licence |")
    [void]$lines.Add("| --- | --- | --- | --- | --- |")

    foreach ($c in ($copied | Sort-Object Role)) {
        [void]$lines.Add("| $($c.Role) | ``$($c.Fichier)`` | [$($c.Titre)]($($c.Page)) ($($c.Source)) | $($c.Auteur) | $($c.Licence) |")
    }

    [void]$lines.Add("")
    [void]$lines.Add("## Roles laisses en primitives")
    [void]$lines.Add("")
    [void]$lines.Add("Nommes ici pour qu'on ne recherche pas deux fois une source qui n'existe pas.")
    [void]$lines.Add("")

    foreach ($v in $manifest.vides) {
        [void]$lines.Add("- **$($v.roles -join ', ')** — $($v.pourquoi)")
    }

    [void]$lines.Add("")
    [void]$lines.Add("## Licences")
    [void]$lines.Add("")
    [void]$lines.Add("- CC0 1.0 : https://creativecommons.org/publicdomain/zero/1.0/")
    [void]$lines.Add("- CC-BY 3.0 : https://creativecommons.org/licenses/by/3.0/")
    [void]$lines.Add("")
    [void]$lines.Add("Le texte integral des licences des packs employes est vendorise sous ``LICENSES/``,")
    [void]$lines.Add("a cote des fichiers concernes.")

    Write-Utf8 -Path (Join-Path $Repo "ASSETS-CREDITS.md") -Text ($lines -join "`r`n")

    # Les memes credits, embarques dans le jeu : la CC-BY exige que l'attribution suive le jeu
    # distribue. Produits d'une seule source, parce que deux listes tenues a part divergent des
    # la premiere correction.
    $embedded = New-Object System.Collections.ArrayList
    [void]$embedded.Add("Donjon — assets tiers")
    [void]$embedded.Add("")

    foreach ($c in ($copied | Sort-Object Auteur, Titre | Group-Object Auteur)) {
        [void]$embedded.Add("$($c.Name)")
        foreach ($item in ($c.Group | Sort-Object Titre -Unique)) {
            [void]$embedded.Add("  - $($item.Titre) — $($item.Licence) — $($item.Page)")
        }
        [void]$embedded.Add("")
    }

    $resources = Join-Path $Repo "Assets\Resources"
    New-Folder $resources
    Write-Utf8 -Path (Join-Path $resources "AssetCredits.txt") -Text ($embedded -join "`r`n")
}

Write-Credits

# ---------------------------------------------------------------- bilan

$total = ($copied | Measure-Object -Property Octets -Sum).Sum
$cc0 = ($copied | Where-Object { $_.Licence -eq "CC0 1.0" }).Count
$ccby = ($copied | Where-Object { $_.Licence -like "CC-BY*" }).Count
$videsCount = 0
foreach ($v in $manifest.vides) { $videsCount += $v.roles.Count }

Write-Output ""
Write-Output "== Bilan =="
Write-Output "  fichiers copies   : $($copied.Count)"
Write-Output "  poids ajoute      : $([math]::Round($total / 1MB, 2)) Mo"
Write-Output "  roles pourvus     : $($manifest.modeles.Count + $manifest.sons.Count) ($($manifest.modeles.Count) modeles, $($manifest.sons.Count) sons)"
Write-Output "  roles laisses vides : $videsCount"
Write-Output "  CC0 / CC-BY       : $cc0 / $ccby"

if ($refused.Count -gt 0) {
    Write-Output ""
    Write-Output "Refuses :"
    foreach ($r in $refused) { Write-Output "  $r" }
}
