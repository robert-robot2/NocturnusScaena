<div align="center">

# NOCTURNUS SCAENA

### An interactive neon-city desktop wallpaper for Windows 11

Animated skyline. Twinkling stars. Flickering signs. Clickable desktop icons.
Pair it with **Windhawk** for a glowing, see-through taskbar.
Background Courtesy Of Star Trek: Strange New Worlds Not to be Sold Just as Test Example.
<img width="1920" height="1080" alt="Screenshot 2026-12-18 011327" src="https://github.com/user-attachments/assets/1e3fd17d-70ce-4879-86d0-f4cd49ab7875" />

</div>

---

## What it is

Nocturnus Scaena is a live wallpaper app. It renders a web-based scene behind your desktop icons, so your icons stay clickable while the city moves behind them.

- **Animated skyline** with a slow "breathing" zoom and a shimmer pass over windows and signs
- **Neon signs** that pulse and flicker, each with its own color and timing
- **Star field** with twinkling stars and drift
- **Red aircraft beacons** blinking on the tallest towers
- **Taskbar glow** that rises off the taskbar edge and fades in and out
- **Settings window** with an Animation toggle, a Neon flicker toggle and a Brightness slider (changes apply instantly and save automatically)
 
<img width="524" height="337" alt="Screenshot 2026-12-18 011442" src="https://github.com/user-attachments/assets/0e53d9a6-d565-45cd-bc08-4f9791257a7d" />

---

## Build and run

**Requirements**

- Windows 11
- Visual Studio with the .NET desktop development workload
- Microsoft Edge WebView2 Runtime (already installed on most Windows 11 systems)

**Steps**

```bash
git clone https://github.com/robert-robot2/NocturnusScaena.git
```

1. Open `NocturnusScaena.slnx` in Visual Studio.
2. Press **F5** to run.
3. The wallpaper attaches behind your desktop icons. Open the settings window from the app's system tray icon.

**Project layout**

| Path | Purpose |
| --- | --- |
| `Windows/WallpaperWindow.xaml(.cs)` | WPF window hosting the BlazorWebView, attached behind the desktop icons |
| `Windows/SettingsWindow.xaml(.cs)` | Animation, Neon flicker and Brightness controls |
| `Pages/Wallpaper.razor` | The scene: sky, stars, skyline, neon glows and the taskbar glow SVG |
| `wwwroot/css/Wallpaper.css` | All wallpaper animations |
| `wwwroot/img/skyline.png` | The skyline picture |
| `Native/DesktopHost.cs` | Win32 code that places the window behind the icons |
| `Services/` | Settings, pause and monitor services |

---

## Glowing taskbar with Windhawk

The taskbar glow has two layers that stack:

1. **Windhawk** styles the taskbar itself (transparent bar, bright top line).
2. **The wallpaper** draws a soft light that rises from the taskbar edge, so the bar looks like it is casting neon upward.

### Step 1: Install Windhawk and the Taskbar Styler

1. Install **[Windhawk](https://windhawk.net)** from windhawk.net or the Microsoft Store.
2. Click **Browse for Mods** (or **Explore**) and search for **Windows 11 Taskbar Styler**.
3. Click **Install**. It enables itself once installed.
4. Open the mod's **Settings** tab and find **Control styles**.

> If you also run **TranslucentTB**, exit it first. Both tools control the taskbar background and they conflict.

### Step 2: Make the taskbar transparent with a bright top line

Add these control styles:

**Transparent background**

- **Target:** `Taskbar.TaskbarFrame > Grid#RootGrid > Taskbar.TaskbarBackground > Grid > Rectangle#BackgroundFill`
- **Style:** `Fill:=<LinearGradientBrush StartPoint="0,0" EndPoint="0,1"><GradientStop Color="#CC00E5FF" Offset="0"/><GradientStop Color="#2600E5FF" Offset="0.3"/><GradientStop Color="#00000000" Offset="1"/></LinearGradientBrush>`

**Neon top line**

- **Target:** `Taskbar.TaskbarFrame > Grid#RootGrid > Taskbar.TaskbarBackground > Grid > Border#BackgroundStroke`
- **Styles:**
  - `BorderBrush:=<LinearGradientBrush StartPoint="0,0" EndPoint="1,0"><GradientStop Color="#FF00E5FF" Offset="0"/><GradientStop Color="#FFFF2BD6" Offset="1"/></LinearGradientBrush>`
  - `BorderThickness=0,1,0,0`

Change the hex colors to match your own wallpaper. The first two digits of each color set the opacity.

Element names can differ between Windows builds. If a style does not apply, use the mod's **Advanced** section to inspect the names on your build.

### Step 3: Add the rising glow to the wallpaper

Put the SVG in `Pages/Wallpaper.razor`, after the `.scene` div:

<details>
<summary><b>Razor: taskbar glow SVG</b></summary>

```razor
<svg id="taskbar-glow" xmlns="http://www.w3.org/2000/svg"
     class="@(Config.Current.AnimationsEnabled ? "" : "paused")"
     style="--brightness:@F(Config.Current.Brightness / 100.0)"
     width="100%" height="90" preserveAspectRatio="none">
    <defs>
        <linearGradient id="hue" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0" stop-color="#00E5FF" />
            <stop offset="1" stop-color="#FF2BD6" />
        </linearGradient>
        <linearGradient id="fade" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stop-color="#fff" stop-opacity="0" />
            <stop offset="1" stop-color="#fff" stop-opacity="0.6" />
        </linearGradient>
        <mask id="m" maskUnits="userSpaceOnUse" x="0" y="0" width="100%" height="84">
            <rect width="100%" height="84" fill="url(#fade)" />
        </mask>
        <filter id="bloom-wide" filterUnits="userSpaceOnUse" x="0" y="0" width="100%" height="100%">
            <feGaussianBlur stdDeviation="9" />
        </filter>
        <filter id="bloom-tight" filterUnits="userSpaceOnUse" x="0" y="0" width="100%" height="100%">
            <feGaussianBlur stdDeviation="3" />
        </filter>
    </defs>

    <!-- rising halo -->
    <g class="halo">
        <rect width="100%" height="84" fill="url(#hue)" mask="url(#m)" />
    </g>

    <!-- neon-tube bloom -->
    <g class="bloom">
        <rect y="79" width="100%" height="5" fill="url(#hue)" filter="url(#bloom-wide)" opacity="0.8" />
        <rect y="80" width="100%" height="3" fill="url(#hue)" filter="url(#bloom-tight)" opacity="0.95" />
    </g>

    <!-- crisp edge -->
    <rect y="82" width="100%" height="2" fill="url(#hue)" />
</svg>
```

</details>

And the styles in `wwwroot/css/Wallpaper.css`:

<details>
<summary><b>CSS: taskbar glow animation</b></summary>

```css
#taskbar-glow {
    position: fixed;
    left: 0;
    bottom: 42px; /* your taskbar height minus 6px (48px - 6px at 100% scaling) */
    pointer-events: none;
    opacity: var(--brightness, 0.9);
}

    /* soft light rising from the bar: grows upward and fades in, then shrinks back and fades out */
    #taskbar-glow .halo {
        transform-box: fill-box;
        transform-origin: 50% 100%;
        animation: tb-halo 5s ease-in-out infinite;
    }

    /* the neon-tube bloom swells and eases with it */
    #taskbar-glow .bloom {
        animation: tb-bloom 5s ease-in-out infinite;
    }

    #taskbar-glow.paused,
    #taskbar-glow.paused * {
        animation-play-state: paused !important;
    }

@keyframes tb-halo {
    0%, 100% { opacity: 0.35; transform: scaleY(0.55); }
    50%      { opacity: 1;    transform: scaleY(1); }
}

@keyframes tb-bloom {
    0%, 100% { opacity: 0.55; }
    50%      { opacity: 1; }
}
```

</details>

**Tuning**

| Change | How |
| --- | --- |
| Different colors | Edit the two `stop-color` values in the `hue` gradient |
| Slower or faster glow | Change both `5s` values together |
| Taller rise | Lower the `scaleY(0.55)` start value to `0.3` |
| Subtler glow | Raise the start opacity in `tb-halo` from `0.35` to `0.6` |
| Wider halo | Raise `stdDeviation="9"` on `bloom-wide` |
| Different taskbar height or display scaling | Set `bottom` to the taskbar height minus 6px |

Keyframe names are unique (`tb-halo`, `tb-bloom`) so they never collide with the wallpaper's own `pulse` and `flicker` animations.

---

## Customizing the city

Neon signs are defined in the `_glows` array in `Wallpaper.razor`. Each entry sets a position on the 1920 x 800 skyline image, a size, a color, a behavior (`flicker`, `pulse` or `beacon`) and its timing:

```csharp
new(1450, 692, 170, "#ff4fa3", "flicker", 7.3, 2.6),
//  X     Y    size  color      behavior   duration  delay
```

Swap `wwwroot/img/skyline.png` for your own picture and re-place the glows over your own signs to make a new scene.

---

## Tips

- Dark wallpapers work best with a clear taskbar.
- The glow only needs the wallpaper to be visible. Maximized windows cover it, as they cover any wallpaper.
- Turn **Animation** off in the settings window to pause everything, including the taskbar glow.

---

## Credits

Built with WPF, Blazor and WebView2. Taskbar styling by [Windhawk](https://windhawk.net) and its Windows 11 Taskbar Styler mod.

