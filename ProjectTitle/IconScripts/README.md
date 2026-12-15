# Gold glyph icons (Skills tab)

`GlyphIcons.cs` draws the skill icons and the shared perk icons (Assets/NAV/Art/Icons/Skills/Glyph_*.png): 128 px,
transparent, gold gradient, dark outline. Not part of the Unity project - run it with PowerShell (Windows, System.Drawing):

```powershell
Add-Type -Path ProjectTitle\IconScripts\GlyphIcons.cs -ReferencedAssemblies System.Drawing
[GlyphIcons]::Make("Sword", "Assets\NAV\Art\Icons\Skills")
```

Shapes: Sword Dagger Mace Spear Axe Bow Fist Shield Logs Pickaxe Boot JumpUp Eye Waves (skills) and Chevrons Bolt Reach
Hourglass Armor Heart Regen Footprints Arrow Ward (perks by stat). Placeholders until painted icons exist.
