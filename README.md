# Demo-02-Before-You-Publish

A playable offline campus simulation about university marking and assessment design, authored in Unity 6000.0.71f1 with Universal Render Pipeline 17.0.4.

Inspect fictional source material and student work, record marks and your own reasons, revise the task and rubric, retest, and request review of the exact versions. Review, publication and an accountable hold are separate decisions. Authored replies support the local demonstration; they do not interpret arbitrary prose or provide live AI evaluation.

## Open and play

Open this project from Unity Hub and load `Assets/Demo02/Scenes/BeforeYouPublish_Campus.unity`. Enter Play Mode for the title and practice options. Choose **Watch walkthrough** to open the briefing for the isolated synthetic demonstration. Its controls support pause, restart and return to the preceding practice session.

- Arrow keys move; hold the right mouse button to look; E inspects a nearby station.
- Tab opens direct routes in the world and moves focus within interfaces. Shift+Tab reverses focus. Enter or Space activates a focused action.
- Escape returns or pauses. Native text fields retain their drafts; use the displayed submit action to send multiline text.
- Settings include text scaling, reduced motion, silent mode and high contrast. Direct routes reach the same station commands without travel precision.

The title uses an editable book-and-laurel plaque, a vertical menu and a saved view of the reviewer workroom. The default gameplay HUD uses compact corner controls, a persistent Leena dock and bounded panels. Its editable style is `Assets/Demo02/Settings/Presentation/CompactGameUi.asset`; enlarged text uses a separate reflow. The campus, characters, station props, cameras, lights and native UI are saved and editable outside Play Mode.

## Edit and validate

First-party scenes, prefabs, settings and scripts are under `Assets/Demo02`. Editable Blender sources and export tools are under `SourceArt/Demo02`. Keep manual edits and prefab overrides; authoring tools use explicit bounded operations. Historical construction scripts are not a safe way to regenerate the entire accepted scene.

Read [integrated acceptance](Docs/AI/IntegratedAcceptance.md), [project context](Docs/AI/UnityProjectContext.md), [presenter operation](Docs/AI/PresenterWalkthrough.md), [production sources](Docs/AI/Task5EditableProductionSources.md), [NPC sources](Docs/AI/NPCInteractionSources.md) and [integration preparation](Docs/AI/IntegrationPreparation.md). The acceptance record identifies tested conditions and limits; source inspection and test counts alone do not establish visual or performance acceptance.

Development uses `dev`; `main` is preserved. Do not trigger GitHub-hosted builds or dispatch build workflows. Dean has directed that no further local player builds are needed for this buildout; remaining validation uses the Editor.

The private developer reference pack, reviewer oracles, machine-specific validation receipts, credentials and participant data are excluded from public source. AI/SIE transport is disconnected, with blank endpoint and identity slots. The installed Unity MCP package is an Editor authoring tool, not the simulation's AI integration.

## Local Windows build

For a separately authorised local build, open the project in Unity 6000.0.71f1 with Windows Build Support and let Package Manager resolve the locked dependencies. In File > Build Profiles, select Windows x86-64, confirm that BeforeYouPublish_Campus is the only enabled scene and choose Build into a new folder outside the checkout. The optional MCP Roslyn compiler plug-ins are for editor tooling only.

## Campus audio

ChatGPT Sound, 29 December 2026. The soundstage prefab in CourtyardFinish uses the edited 48 kHz files under Assets/Demo02/Audio/Campus.

* Quadrangle.wav is a stereo courtyard bed with a three second equal power loop crossfade. Sparrows.wav and Blackbird.wav are occasional calls.
* Limestone1.wav through Limestone6.wav are mono step variations tied to distance travelled.
* Folio.wav and Page.wav accompany documents. Nib.wav, Close.wav, Latch.wav and Select.wav cover writing, closing, archive access and control focus.

The one shots are trimmed and faded. The page turn starts 445 ms earlier after trimming silence. Four of the six limestone steps have individual gain adjustments between -1.9 and +0.7 dB to balance their attacks. Channel levels and stride can be adjusted on CampusSoundstage. Master volume and silent mode apply to the whole mix.

## Music

ChatGPT Sound, 30 December 2026. Original instrumental recordings for this demo. The saved soundstage uses the following stereo files in `Assets/Demo02/Audio/Study`.

* **First Light** (`FirstLight.wav`) plays on the title and its submenus. The 60.8 second chamber theme has a softened entry and tail. A pause between performances lets the courtyard come through. Starting practice or the walkthrough fades it out.
* **Afterword** (`Afterword.wav`) is a 10.25 second closing excerpt from the same recording, with a separate fade and gain. It plays when the debrief opens and carries no approval or scoring meaning.

## Study sound and Foley

ChatGPT Sound, 30 December 2026. The same Study directory contains these edited 48 kHz recordings.

* **Reading Room** (`ReadingRoom.wav`) is a 28 second stereo interior with a four second equal-power overlap. It crossfades with Quadrangle as the player enters the teaching spaces.
* **Library steps** (`Parquet1.wav` to `Parquet8.wav`) are individually cut, downmixed and levelled wood floor contacts. The courtyard keeps the six limestone takes.
* **Writing desk** (`Key1.wav` to `Key5.wav`, `PenClick.wav`) contains short mono taps cut from the same recording. Key taps vary with text changes. Pen clicks punctuate other panel changes.
* **Register stamp** (`Record.wav`) is a single trimmed and levelled mono impression for a displayed receipt. The stamp conveys recording only.
* **Leena** (`CoachChime.wav`) is a stereo two-note cue for opening the coach. Silence after the decay was trimmed. All dialogue remains text.

All cues remain optional. Master and silent mode cover the full mix. The soundstage prefab exposes the existing courtyard, birds, shoes, desk and interface channels plus Music, Interior, Paper and Coach. Paper follows the module lead taking and returning the packet. DuckLevel controls temporary attenuation behind close actions. Long Study clips use in-memory Vorbis and short one-shots use PCM. Source editing parameters are in `SourceArt/Demo02/Tools/prepare_study_audio.py`. The playable clips are saved with their import settings. No generator or online connection is required to play.
ChatGPT Sound, 30 December 2026. **Loose pages** (LeafTurn1.wav, LeafTurn2.wav and LeafTurn3.wav in the Study folder) uses three separate textbook movements, trimmed, downmixed, faded and levelled for inspecting individual studio passages.
