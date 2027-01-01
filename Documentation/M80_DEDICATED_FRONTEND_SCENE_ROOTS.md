# M80 — Dedicated front-end scene controller roots

## Scope

M80 makes the existing front-end controller placement explicit in the four serialized Unity scenes. It does not replace the native uGUI presenters or change the match bootstrap path.

## Scene changes

The following scene assets were updated:

- `Assets/Scenes/IPLLegends_MainMenu.unity`
- `Assets/Scenes/IPLLegends_FranchiseHub.unity`
- `Assets/Scenes/IPLLegends_TeamSelection.unity`
- `Assets/Scenes/IPLLegends_MatchSetup.unity`

Each scene previously serialized its `FrontEndSceneController` MonoBehaviour on the `StadiumGround_Blockout` GameObject. The component is now on a dedicated root GameObject named `FrontEndSceneController`, with its own Transform and a single script component. The old component reference was removed from the stadium-ground object. Existing scene GUIDs and Build Settings entries were not changed.

The presenter lifecycle remains the same: the scene controller is found by the runtime front-end presenter and disabled for that screen, preventing the legacy IMGUI controller from competing with the native screen. This preserves the existing Main Menu, Franchise Hub, Team Selection and Match Setup navigation/services.

## Tests

Added `Tests/EditMode/FrontEndSceneControllerHierarchyTests.cs`. It checks all four scene assets, the single controller script reference, dedicated root identity, and removal of the old stadium-ground component attachment.

These tests are authored only. They have not been executed in Unity.

## Explicit validation boundary

- GitHub scene source and commit contents can be verified remotely.
- Unity Editor scene import, C# compilation, EditMode execution and Play Mode navigation have not been run.
- Canvas/EventSystem objects are still created by the existing runtime presenters; M80 does not claim that the complete UI hierarchy is serialized into the scenes.
- Android device testing and APK production remain outstanding.
