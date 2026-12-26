# Storybook Mod Menu for DICEOMANCER

> DICEOMANCER-styled Mod Manager, MCM Config UI, and built-in GitHub Mod Downloader (Main Menu button & F8).

[![Release](https://github.com/nonfriedchips/ModTheDice-ModMenu/actions/workflows/release.yml/badge.svg)](https://github.com/nonfriedchips/ModTheDice-ModMenu/actions/workflows/release.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-amber.svg)](LICENSE)

## 安装方式 (Installation)

### 方式一：游戏内一键安装（推荐）
1. 确保已通过 [**ModTheDice**](https://github.com/nonfriedchips/ModTheDice) 安装模组加载器与 ModMenu。
2. 在游戏内打开 **模组工坊 (F8)** -> 点击右上角 **「+ GitHub安装」**。
3. 粘贴本仓库链接即可一键下载安装：
```text
https://github.com/nonfriedchips/ModTheDice-ModMenu
```
或在控制台 (F9) 执行：
```text
install_mod nonfriedchips/ModTheDice-ModMenu
```

### 方式二：手动安装
1. 前往 [Releases](https://github.com/nonfriedchips/ModTheDice-ModMenu/releases) 下载最新的 ModMenu-v*.zip。
2. 解压至 <DICEOMANCER>/Mods/ 目录，确保目录结构为 Mods/ModMenu/mod_manifest.json。

## 从源码构建 (Build from Source)

```powershell
.\scripts\package.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\DICEOMANCER"
```
