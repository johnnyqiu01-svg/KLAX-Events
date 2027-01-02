param([string]$game='E:\steam\steamapps\common\Mini Airways')
$ErrorActionPreference='Stop'
$managed=Join-Path $game 'MiniAirways_Data\Managed'
foreach ($dependency in @('MiniAirways_Data\Managed\Assembly-CSharp.dll','BepInEx\core\BepInEx.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $game $dependency) -PathType Leaf)) {
        throw "Missing $dependency in $game. Building KLAX Events requires the Windows mod_feat branch. For the public game, load KLAX.cm1 directly."
    }
}
$refs='mscorlib','netstandard','System','System.Core','DOTween','FMODUnity','Assembly-CSharp','UnityEngine','UnityEngine.CoreModule','UnityEngine.TextRenderingModule','UnityEngine.IMGUIModule','UnityEngine.InputLegacyModule','Unity.TextMeshPro','UnityEngine.UI','UnityEngine.Physics2DModule','UnityEngine.AudioModule','UnityEngine.UIModule','Unity.Localization','Unity.ResourceManager','com.rlabrecque.steamworks.net'
$flags=@('/noconfig','/nologo','/codepage:65001','/target:library','/nostdlib+','/optimize+',"/reference:$game\BepInEx\core\BepInEx.dll")
foreach($ref in $refs){ $flags+="/reference:$managed\$ref.dll" }
$output=Join-Path $PSScriptRoot 'KLAXEvents.dll'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" @flags "/out:$output" "$PSScriptRoot\Ui.cs" "$PSScriptRoot\Controls.cs" "$PSScriptRoot\Plugin.cs" "$PSScriptRoot\Dispatch.cs" "$PSScriptRoot\Formation.cs" "$PSScriptRoot\Scope.cs" "$PSScriptRoot\Deck.cs" "$PSScriptRoot\Crew.cs" "$PSScriptRoot\Station.cs" "$PSScriptRoot\SteamLink.cs" "$PSScriptRoot\Wire.cs" "$PSScriptRoot\Words.cs" "$PSScriptRoot\Radar.cs" "$PSScriptRoot\Extra.cs" "$PSScriptRoot\Room.cs" "$PSScriptRoot\Phrases.cs" "/reference:$game\BepInEx\core\0Harmony.dll" "$PSScriptRoot\Five.cs" "$PSScriptRoot\Special.cs" "$PSScriptRoot\Shared.cs" "$PSScriptRoot\Fixes.cs" "$PSScriptRoot\Panel.cs" "$PSScriptRoot\Locale5.cs" "$PSScriptRoot\Separation.cs" "$PSScriptRoot\Pacing.cs" "$PSScriptRoot\Polish.cs" "$PSScriptRoot\Privacy.cs" "$PSScriptRoot\Signals.cs" "$PSScriptRoot\Six.cs" "$PSScriptRoot\Reports.cs" "$PSScriptRoot\Locale6.cs" "$PSScriptRoot\Seven.cs" "$PSScriptRoot\Locale7.cs" "$PSScriptRoot\Native.cs" "$PSScriptRoot\Candidate.cs" "$PSScriptRoot\Eight.cs" "$PSScriptRoot\Clarity.cs" "$PSScriptRoot\Stability.cs"
if($LASTEXITCODE){ throw 'Compilation failed' }
