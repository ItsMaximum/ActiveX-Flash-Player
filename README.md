# ActiveX Flash Player

A Flash player for Windows that opens .swf files. It is a wrapper around the Flash ActiveX plugin and adds a few things the standard Flash player doesn't have:

- **Fullscreen scaling:** games can render at a lower or higher resolution than your monitor has, with smooth or pixel-perfect scaling.
- **Exact window sizes:** games open at their original size, and you can type in a larger one.
- **Shortcuts** to change the quality or switch between baked-in games.
- **Even frame times:** a frame limiter starts frames at even intervals, without changing the speed of games.
- **Baked-in games:** it can be built with a set of games inside a single exe.

It is meant to be used with 64-bit Flash 11.5, which performs better than versions 11.7 and beyond. Games made for newer versions of Flash may not work with it.

## Setup

The player uses the Flash plugin registered on your PC, so this has to be done once before running it:

1. Download the [Red Ball - Definitive Collection](https://github.com/ItsMaximum/Red-Ball-Definitive-Collection), which includes Flash 11.5, and put it somewhere permanent. Flash is loaded from that folder, so it will stop working if you move or delete it.
2. Open the "1. First Time Setup" folder.
3. Right-click "Register Flash (Run as Administrator).bat" and select "Run as administrator".

There is also a [video tutorial](https://youtu.be/fEYReWZnD-E).

## Usage

There are two kinds of builds:

- **Without games** (default): run the exe and pick an .swf file, or set it as the default app for .swf files so they open when you double-click them.
- **With games baked in:** run the exe and the first game opens. Use Ctrl + Shift + Right / Left to switch games.

### Keybinds

| Keys | Action |
|---|---|
| **Ctrl + Shift + F** or **F21** | Enable / disable fullscreen |
| **Ctrl + Shift + Q** | Cycle quality (Low, Medium, High) |
| **Ctrl + Shift + K** | Set the window size, and the scaling mode and render resolution for fullscreen |
| **Ctrl + Shift + V** | Switch between scaling the game to fit the window and showing it at its original size |
| **Ctrl + Shift + R** | Restart the current game |
| **Ctrl + Shift + P** | Trigger the Flash "Play" function (may be needed to start some games) |
| **Ctrl + Shift + Right / Left** | Next / previous game (builds with more than one game only) |

Games open at their original size, whatever the display scaling is set to in Windows. To make one bigger, resize the window, set the window size with **Ctrl + Shift + K** or go fullscreen.

In fullscreen, games render at your monitor's resolution by default. If that is higher than 2560x1440, the default is lowered to fit within 2560x1440, since higher resolutions can make games lag. The picture is then enlarged to fill the screen.

With **Ctrl + Shift + K**, you can set any render resolution up to 8192x8192 until you close the player. Going above your monitor's resolution is mainly useful for strategies that only work at a specific resolution, and can slow games down. The picture is never stretched, so a resolution with a different shape than the screen gets black bars.

The **Ctrl + Shift + K** menu also has two scaling modes for fullscreen:

- **Smooth** (default) fills as much of the screen as possible.
- **Integer** only enlarges by whole numbers (2x, 3x and so on), so every pixel stays sharp and the same size, with black bars around the picture. Selecting it sets the render resolution to the game's original size, which you can change.

If a game lags in fullscreen, try a lower render resolution, or set the quality to medium or low.

To record or stream with OBS, add a Window Capture and set its capture method to **Modern (WGC)**. The other methods can show a black screen in fullscreen.

## How Scaling Works

[docs/scaling.md](docs/scaling.md) explains the fullscreen scaling and the `GameView` class.

## How the Frame Limiter Works

[docs/frame-limiter.md](docs/frame-limiter.md) explains why Flash's frames are uneven and how the player fixes that.

## Building

You need:

- Visual Studio, or the [Visual Studio Build Tools](https://visualstudio.microsoft.com/downloads/) with the .NET desktop workload and the .NET Framework 4.7.2 targeting pack.
- Your own copies of the games, if you want to bake any in. They aren't included in this repository, see [Choosing the games](#choosing-the-games).

Flash is only needed to run the player, not to build it. The two DLLs in `swfexe/lib` aren't Flash itself, they only describe the plugin's functions for the build.

Open "Developer PowerShell for VS" from the Start menu and go to the folder containing `swfexe.sln`. Download the packages once:

```powershell
msbuild swfexe.sln /t:Restore /p:RestorePackagesConfig=true
```

Then build:

```powershell
msbuild swfexe.sln
```

The result is `swfexe\bin\x64\Release\ActiveX Flash Player.exe`. It has everything merged into it, so it is the only file you need to share. Builds with games baked in have their own file names, listed below.

Command-line builds use the Release configuration and x64 platform by default, set in [`Directory.Build.rsp`](Directory.Build.rsp). In Visual Studio, select Release in the toolbar before building. To run or debug from Visual Studio, use Debug instead, since Release builds only keep the finished exe.

#### Using a normal PowerShell window

To use `msbuild` outside of Developer PowerShell, such as in PowerShell 7 or the VS Code terminal, run this first. It finds the installed version of MSBuild:

```powershell
Set-Alias msbuild (& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -find "MSBuild\**\Bin\MSBuild.exe")
```

This lasts until the window is closed. To have it in every window, add the same line to your PowerShell profile. The path to that file is in `$PROFILE`, and you may need to create it.

### Choosing the games

By default, no games are baked in, and you don't need any .swf files to build the player.

To bake some in, you have to supply the .swf files yourself:

1. Create a folder called `swfs` inside the `swfexe` folder.
2. Put the games you want to bake in there. Their file names have to match the ones in [`swfexe/Games.props`](swfexe/Games.props).
3. Add `/p:Games=` to the build command to choose a set of games:

```powershell
msbuild swfexe.sln /p:Games=All
```

| Value | Games | File name |
|---|---|---|
| `None` (default) | No games, opens .swf files instead | `ActiveX Flash Player.exe` |
| `RedBall` | Red Ball 1, 2, 3 and 4 Vol.1-3 | `Full Series.exe` |
| `All` | Red Ball 1 and 2, Red & Blue Balls 1-3, Red Ball 3, 4 Vol.1-3 and 5 | `All Flash Games.exe` |
| `Trifecta` | Red Ball, Red & Blue Balls and Red Ball 4 Vol.1 | `Trifecta.exe` |
| `RedAndBlue` | Red & Blue Balls 1-3 | `Red & Blue Balls.exe` |

The games in these lineups are all from the Red Ball series. To bake in others, see [Adding a game or changing a lineup](#adding-a-game-or-changing-a-lineup).

To build all of them at once:

```powershell
'None','RedBall','All','Trifecta','RedAndBlue' | ForEach-Object { msbuild swfexe.sln "/p:Games=$_" }
```

### Adding a game or changing a lineup

The games are listed in [`swfexe/Games.props`](swfexe/Games.props). To add one, put its .swf file in the `swfexe/swfs` folder and add a `Game` entry:

```xml
<Game Include="My Game.swf" Condition="'$(Games)' == 'All'">
  <StartFrame>1</StartFrame>
</Game>
```

- `Condition` sets which lineups include the game.
- `StartFrame` is the frame the game starts on, which can be used to skip preloaders and intros.
- Games appear in the order they are listed.
- An `&` in a file name has to be written as `&amp;`.

To make a new lineup, use a new name in the conditions and add it to `GameLineups`, which is the list shown when an unknown name is used. Add an `ExeName` for it too, or the exe will be called `ActiveX Flash Player.exe`.

### Making a release

1. Change both versions in [`swfexe/Properties/AssemblyInfo.cs`](swfexe/Properties/AssemblyInfo.cs) and push the change.
2. On GitHub, go to **Actions** > **Release** > **Run workflow**.

This builds the player without games and publishes it as a release, tagged with that version.

## License

ActiveX Flash Player is licensed under the [GNU General Public License v3.0](LICENSE). This doesn't cover the Flash plugin or any games, which aren't part of this repository.
