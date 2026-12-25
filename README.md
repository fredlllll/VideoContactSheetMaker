# VideoContactSheetMaker
Video Contact Sheet Maker is a cross-platform software to create contact sheets from video files. It is meant to be a tool creating contact sheets quickly and easy and without installing any software.

# Features
- Cross-platform
- Customizable via command-line options
- Batch mode
- Portable

# Requirements
FFmpeg and FFprobe is required.

#### Windows user:
It's already included.

#### Linux user:
Install latest ffmpeg and ffprobe the usual way and verify PATH environment variable is set. A usual way could be:

```
sudo apt-get update
sudo apt-get install ffmpeg
```

# How to use:

```
Available commands:

  -i, --include Path                Required: Include a file or folder (can be specified multiple times)
  -r, --recursive                   Optional: Recursive, applies to included folders
  -o, --output Path                 Optional: Output folder, by default its the same folder as the file
  --rows N                          Optional: Number of rows in the grid (default: 4)
  --columns N                       Optional: Number of columns in the grid (default: 5)
  --sheet-width N                   Optional: Width of the output contact sheet in pixels (default: 1920)
  --sheet-height N                  Optional: Height of the output contact sheet in pixels (inferred from the video aspect ratio if omitted; when both are given the sheet is fitted inside without stretching)
  --thumbnail-aspect W:H            Optional: Override for the thumbnail aspect ratio (default: follow each video's aspect ratio)
  --font NAME                       Optional: Font: MonoFonto, NeoLetters, Absender, FuturistFixed, Roboto (default: Roboto)
  --font-header-column-width N      Optional: Padding width for header labels (default: 15)
  --background-color #RRGGBB[AA]    Optional: Sheet background color (default: #242424)
  --header-text-color #RRGGBB[AA]   Optional: Header text color (default: #FFFFFF)
  --overlay-text-color #RRGGBB[AA]  Optional: Timestamp overlay color (default: #FFFFFF)
  --no-header                       Optional: Do not draw the header (file info and advertisement)
  --no-timestamps                   Optional: Do not overlay timestamps on thumbnails
  --no-advertisement                Optional: Do not draw the advertisement text in the header
  --overwrite                       Optional: Regenerate and overwrite output files that already exist (default: skip existing)

Examples:
VideoContactSheetMaker -i "C:\Videos\sample.mp4"
VideoContactSheetMaker -i "C:\Videos\"
VideoContactSheetMaker -i "C:\Videos\" -i "C:\Videos2\" -r -o "C:\Screens\"
VideoContactSheetMaker -i "C:\Videos\sample.mp4" --rows 2 --columns 3 --sheet-width 1920 --sheet-height 1080
VideoContactSheetMaker -i "C:\Videos\sample.mp4" --columns 2 --rows 12 --font MonoFonto --background-color "#000000" --no-header --no-advertisement --thumbnail-aspect 950:540
```

Colors use `#RRGGBB` or `#RRGGBBAA`. By default each video's own resolution/aspect ratio determines the thumbnail shape and sheet height; `--thumbnail-aspect WIDTH:HEIGHT` can override it deliberately.

Existing `.jpg` output files are skipped by default. Pass `--overwrite` to regenerate and replace them.

# Screenshots
Screenshots from the older built-in profiles are kept in `VideoContactSheetMaker/Examples`.

# License
Video Contact Sheet Maker is licensed under GPLv3  
Video Contact Sheet Maker uses ffmpeg / ffprobe which is licensed under LGPL 2.1 / GPL v2
