# Multiplayer archive (2026-12-04)

Photon PUN 2 multiplayer was cut out of the game on 2026-12-04 (the developer: multiplayer is
not available in the demo and will be redone later). This folder holds the old code so the redo
can start from it; it is outside Assets, so Unity does not compile it.

- *.cs - NAV.Network scripts (NetworkSession, NetworkGameManager, NetworkAvatar, *Sync, mirror),
  Editor/NetworkSetup.cs, UI/MultiplayerMenuUIController.cs; metas kept for their GUIDs.
- NetworkPlayer.prefab - was in Assets/NAV/Resources.
- Removed with them: Assets/Photon (PUN 2.x package), the 'Network' GameObject of
  WorldGenTest.unity, MultiplayerMenuUIController on MainMenuUI, PUN scripting defines.
- Kept in the game: the interfaces Gameplay uses for multiplayer (IItemPickupNetwork,
  IResourceNodeNetwork, IEquipmentView, ChatChannel, MapExplorers, Creature/CreaturePopulation
  hooks) - they work without a network.
- The old Photon AppId lives in git history: disable it in the Photon dashboard; a redo gets a
  new AppId that is not committed to a public repository.

