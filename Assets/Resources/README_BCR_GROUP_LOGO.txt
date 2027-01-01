# Official BCR Group logo asset

The exact owner-supplied root image `bcr logo.png` is mirrored into this Unity Resources folder as:

`Assets/Resources/BCRGroupLogo.png`

The Unity asset is the same Git blob as the root source image (no redraw, crop, recolour or recompression). Runtime loading uses `Resources.Load<Texture2D>("BCRGroupLogo")`.

Keep the root source image and Unity runtime copy byte-identical when updating the official crest.
