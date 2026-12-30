# Launch time: WinUI 3, OpenAvalon and WPF, with JIT, ReadyToRun and NativeAOT

One small window, built three times with the same XAML content, published in nine ways, and timed from the start of the process until its content is on the screen.

Disclosure: this test was made by the people behind [OpenAvalon](https://github.com/lextudio/openavalon), one of the three frameworks compared. The code and all raw values are here so that you can check and repeat it.

## Result

Median of 20 starts per variant, 2026-12-30, on the machine described below. Lower is better.

| Variant | Content on screen | p10 / p90 | CPU time | Working set |
|---|---|---|---|---|
| **OpenAvalon, NativeAOT** | **394 ms** | 381 / 420 | 297 ms | 59 MB |
| WinUI 3, NativeAOT | 679 ms | 657 / 730 | 641 ms | 92 MB |
| WinUI 3, NativeAOT, installed Windows App Runtime | 682 ms | 652 / 743 | 609 ms | 92 MB |
| WinUI 3, ReadyToRun (*) | 882 ms | 859 / 908 | 859 ms | 121 MB |
| WPF, JIT | 898 ms | 878 / 942 | 797 ms | 82 MB |
| WPF, ReadyToRun | 908 ms | 875 / 918 | 797 ms | 82 MB |
| WinUI 3, JIT | 944 ms | 912 / 973 | 906 ms | 122 MB |
| OpenAvalon, ReadyToRun | 982 ms | 973 / 1008 | 922 ms | 91 MB |
| OpenAvalon, JIT (*) | 2327 ms | 2286 / 2368 | 2266 ms | 97 MB |

(*) From the second run (`results/run2.csv`). WPF ReadyToRun was in both runs, with 908 ms and 902 ms.

- WinUI 3 with NativeAOT starts about 25 % faster than WPF with ReadyToRun.
- OpenAvalon with NativeAOT starts about 42 % faster than WinUI 3 with NativeAOT.
- Without NativeAOT, OpenAvalon has no advantage: with ReadyToRun it is about 8 % slower than WPF, and with JIT about 2.6 times as slow.
- WPF has no NativeAOT row because Microsoft does not support it.

## How it is measured

`src/drv` starts each program and looks from outside, in the same way for all: `window_ms` is the time until a visible window of the process exists, `content_ms` the time until the magenta square in the top left corner of the content can be read from the screen. The order is random in every round, and the first round is not counted. CPU time is taken when the content appears, memory 1.5 seconds later.

"JIT" and "ReadyToRun" say how the files that the application brings along are compiled. The .NET runtime and WPF itself are installed on the machine and always precompiled, so the two WPF rows hardly differ. WinUI's managed assemblies and all of OpenAvalon come with the application, so there it matters.

## Limits

- One small window on one machine, a virtual machine with two processors and a virtual graphics adapter. Compare the rows with each other, not the milliseconds with another machine.
- Warm starts only: the files are in the disk cache.
- The content is the same, the work is not: every framework draws its own default style. WinUI's controls are larger and more elaborate, and fewer list items fit the window. OpenAvalon and WPF draw the same picture, pixel for pixel (see `results/*.png`).
- OpenAvalon is a preview, and its NativeAOT publish reports trimming and AOT warnings (58 here). This window works; that does not say that every WPF application does.
- Reading the screen has a resolution of about one frame, 16 ms.

## Environment

Windows 11 Pro 10.0.26300 in VMware, Intel Core i7-6770HQ (2 virtual processors), 16 GB, VMware SVGA 3D, 60 Hz, 100 % scaling. .NET SDK 11.0.100 and runtime 11.0.0, Windows App SDK 2.7.2, OpenAvalon 12.0.0-preview.242.

## Repeat it

You need the .NET SDK 11.0.100, PowerShell 7 and, for NativeAOT, the C++ tools of Visual Studio. `winui-naot-fd` also needs the Windows App Runtime 2.7.

```powershell
./build.ps1
./run.ps1 -Rounds 20
```

The windows open on the desktop, so leave the machine alone meanwhile. The raw values go to `results/new.csv`.

## License

MIT
