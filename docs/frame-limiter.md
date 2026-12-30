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

## Step 2: the frame limiter

`FrameLimiter` takes care of the rest. It does three things: it takes over Flash's waits, works out when the frames should start and waits until exactly then.

### Taking over the waits

Flash has no setting for this, so the player replaces the function that Flash waits with. Like most programs, the Flash plugin has a table with the addresses of the Windows functions it uses. `FrameLimiter.Attach` finds the address of `WaitForSingleObject` in that table and puts the address of `FrameLimiter.Wait` there instead.

This only changes the copy of Flash in the player's memory. The plugin's file and other programs that use Flash aren't affected. `Attach` runs again for every game that is opened, but it only changes the table if that hasn't been done yet.

Flash also uses this function for other things. `Wait` only handles waits that are at least 5 ms and not longer than a frame, and passes the others on to Windows.

### Finding the right time

The limiter needs the exact time between two frames. Flash has no function for that, but it keeps the value in its memory. `GetFrameTime` reads it from there before every wait, so it also notices when a game changes its frame rate.

The player only knows where the Flash control is, so it follows a few addresses from there:

```
Flash control + 0x188  ->  player
player        + 0xE8   ->  timing
timing        + 0x2D0  =   frame rate, such as 30
timing        + 0x2D8  =   time between two frames, such as 33.33 ms
```

These positions aren't documented, and `player` and `timing` are only names used in the code. They were found by searching the memory of Flash 11.5.502.149 for values that change together with the frame rate. In another version, something else could be there, so `GetFrameTime` checks that the two values belong together. If they don't, the limiter does nothing and Flash waits as usual.

Flash never runs faster than 60 fps, even if a game asks for more. The limiter therefore never uses less than 16.67 ms.

Each frame then starts exactly one frame time after the last one. For example, at 30 fps:

| Frame | Flash asks for | The limiter uses |
|---|---|---|
| 1 | 33 ms | 33.3 ms |
| 2 | 67 ms | 66.7 ms |
| 3 | 100 ms | 100 ms |
| 4 | 134 ms | 133.3 ms |

Two things keep the limiter in step with Flash:

- Every frame moves 5% closer to the time Flash asked for, so the two can't drift apart.
- If Flash asks for a time that is more than 3 ms away, the frame rate has changed or the game has lagged. The limiter then starts over from Flash's time.

### Waiting until exactly then

Even with the 1 ms timer, a normal wait can end about 1 ms late. `Wait` therefore splits it in two:

1. It sleeps until about 1 ms before the frame, using the normal Windows function. This needs almost no CPU time.
2. It checks a very precise clock over and over until it is time.

```
|------------- sleep -------------|-- check --| frame
0                               32.3        33.3 ms
```

Flash can also end a wait early, through the handle it gives to the function. That still works, because `Wait` uses the same handle in both parts.

## Known limits

- **CPU use:** checking the clock keeps one core busy for roughly 1 ms per frame. In short tests, that added about 3-5% of one core in the main menu of Red Ball (31 fps) and 8-9% in a simple 60 fps animation.
- **It can't fix lag.** If the game needs longer than a frame to do its work, the next frame is still late.
- **The monitor still matters.** A 60 Hz monitor shows a new picture every 16.7 ms, so a frame only becomes visible with the next one.
- **Other Flash versions** may keep the frame rate somewhere else or wait in a different way. The limiter then does nothing.
- **Constant changes of the frame rate** can make a game slightly faster than in Flash on its own. Flash loses about 1.4 ms at every change, and the limiter makes up for part of that. A test file that changed its frame rate every 5 frames ran 0.7% faster. Games rarely do this.
- **It is always on.** To turn it off, remove the call to `FrameLimiter.Attach` in `Form1.OpenSwf` and build the player again.
