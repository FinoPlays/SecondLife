Second Life – Guide
===================

Second Lap and Second Skin in one program.

  • Second Lap: search maps on TrackmaniaExchange (TMX) and convert them
    with Nations Converter 2 for the new Trackmania.
  • Second Skin: convert skins between TMNF, TM2 and TM2020 – including
    custom TMNF 3D models for TM2020.

Version 1.0.1 · by FinoE5 · contains Second Lap 1.2 and Second Skin 2.4.1


1. INSTALLATION
---------------

Run SecondLife-Setup.exe and follow the steps:

  • Page 1: install folder (default: AppData\Local\Programs\Second Life),
    desktop shortcut, Start menu entry, copy NC2 blocks/items.
  • Page 2: optionally the Openplanet plugin "Batch Map Upload" (see section 8).

No admin rights needed. Language and dark mode follow Windows and can be
changed at the top of the setup.

If Second Lap is already installed, Second Life replaces it: your settings
and name cache are kept; the old "Second Lap" shortcut, its "Apps" entry and
its program folder are removed. Your converted maps stay where they are.

Windows may show "Windows protected your PC" for unsigned programs. Click
"More info" > "Run anyway".


2. THE START MENU
-----------------

A short animation plays on start (about 4 seconds): the Second Skin car lands
on the Second Lap road, drives it and draws the Second Life logo. A click or any key skips it.
To turn it off, change splash=on to splash=off in
%APPDATA%\SecondLife\settings.txt.

Then pick what you want to do: "Second Lap" (maps) or
"Second Skin" (skins). Click the card to open the tool.

The arrow at the very top left takes you back to the menu. Both tools stay
open: search results, selections and running conversions are kept while you
switch to the other one.

Language (Deutsch/English) and light/dark can be changed at the top right of
the menu or inside either tool – it applies everywhere. Second Lap also
speaks French; that stays within Second Lap.

When closing, Second Life asks if Second Skin is still working. If Second Lap
is still converting, wait or cancel it there first.


3. SECOND LAP
-------------

Second Lap searches maps on TrackmaniaExchange (TMX), downloads them and
converts them with Nations Converter 2 for the new Trackmania – all in one
window, without downloading each map by hand first.

Old tracks, second lap.


4. FINDING MAPS
---------------

Pick the TMX site at the top (e.g. TMUF-X) and type or paste into the search
field, then press Enter or "Search":

  a) an author or map name. Free text is searched as an author first, then as
     a map name if nothing is found. Use author: "Name" to be explicit.

  b) a TMX link. Works with
       – search links, e.g. https://tmuf.exchange/tracksearch?query=author%3a+%22Name%22
       – single map links (…/trackshow/12345)
       – plain track IDs separated by commas or spaces

The maps appear as cards. Click a card to select or deselect it ("All" /
"None" help). Maps already in the output folder are marked "Already
converted" and not preselected.


5. CONVERTING
-------------

  1. Check the output folder on the right. Default:
     Documents\Trackmania\Maps\Second Lap. Use "Change" to pick another folder.
  2. Set the two switches (see below).
  3. Click the green "Convert … maps" button.

Second Lap downloads each map from TMX, runs the converter in the background and
puts the result in the output folder. Each card shows its progress, the right
side shows the total. "Cancel" stops after the current step, then "Back"
returns to the selection.

The two switches:

  • Validated (medal times)
    The map keeps the author, gold, silver and bronze times of the original and
    counts as validated. You don't have to drive it in the editor first.

  • Directly playable
    The map is saved so Trackmania lets you play it right away – without saving
    it in the editor and without computing shadows. Also ticks "Validated".

Important:
  – These maps have no computed shadows. If you later save a map in the
    editor, the game computes them as usual.
  – The medal times come from the old game. Nobody checked that every map is
    drivable in the new Trackmania and the times are reachable. Test before
    uploading.


6. NC2 ITEMS
------------

Converted maps use the converter's own blocks and items ("NC2"). Without them
Trackmania does not display the maps correctly. The setup copies them by
default. The status bar shows whether they are installed. After a converter
update or if something is missing: Settings (top right) > NC2 blocks and
items > "Copy again".


7. UPDATING THE CONVERTER
-------------------------

Settings > Nations Converter > "Check for updates" looks on GitHub
(bigbang1112/nations-converter) for a newer Nations Converter, asks, and
replaces it. Afterwards click "Copy again" for the NC2 items once.


8. OPENPLANET PLUGIN "BATCH MAP UPLOAD"
---------------------------------------

Uploads all maps from a folder inside Documents\Trackmania\Maps to the Nadeo
servers at once – handy after converting.

Requirements:
  • Openplanet is installed.
  • In Openplanet (F3), Developer > Signature Mode is set to "Developer".
    The plugin is not signed by Openplanet and will not load otherwise.
  • Uploading requires Club access.

It is installed to OpenplanetNext\Plugins\BatchMapUpload.op. The file is also
in the program folder under Openplanet-Plugin\.

Usage:
  1. In game press F3 > Plugins > "Batch Map Upload".
  2. Pick a folder in the dropdown. If a map is open in the editor, the
     dropdown jumps to its folder automatically.
  3. The list shows per map:
       finished             – will be uploaded
       needs validation     – open in editor and drive it
       must be saved        – open in editor and save it
                              (or reconvert with Second Lap "Directly playable")
     In the main menu each such map has an "Open in editor" button.
  4. In the main menu click "Upload". Maps already on Nadeo are skipped.
     "Stop" halts after the current map.

Notes:
  – Uploading only works from the main menu, not from the editor or a map.
  – Nadeo may reject individual maps; the reason is shown in the list.
  – The plugin was made with AI and is therefore not available in the
    official Openplanet plugin manager.


9. SECOND SKIN
--------------

Two choices at the top right:
  TARGET:  TM2020, TMNF or TM2
  CAR:     Old car (Stadium car)  or  New car (CarSport)

  Same car as the skin  -> the paint is kept 1:1
  Other car             -> the paint is converted

Custom TMNF 3D models -> TM2020
  Skins with their own model (e.g. BW / StadiumCar mk II, formula cars,
  road cars from the Carpark) are rebuilt for TM2020: body, wheels and
  suspension all turn and steer. Pick target "TM2020"; such skins show
  "Ready (3D)". Result: "Name (TMNF, 3D).zip" in Models\CarSport.
  Textures are upscaled by AI (Real-ESRGAN) from 1024 to 2048 – about 1–3
  minutes per skin, can be turned off in the settings.

Tabs: "My skins" shows your skins from all three games; "ManiaPark" searches
ManiaPark (name or @author) and converts with one click.

Where things go
  TM2020: Documents\Trackmania\Skins\Models\CarSport
  TMNF:   Documents\Trackmania\Skins\Vehicles\StadiumCar
  TM2:    Documents\ManiaPlanet\Skins\Vehicles\StadiumCar


10. SETTINGS AND FILES
----------------------

In the program folder:
  SecondLife.exe           – the program (menu, Second Lap, Second Skin)
  secondlap.settings.json  – Second Lap settings (folder, language …)
  secondlap.log            – Second Lap error log
  NationsConverterCLI.exe  – Nations Converter 2
  Config\, UserData\       – converter settings and NC2 blocks/items

Also:
  %APPDATA%\SecondLife\settings.txt         – menu language and light/dark
  %LOCALAPPDATA%\SecondLife\secondlife.log  – menu error log
  %LOCALAPPDATA%\SecondSkin\secondskin.log  – Second Skin error log


11. UNINSTALLING
----------------

Windows Settings > Apps > Second Life > Uninstall.
Removes the program folder, shortcuts and the entry. Your converted maps,
skins and the Openplanet plugin are kept (delete the plugin from
OpenplanetNext\Plugins yourself if needed).


12. CREDITS AND LICENSES
------------------------

  • Nations Converter 2 by BigBang1112 (GPL-3.0, see LICENSE.txt)
  • GBX.NET by BigBang1112
  • TrackmaniaExchange (TMX) for search and downloads
  • Plugin upload method after XertroV's "Upload Map to Nadeo"
  • Model packs on ManiaPark: bmx22c & DRUNUB, JustSpeeding;
    skins on ManiaPark (maniapark.com) belong to their authors
  • Car models for the mapping: "trackmania stadium car" and
    "trackmania 2020 carsport" by amogusstrikesback2 (Sketchfab, CC BY 4.0)
  • Real-ESRGAN (realesr-general-x4v3) by Xintao Wang et al. (BSD-3-Clause)

Second Life, Second Lap, Second Skin and the plugin were made with the help
of AI (Claude).
