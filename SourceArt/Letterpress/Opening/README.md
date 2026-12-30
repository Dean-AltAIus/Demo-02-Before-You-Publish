# Before You Publish logo

The three editable relief meshes live in Assets/Demo02/Art/UI. The book and leaves use AureateCrest. The letter outlines and ruby divider use AureateLettering and AureateRuby. The title prefab references all three through its two NativeTitleOrnament components. Each one exposes a scale adjustment. Its original Heading remains the readable title and supplies text when a different string is selected.

The dedicated ImageGen study is bound to AureateLogo. Its SHA256 is e0c80cdb6a0db828b528d7b49a18060f407a64f17127a134802457092348a49f. The original study remains in the local authoring folder. All visible shapes are authored geometry. No study, atlas or screenshot is required to render this lettering.

## Editing

Edit the contours, edge profiles and colours in Inscription.py and Crest.py. Run them with Python 3.13, fontTools, NumPy and Shapely 2.1. They produce Lettering.bin, Ruby.bin and Crest.bin beside these scripts. These intermediate files stay local. To import an alternative use ImportStudy.cs.txt with the Unity Editor C# bridge from the project root in Edit Mode. It writes separate numbered study assets and cannot overwrite the bound meshes. Assign a study deliberately to the corresponding field on the title prefab after inspection. Preserve manual overrides.

Inspect the title at 1280 x 720, 1920 x 1080 and 3840 x 2160. Check the enlarged heading, a return from Settings and the saved state outside Play Mode. Keep the bookmark above the title, the ruby clear of the subtitle and the menu layout untouched.
