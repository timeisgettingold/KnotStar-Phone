@echo off
start "Phone helper" /min powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0helper.ps1"
