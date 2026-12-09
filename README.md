# Yoda's Tweaks and Fixes

Application restart required after enabling this mod! <br/>
Can be added/removed from ongoing saves.

### Fixes
* Spirit Animal generates Leisure when performing any Playing actions or interactions with Disciples.
* Artifact Crafting message is not removed when the Artifact is hauled
* Outers search for training Dummies more diligently. 
* Tier 9+ clothing is ignored when mindful dressing is active.
* Ingame Copy function (see Hotkeys) places the selected building and material in your hand. 
* ESC -> Difficulty -> Environment; shows the correct map seed
* Universe Storage shows items after opening
* Universe Storage search is case-insensitive
* Mindful dressing now clothes naked disciples
* Disciples which cannot do adventures, due to pending Tribulation, are no longer selectable for adventures
* Fix rare case where posessed or converted npc would still leave the map and sect
* Sub spirit attachment correctly account for the cultivators and items element

### UI Improvements 
* Many Windows have their Input fields automatically focused
* Searching case-insensitive (Manual pavillion, Universe, Search Panel) 
* Manual Pavillion and Mini-Universe perform the search while typing 
* Items in Mini-Universe can be removed via shift+click (all), ctrl+click (10), alt+click (1)
* On Adventures with a single Disciple, interactions will skip the character selection prompt
* Animal thoughts now sorted by Type → Level → Name. Memorized shards use a bold font
* Removed two second lockdown of disciple after returning from adventure
* Mentor teach allows up to 30 manuals in one go (vanilla: 10)
* Branch dropdown for disciples
* Adventure repeat can be removed via Ctrl-Click on the recall button
* Map had many texts slightly adjusted to be better readable
* Multiple NPC can be selected when ordering to eat a consumable
* NPC selection when eating Enlightening Pills shows unenlightened tame animals
* Roaming tame Animals are marked when assigning a pasture
* Spell/Miracle area of NPCs is now bigger
* Thought shards window of Yaogiu is now big enough to display all effects
* An alert is shown once shapeshifting tribulation has 100 seconds left
* Press Shift+T with a disciple selected to instruct their mentor to teach

### Default Features
* **Handworking Station Priority** <br/> 
Handworking is performed at the same priority as Stonecutting while respecting the priority setting on the workbench. 
* **Smarter Dressers*** <br/> 
Mindful Dressers seek out additional items:
<br/> Outers equip Handkerchiefs, Bells and Talismans such as SpiritTravel, Cleansing, Agility...
<br/> Xiandao will equip Scented Sachets and Dice
* **Flag NPC with Manual** <br/> 
In the Search Panel, NPC's which still carry a Friendship manual have (秘籍) added to their name
* **Smarter Bedroom Selection** <br/> 
Workers prefer beds in rooms with multiple beds and vice versa. Rooms with a single bed will be named after their residents.
* **Reactive Disciples** *<br/> 
Many resumable Actvities (leisure, cultivation, hauling etc.) immediately abort when receiving orders like equip, eat, talk or miracles<br/>
* **Miracle Overview**<br/>
Bottom left you find an additional Miracle button <br/>
All learned miracles can be searched and cast directly from this window. <br/>
Never scramble to find the right inner for your remolding or refinement ever again.
* **Rightclick Support** *<br/> 
- Assign Beds/Cushions/Altars
- Talk to visitors
- Equip Items
- Learn from Manual Pavillions
* **Meditation and Cultivation Tweaks** *<br/>
Meditation now counts for Spirit Root Sympathy. <br/>
Meditation is cancelled upon dropping to 50 Mental State or less <br/>
Inners on a balanced cultivation plan maintain at least 50 mental state via leisure.<br/>
Inners cultivate up to their bottleneck; afterwards, they switch to practice for XP and Qi-regen. <br/> 
Meditation is automatically be used when available. <br/>
**Elysium Compatible**: This logic is naturally bypassed if the Disciple is managed by Elysium

*= Can be disabled in Mod settings

### Optional Features
Following Features must be enabled in the MLL menu (Esc => MLL)

* **Auto Pause on Load**
* **Guard Disabled for Mentors** 
* **One Click Interrogate Extended** <br/>
  Almost identical to the [original](https://steamcommunity.com/sharedfiles/filedetails/?id=2856326732&searchtext=Interrogate) Mod.
  <br/>Interrogation includes all NPCs known to the player.
* **Brighter Daylight** <br/>
  Days are brighter, creating a stronger contrast between day and night.
* **Smelt after Transcribe** <br/>
  Manuals are consumed on successful transcription.
* **Remove Map Fog** <br/>
  Remove Fog on home and adventure Maps.
* **Map Wide Branch Area** <br/>
  Branch area bonus is applied to their respective disciples at all time.<br/> One such area per branch must exist on the map for this to work.
* **Recruit without Priorities** <br/>
  Freshly accepted Disciples start with no work priorities and have hard working enabled.
* **Animal Autothink** <br/>
  Define which thought shards an animal should use. <br/>
  Thinking, memorizing, studying and forming thoughts are handled automatically.
* **Immortal Save/Load** 
* **Show next policy event time** 
* **Auto Toggle Talisman**<br/>
Entering Breakthrough, Cultivation, Adventures or Fights will enable appropiate Talismans. 
* **No Click Social** <br/>
  Talking to an NPC instantly maxes favour and interrogates about all known NPC. 
  Add "Drop Manual" button directly to the talk menu. 
  Visitors have mood improvements as if five panacea were cast on them
* **Simulate Attainment Gear on XP consumption** <br/>
  XP consumption is reduced as if negative Attainment gear on the map were equipped. <br/> Just put your heavenshrouding Talisman on a display and never worry about (un-)equipping it again

### Harmony warning 
If an outdated Harmony has been loaded you will see a warning dialog. <br/>
Using an outdated Harmony version can lead to loss of progress. <br/>
This mod is not the cause of this, it only warns you about the conflict. <br/>
Either disable the mod that provides an outdated harmony version, or delete the harmony file of the conflicting mod manually (not recommended). <br/>
Most commonly this is caused by [SkillLevelInRecruitment](https://steamcommunity.com/sharedfiles/filedetails/?id=2364620535) providing an outdated harmony version. <br/>
I recommend using [Iguanas Overhaul](https://github.com/iguanacore/iguana_acs_functions/) instead. <br/>
If the warning message opened this page for you, the steam-workshop link of the offending Mod has been copied to your clipboard <br/>

### License
Licensed under the [Creative Commons Attribution 4.0 International Public License](https://creativecommons.org/licenses/by/4.0/) <br/>
You may Share and Adapt this work as long as credit to the original author is given
