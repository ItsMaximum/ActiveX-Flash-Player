# How the frame limiter works

Flash is supposed to start a new frame at regular intervals, such as every 33.33 ms at 30 fps. On its own, it is often early or late. This page explains why that happens and how the player fixes it.

The average speed of a game is the same with and without these fixes. Only the spacing between the frames gets more even.

## The problem

After each frame, Flash calculates how long it has to wait for the next one and calls `WaitForSingleObject`, a Windows function that ends after the given time. There are two problems with that:

- **Windows ends the wait late.** By default, Windows only checks its timers every 15.6 ms. A wait of 33 ms can take up to 48 ms. Flash then makes the next wait shorter to catch up.
- **The function only accepts whole milliseconds.** Flash can't wait for 33.33 ms, so it switches between 32, 33 and 34 ms to get the right average.

The player fixes these in two steps:

| At 30 fps | Time between frames |
|---|---|
| Flash on its own | 30-33 ms, but about 1 in 7 takes 46-48 ms |
| With the 1 ms timer | 32-35 ms |
| With the 1 ms timer and the frame limiter | 33.2-33.6 ms |

These are from short tests on one PC with Flash 11.5.502.149.

## Step 1: the 1 ms timer

`Program.RequestPreciseTimer` runs when the player starts and asks Windows to check its timers every 1 ms. This gets rid of the long frames.

- `timeBeginPeriod` makes the request. It lasts until the player closes. Since Windows 10 version 2004, it can only affect other programs that ask for a faster timer too.
- `SetProcessInformation` keeps the request working in Windows 11 while the player is minimized or covered by other windows. Windows would ignore it then to save power.

Some drivers, such as the one for the Elgato 4K60 Pro MK.2 capture card, ask for a 1 ms timer for the whole PC. This step makes no difference there.

## Step 2: the frame limiter

`FrameLimiter` takes care of the rest. It does three things: it takes over Flash's waits, works out when the frames should start and waits until exactly then.

### Taking over the waits

Flash has no setting for this, so the player replaces the function that Flash waits with. Like most programs, the Flash plugin has a table with the addresses of the Windows functions it uses. `FrameLimiter.Attach` finds the address of `WaitForSingleObject` in that table and puts the address of `FrameLimiter.Wait` there instead.

This only changes the copy of Flash in the player's memory. The plugin's file and other programs that use Flash aren't affected. `Attach` runs again for every game that is opened, but it only changes the table if that hasn't been done yet.

Flash also uses this function for other things. `Wait` only handles waits between 5 and 100 ms, which covers the frame rates of nearly all games, and passes the others on to Windows.

### Finding the right time

The limiter doesn't know the frame rate of the game. It only sees the times Flash asks for, which are up to about 1 ms off. `FrameSchedule` finds the regular schedule behind them.

If you draw the times Flash asks for as points on a chart, they are all close to a straight line. `FrameSchedule` fits a line through roughly the last 40 points and uses the line instead of the points. For example, at 30 fps:

| Frame | Flash asks for | On the line |
|---|---|---|
| 1 | 33 ms | 33.3 ms |
| 2 | 67 ms | 66.7 ms |
| 3 | 100 ms | 100 ms |
| 4 | 134 ms | 133.3 ms |

The frames then start at the times on the line, 33.3 ms apart, and not 33 or 34.

Every new frame corrects the line a little, so it follows Flash's own speed. The limiter can't make a game faster or slower.

If Flash asks for a time that is more than 3 ms away from the line, the frame rate has changed or the game has lagged. The limiter then starts a new line from there. While it has only a few points, it stays very close to what Flash asks for.

### Waiting until exactly then

Even with the 1 ms timer, a normal wait can end about 1 ms late. `Wait` therefore splits it in two:

1. It sleeps until about 2 ms before the frame, using the normal Windows function. This needs almost no CPU time.
2. It checks a very precise clock over and over until it is time.

```
|------------- sleep -------------|-- check --| frame
0                               31.3        33.3 ms
```

Flash can also end a wait early, through the handle it gives to the function. That still works, because `Wait` uses the same handle in both parts.

## Known limits

- **CPU use:** checking the clock keeps one core busy for about 2 ms per frame. In short tests, Red Ball (31 fps) went from 4% to 11% of one core, and Red Ball 5 (60 fps) from 8% to 23%.
- **It can't fix lag.** If the game needs longer than a frame to do its work, the next frame is still late.
- **The monitor still matters.** A 60 Hz monitor shows a new picture every 16.7 ms, so a frame only becomes visible with the next one.
- **Other Flash versions** may wait in a different way. If the limiter doesn't find `WaitForSingleObject` in the plugin, it does nothing.
- **It is always on.** To turn it off, remove the call to `FrameLimiter.Attach` in `Form1.OpenSwf` and build the player again.
