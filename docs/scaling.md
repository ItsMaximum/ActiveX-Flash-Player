# How scaling works

In fullscreen, the player can show a game at a different size than Flash draws it. This page explains how that works and what `GameView` does. For what the settings do, see [Usage](../README.md#usage) in the README.

All sizes here are actual pixels. This has nothing to do with the display scaling in Windows (125%, 150% and so on), which the player turns off for itself in `Program.cs`.

## The idea

Flash always draws at the size of its window. In windowed mode that is all we need, but in fullscreen it means drawing at the full resolution of the monitor, which can be slow. The Flash control has no option to draw at one size and show the result at another, so the player does it:

1. The Flash window gets the size of the **render resolution**, so Flash draws at that size.
2. DirectComposition, a part of Windows, shows the picture of that window scaled on top of the player. The graphics card does the scaling.
3. The mouse and sometimes the keyboard are redirected, because the real Flash window is no longer where the picture is.

## The parts

| Class | File | What it does |
|---|---|---|
| `Form1` | `Form1.cs` | The player's window. Chooses the render resolution and switches to fullscreen and back. |
| `GameView` | `GameView.cs` | Fills the window. Works out the scale, places everything and converts mouse positions. |
| `FlashSurface` | `GameView.cs` | The window Flash is in. This is the one that gets resized and moved around. |
| `FlashControl` | `GameView.cs` | Flash itself. Corrects the mouse positions it receives. |
| `Compositor` | `Compositor.cs` | Uses DirectComposition to show the picture of `FlashSurface` on top of `GameView`. |

Each one is inside the one before it: `Form1` > `GameView` > `FlashSurface` > `FlashControl`. The `Compositor` isn't a window, only a picture on top.

## Choosing the scale

`GameView.UpdateView` runs when the view changes size, the render resolution changes or a game is opened. It calculates:

```
scale = the smaller of (view width / render width) and (view height / render height)
```

Using the smaller one means the picture always fits and is never stretched. Black bars fill the rest. In Integer mode, a scale above 1 is also rounded down to a whole number.

There are three cases:

| Scale | When | What happens |
|---|---|---|
| **1** | In windowed mode, or if the render resolution matches the monitor's | Nothing is scaled. Flash draws straight to the screen, without a `Compositor`. |
| **Above 1** | The render resolution is lower than the monitor's in both width and height | The picture is enlarged. |
| **Below 1** | The render resolution is higher than the monitor's in width or height | The picture is shrunk, and Flash moves to a [separate window](#above-the-monitors-resolution). |

In Integer mode, the scale can also be 1 because there isn't enough space for 2.

Some examples:

| Monitor | Mode | Render resolution | Scale | Size on screen |
|---|---|---|---|---|
| 3840x2160 | Smooth | 2560x1440 (default) | 1.5 | 3840x2160 |
| 1920x1080 | Smooth | 1920x1080 (default) | 1 | 1920x1080 |
| 3840x2160 | Integer | 550x400 (the game's size) | 5.4, rounded down to 5 | 2750x2000 |
| 1920x1080 | Integer | 550x400 (the game's size) | 2.7, rounded down to 2 | 1100x800 |
| 1920x1080 | Smooth | 3840x2160 | 0.5 | 1920x1080 |

This only scales the picture that Flash has already drawn. How the game fits into the render resolution is up to Flash, and Ctrl + Shift + V changes that (`ScaleMode`).

### The render resolution

`Form1.GetRenderResolution` decides which one to use. The scaling mode sets the default, and the menu can replace it:

- **Default for Smooth:** the resolution of the monitor the player is on. If that is higher than 2560x1440, it is lowered to fit within that, since drawing at a higher resolution can be slow.
- **Default for Integer:** the original size of the game.
- **Set in the menu (Ctrl + Shift + K):** any size up to 8192x8192, whatever the default is. This stays until the player is closed. It can't be lower than the game's original size, or the Smooth default if that is smaller.

This happens when fullscreen starts, when a game is opened in fullscreen and when the menu is confirmed in fullscreen. Moving a fullscreen player to another monitor keeps the render resolution and only changes the scale.

In windowed mode, the render resolution is `null`, which means the size of the view.

## Showing the picture

`Compositor` does the following:

1. It turns `FlashSurface` into a layered window. DirectComposition can only use the picture of those.
2. It asks DirectComposition for the picture of that window and puts it on top of `GameView`. The picture updates by itself, so the player never has to copy any frames.
3. `SetTransform` sets the size and position, and how the pixels are scaled:
   - **Nearest neighbor** when enlarging in Integer mode, which keeps the pixels sharp.
   - **Linear** for everything else, which blends neighboring pixels. When shrinking, nearest neighbor would leave out pixels.

If DirectComposition isn't available, Flash draws at the size that is shown instead. The game still fits the screen, but the render resolution has no effect.

## The mouse

The real Flash window has a different size than the picture, so they don't line up. Flash finds out about the mouse in two ways, and both have to be right:

- **Mouse messages**, such as clicks and movement, contain a position. `FlashControl.WndProc` converts it with `GameView.ToRenderPoint` before Flash sees it.
- **Asking Windows** where the mouse is and which window is under it. The answer can't be changed, so `GameView.FollowMouse` moves the real Flash window instead, until the right spot is under the mouse.

For example, at a scale of 2, the mouse is 600 pixels to the right of the picture's corner and 400 below it. In the game, that is the spot at 300, 200. The Flash window is moved to 300, 200, so its own spot at 300, 200 is exactly under the mouse:

```
GameView
+--------------------------------------+
| scaled picture (what you see)        |
|                                      |
|          +----------------+          |
|          | real Flash     |          |
|          | window         |          |
|          |          x <---|--- mouse |
|          +----------------+          |
|                                      |
+--------------------------------------+
```

The picture covers the real window, so you never see it move.

If the mouse moves so fast that it leaves the Flash window, or if it is on a black bar, `GameView` gets the mouse messages instead. `OnMouseMove` then moves the window back under the mouse, or to the nearest edge of the game. Mouse wheel messages aren't converted, because they use screen positions.

## Above the monitor's resolution

Windows cuts off the parts of a window that are outside of the window it is in. A Flash window that is larger than the monitor would only have part of the picture. In this case, `FlashSurface.SetSeparate` takes it out of the player and turns it into a separate window on top. That takes some extra work:

- **It has to be invisible, but can't be hidden.** Flash only reacts to the mouse if its window is under it, and hidden windows don't count. Instead, the window is almost completely transparent (`NEARLY_INVISIBLE`, 1 out of 255). This doesn't affect the scaled picture.
- **It is larger than the player**, so it can cover other monitors. When the mouse isn't over the game, `IgnoresMouse` lets it through to whatever is behind the window.
- **It shouldn't have the keyboard focus.** It would become the active window, and shortcuts like Alt + F4 would affect it instead of the player. `GameView` keeps the focus instead (`KeepsFocus`) and passes key presses, the mouse wheel and focus changes on to Flash. If a click gives Flash the focus, `FlashControl` gives it back.

`GameView` puts the window back into the player when the scale is no longer below 1.

## Entering and leaving fullscreen

`Form1.ToggleFullscreen` handles both.

**Entering:** it removes the border, sets the render resolution and maximizes the window. The new size makes `GameView` work out the scale.

**Leaving:** a scaled picture is lost when the window gets smaller, which would make the game black for a moment. To prevent that:

1. `GameView.BeginShrink` makes Flash draw at the size it will have in windowed mode, while the player is still in fullscreen.
2. The window goes back to its normal size and shows that picture without scaling it.
3. `GameView.EndShrink` turns the scaling off.

## Known limits

- The game can still be black for a moment when leaving fullscreen from a render resolution above the monitor's. There, the Flash window also has to go back into the player first.
