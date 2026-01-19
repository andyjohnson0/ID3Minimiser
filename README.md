# ID3Minimiser

This software is used to simplify the [ID3 metadata](https://id3.org/) in MP3 audio files to
maximise its compatibility with audio players -- particularly older and more limited systems.

It is intended to be used on audio files prior to copying them to the player or a USB device.
It also renames audio files to improve their ordering in playback. Specifically, it does the following:

1. Adds track number and number of tracks metadata if missing, based on orignal file name ordering.

2. Removes number of disks and position in media set metadata, if present, and renumbers tracks as a 
single media set.

3. Removes multiple artist and performer elements, replacing them with the first element respectively.

4. Removes multiple genres, replacing them with the first genre.

5. Removes embedded pictures (e.g. cover artwork) and removes ID3 v1 tags.

6. Renames files using the format <track num> <track title>.mp3 - e.g. `01 Hey Jude.mp3`.
File name characters that would be invalid on Windows are replaced with an underscore.


## Limitations and Warnings

Please note that: 

- You use this software at your own risk. It is recommended that you back-up your audio files.
This software makes changes to audio metadata that cannot be easily undone. Use it only on a copy
of your audio files.
- This software only processes MP3 files. Other audio file formats are not supported.
- This software does not modify the audio content of the files, only their metadata and file names.


## Getting Started

This software is designed to be used on Windows. It may work on other platforms that are supported by .NET 8,
but this has not been verified.

To build:
- Install Visual Studio and .NET 8
- Load the solution into Visual Studio
- Build the ID3Minimiser.App project

To use:
- Build as described above, or download a release
- Add id3min.exe to your system PATH, or copy it to a convenient location
- Open a command window and use the command `id3min <directory>`. For example, `id3min C:\MyMusic`.
- For additional usage information, use `id3min -h`.


## Author

Andrew Johnson | https://github.com/andyjohnson0 | http://andyjohnson.uk


## Licence

Except for third-party elements that are licened separately, this project is licensed under
the MIT License - see the [LICENSE.md](LICENSE.md) file for details.

This project uses the following third-party components which are separately licenced:

- TagLib# (LGPLv2.1) see https://github.com/mono/taglib-sharp
