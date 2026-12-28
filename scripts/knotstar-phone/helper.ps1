# Starts the phone helper. Everything it does is in helper.cs, next to this file.
param([string]$Folder, [int]$Game = 0)     # the launcher says which program the game is, so this closes with it
$ErrorActionPreference = 'Stop'
if (-not $Folder) { $Folder = Split-Path -Parent $MyInvocation.MyCommand.Path }
$Host.UI.RawUI.WindowTitle = 'Phone helper'
Add-Type -Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) 'helper.cs') -ReferencedAssemblies System.Web.Extensions, PresentationCore, WindowsBase, System.Xaml
$new = $false; $one = New-Object System.Threading.Mutex($true, 'KnotStarPhoneHelper', [ref]$new)
if (-not $new) { Write-Host 'The phone helper is already running.'; Start-Sleep 3; exit }
Write-Host 'The phone helper is running. The two art apps on the in-game phone need it to go online.'
Write-Host 'It talks to e621.net only. Close this window to stop it. It stops by itself 10 minutes after the game.'
$h = New-Object PhoneArt.Helper $Folder
$h.Print()
try { $h.Run(600, $Game) } finally { $h.Stop(); $h.Clean(); $one.ReleaseMutex() }
