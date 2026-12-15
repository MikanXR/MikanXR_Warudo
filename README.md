# MikanXR Warudo Plugin

A [Warudo](https://warudo.app) plugin mod for [MikanXR](https://github.com/MikanXR/MikanXR), the counterpart of the [VNyan plugin](https://github.com/MikanXR/MikanXR_VNyan). It mirrors a running MikanXR editor into the Warudo scene: the editor's stages, anchors, stencils and cameras appear under a MikanXR root. Each Mikan camera renders Warudo's content with the editor's calibrated lens, cuts the character out behind the editor's stencils, catches its shadow on them, and publishes color, depth and shadow buffers to the editor over Spout.

The mod compiles the [MikanXR Unity package](https://github.com/MikanXR/MikanXR_Unity)'s runtime from source, less the two folders a Warudo mod cannot carry (`Bindings/Native` uses P/Invoke and `Scripts/FileSystem` uses `System.IO`), and publishes through the KlakSpout Warudo already loads.

## Layout

- `Assets/MikanXR/`: the mod folder. Everything in it is compiled from source into the `.warudo` file.
	- `Plugin/`: the Warudo side (the plugin, the MikanXR and stage anchor assets, the nodes, the settings provider, the avatar tracker and the shader source)
	- `Runtime/` and `Shaders/`: the package's runtime and shaders, copied by `SyncMikanRuntime.bat` and gitignored
- `Assets/HostAssemblies/`: Warudo assemblies the mod compiles against but does not ship, copied by `CopyHostAssemblies.bat` (gitignored). The mod references `Klak.Spout.Runtime` at compile time and binds to the copy Warudo already loads.
- `Assets/Editor/ModBatchBuild.cs`: the command line entry point for Warudo > Build Mod
- `Assets/ExportSettings.asset`: the export profile (mod folder `Assets/MikanXR`, output folder `Mod/`)
- `Tools/package_release.py`: packages the built mod as the release zip (see Releasing)
- `Tools/Automation/`: the Warudo automation channel, a development tool (see below)

## Setup

Requirements: Unity 2021.3.45f2 exactly, Git, Warudo installed, and a MikanXR_Unity checkout.

```bat
CopyHostAssemblies.bat "D:\Program Files (x86)\Steam\steamapps\common\Warudo"
SyncMikanRuntime.bat D:\Github\git-MikanXR\MikanXR_Unity\Packages\com.mikanxr.unity
```

`SyncMikanRuntime.bat` defaults to `MIKAN_UNITY_PACKAGE`, then a `git-MikanXR\MikanXR_Unity` checkout two folders up, and records the package commit it copied in `Assets/MikanXR/Runtime/source.txt`. Run it again whenever the package changes.

The mod tool is pinned in `Packages/manifest.json` to a commit on the `upm/latest` branch of `HakuyaLabs/Warudo-Mod-Tool` ("Publish meta UPM latest from 0.15.2.2"). The plain version tags such as `0.15.2.2` hold the source layout without folder `.meta` files and do not import as a package. To move to a newer SDK, pin the matching "Publish meta UPM latest" commit and delete `Library` so the project reimports cleanly.

## Building

```bat
"C:\Program Files\Unity\Hub\Editor\2021.3.45f2\Editor\Unity.exe" -projectPath . -executeMethod ModBatchBuild.Build -logFile build.log
```

This writes `Mod\MikanXR.warudo` and exits with code 0, or 1 when the file was not written. The export profile in `Assets/ExportSettings.asset` names its folders relative to the project (`Assets/MikanXR` and `Mod`), which the mod tools resolve against the project folder, so a checkout anywhere builds. Picking a folder in the profile's browse dialog writes an absolute path back, so trim it to the relative form before committing. Run it without `-batchmode` and with the project closed in any other editor. The mod tools log "Build Result: Success" even when writing the file throws, so the exit code checks for the file instead.

If the build fails with "the mod tools settings are not present", the `Library` folder's asset search index is stale. The zip's prebuilt `Library` had this, and swapping the mod tool package in place can cause it. Delete `Library` and let the project reimport.

## Installing

Copy `Mod\MikanXR.warudo` into `Warudo_Data\StreamingAssets\Plugins` under the Warudo install. A running Warudo reloads a plugin when its file is replaced, and keeps the MikanXR assets already in the scene.

## Releasing

A release is one zip, `MikanXR_Warudo_<version>.zip`, attached to the GitHub release tagged `v<version>`. It holds `MikanXR.warudo` and a `plugin.json` at its root, the manifest the [MikanXR launcher](https://github.com/MikanXR/MikanLauncher) reads to install the mod into Warudo. The mod is built on a development machine, since the build needs the Unity editor and Warudo's own assemblies, so there is no build workflow and the release is published from the checkout:

1. Set `Version` in `Assets/MikanXR/Plugin/MikanXRPlugin.cs`, sync the runtime if the Unity package changed, and build the mod.
2. Run `python Tools\package_release.py`. It writes the zip to `Build\` and refuses a mod file whose compiled version differs from the source's, or that is older than a file under `Assets/MikanXR`.
3. Commit, then tag that commit `v<version>` and push both. The tag must match the version compiled into the mod, which the script reads back out of the mod file.
4. Run `python Tools\package_release.py --publish`. It checks that the working tree is clean and that the tag is on the checked out commit and on origin, then drafts the release with the zip attached through `gh`.
5. Read the draft on the releases page and publish it.

## Using

Add the **MikanXR** asset to a Warudo scene. It connects to the editor on this machine as client `Warudo`, and its status line shows the connection. Its transform is where the Mikan world sits, so Warudo's gizmo places it, and its settings save with the Warudo scene:

- **Connection:** the editor's host and port (blank for this machine and 8080), and a Reconnect button
- **World Scale:** Warudo units per Mikan meter, 10 by default, since Warudo characters are human sized and the editor's scenes are tabletop sized
- **Rendering:** stencil knockouts, shadows on the stencils, the depth buffer, the shadow strength, and which of Warudo's content the Mikan cameras render (characters, props, environment, screens). Warudo's UI, gizmos and per-camera layers never render.
- **Helpers:** the camera frustums, stencil previews and light cones in Warudo's own view
- **Lighting:** whether the editor's light environment and DMX spot lights light the scene, their intensity, and whether Warudo's own directional lights are hidden from the Mikan cameras

To place a stage, add a **MikanXR Stage Anchor** asset and pick the stage from the editor's stages. While the anchor exists, the stage sits where the anchor is and follows its gizmo, and the editor's own transform for that stage is ignored. Removing the anchor hands the stage back to the editor.

A Mikan camera's renders are lit by the lighting probe of the editor scene shot through that camera, as the scene's ambient and a key light, while Warudo's own view keeps Warudo's lighting. The editor keeps one probe per scene, and the scene names its camera and its probe. A camera uses the current scene's probe first, and a camera no scene with a probe is shot through renders under Warudo's lighting alone. Warudo's directional light still lights the character beside the captured key light, so with a capture in place turn on Hide Warudo Directional Lights to leave the key light as the only sun in the Mikan renders.

In the editor, the compositor that should carry Warudo's character uses `unity_client_shadow_graph.compgraph` with a client texture source named `Warudo`, the client id.

Blueprint nodes, under MikanXR:

- **On MikanXR Connected** and **On MikanXR Disconnected**
- **On MikanXR Scene Changed**, with the scene id and name, which fires when the editor's current scene changes and once on connect
- **Get MikanXR Scene**, with the current scene id, name, and whether the client is connected

To move the character per scene, wire On MikanXR Scene Changed into a node that branches on the scene name and loads that scene's character position.

The client works in both of Warudo's render pipelines. Switching the pipeline restarts it, so its cameras and stencil materials come back for the new one. In URP mode:

- The Mikan cameras render from inside URP's own render loop, through `UniversalRenderPipeline.RenderSingleCamera`, since `Camera.Render` draws nothing there.
- The stencils catch the shadow of the main light only, which during a Mikan render is the captured key light when there is one. The shadow distance and cascades are Warudo's URP settings.
- The depth buffer comes from URP's depth texture. Warudo's SSAO makes URP fill that in a depth prepass, so it holds the materials that have a depth pass, and not the stencils.
- A character loaded before the switch keeps materials built for the built-in pipeline, which URP does not draw, in Warudo's own view as well. Load the character again after switching.
- The URP form of the shadow catcher lives in `Assets/MikanXR/ShadersURP`. Its pass carries no LightMode tag: the mod project builds under the built-in pipeline, whose shader stripping removes every pass tagged for a scriptable pipeline.

## Recording

When the editor records a take, the mod adds each character's performance to it, and the MikanXR_Blender add-on rebuilds the character in the shot. Nothing is set up in Warudo: every character of the open scene records while the MikanXR asset is connected. The Unity package's README describes what a recording holds and how it runs.

- What records: each character's bones and blend shapes, sampled each time the Mikan camera of the shot renders, and the character's place in that camera's stage. A character is named by its asset name.
- Which characters: every enabled Character asset. A character that is disabled, removed, or loading another model leaves the recording, and one that appears joins it within half a second.
- The model: a character picked from Warudo's Characters folder as a `.vrm` file sends that file with the take. Its source reads `character://data/Characters/<file>.vrm`, which is `Warudo_Data\StreamingAssets\Characters\<file>.vrm`.

The mod puts the package's `MikanRecordableAvatar` on the character's main transform, the object UniVRM made as the model's root, which Warudo names `Root`. The transforms under it are the model's own nodes, and the two objects Warudo puts above it (`Character Parent` and `Character Root`) carry the character's placement and scale.

Limits:

- A character mod (`.warudo`) and a workshop character have no model file a renderer can read. Their poses record, and the add-on skips them.
- Warudo loads a VRM 1.0 file whose bones are rotated at rest through a copy it normalizes first. The recorded bones are then the copy's, while the file sent with the take is the original. This case has not been checked in Blender.
- The model file is read whole into memory when the character loads, to take its hash, and again when a recording uploads.
- The log line `[MikanXR] character '<name>' records ...` in `Player.log` names the joint count and the model path of each character.

## Automation

`Tools/Automation` is a loopback TCP command channel inside Warudo, run from Warudo's Playground, for testing the mod without driving Warudo's UI by hand. It reads and writes any field, creates and edits assets and blueprints, presses their buttons, saves the scene, switches the render pipeline and takes screenshots. Anything that can reach the port controls Warudo, so do not leave it installed in a Warudo you stream with.

```bat
Tools\Automation\install.bat
python Tools\Automation\warudo_automate.py "app info" "warudo asset create MikanXR" "warudo asset get MikanXR Status"
```

`Tools/Automation/automation.md` is the command reference.

## Mod restrictions

The mod tools check the compiled mod at export against `ModToolsSecurityRestrictions.asset`: no `System.IO`, `System.Reflection`, `System.Runtime.InteropServices` or P/Invoke. The check is by IL member reference, so it also rejects members declared on reflection types even when called through `System.Type`, such as `typeof(T).Name`. MikanXR_Unity's edit mode test holds the package runtime to these rules. `System.Security.Cryptography` and `UnityEngine.Networking` pass the check, and a `UnityWebRequest` to a `file://` address reads a file at run time, which is how the mod hashes and uploads a character's model. Warudo 0.15.1 loads mods built with the 0.15.2 tools, which only works for members both versions have: the mod compiles against the 0.15.2 sources, so `CharacterAsset.GameObjectLoaded`, which 0.15.1 lacks, stays unused.

Mods cannot ship DLLs, asmdefs, ScriptableObjects or Resources folders. The mod loads its shaders by path through `ModHost.Assets`, and the KlakSpout resources come from Warudo's own copy.
