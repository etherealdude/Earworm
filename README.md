<p align="center"><img src="Earworm/Assets/earworm-logo.png" alt="Earworm logo" width="160"></p>

<h1 align="center">Earworm</h1>

<p align="center"><em>Plays your music. Then plays it again, differently.</em></p>

A small, no-nonsense music player for Windows. Point it at your music folder and it plays, at random or in order. No accounts, no ads, no tracking and no NuGet packages.

## Features

- **Random tunes:** pick a folder and Earworm loads every song in it (subfolders too), shuffles them and starts playing. That's it.
- **Honest shuffle:** every song gets its turn before any song gets an encore.
- **Playlists:** add files or folders, or drag them onto the list. Save and load `.m3u` / `.m3u8` playlists.
- **Plays** MP3, WAV, WMA, M4A, AAC and FLAC, using Windows' built-in media engine.
- **Remembers** your playlist, last song, volume, shuffle/repeat and window position.
- **Keyboard media keys** work even when Earworm is behind other windows.
- **Skips** files it can't play, without a fuss.

## Requirements

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (or Visual Studio with the .NET desktop workload)

## Build & run

Open `Earworm.slnx` in Visual Studio and press **F5**, or from the command line:

```
dotnet run --project Earworm
```

## Using it

| Action | How |
|---|---|
| Play a whole folder at random | **Random tunes...** |
| Play / pause | **Play** button, `Space`, or the media key |
| Next / previous | **Next** / **Prev**, `Ctrl+→` / `Ctrl+←`, or the media keys |
| Play a specific song | Double-click it (or select and press `Enter`) |
| Remove songs | Select, then **Remove** or `Delete` |
| Restart the current song | **Prev** when more than 3 seconds in |

You can also open files with Earworm ("Open with...") or drop them on `Earworm.exe`.

Settings and the last playlist are stored in `%AppData%\Earworm`.

## Credits

Written on Christmas Eve 2026 in Wilderness, on South Africa's Garden Route, by Andre of **Wilderness Digital** together with **Claude** (Anthropic).

## Need software built?

<a href="https://www.facebook.com/WildernessDigital"><img src="Earworm/Assets/wilderness-digital.png" alt="Wilderness Digital" width="260"></a>

Earworm is a free taste of what **Wilderness Digital** does: custom software, apps and social-media content, made on the Garden Route for anywhere. If you need something built, [find Wilderness Digital on Facebook](https://www.facebook.com/WildernessDigital).

## License

[MIT](LICENSE): use it, change it, share it, sell it, just keep the original copyright and credit.

## A remedy for humanity

> Shuffle is a small lesson in grace. You don't get to choose the next song, only how you meet it. Most of life arrives in that order.
>
> So here is the remedy, such as it is: listen before you skip. The song you would never have picked is sometimes the one you needed, and the same is true of people. Every one of us is a single track on a very long playlist, and none of us gets to hear the whole thing. Be kind to the tracks next to yours.

*Dosage: one song, eyes closed, no screen. Repeat as needed.*
