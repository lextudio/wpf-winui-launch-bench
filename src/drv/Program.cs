using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

// drv <rounds> <out.csv> name=exe [name=exe ...]
// Starts each program and measures, from outside, the time until its window is visible and until its content is on the screen.

SetProcessDpiAwarenessContext(-4); // per monitor, version 2: coordinates are pixels of the screen
int rounds = int.Parse(args[0]);
string output = Path.GetFullPath(args[1]);
var apps = args[2..].Select(a => a.Split('=', 2)).Select(a => (Name: a[0], Exe: a[1])).ToArray();
var results = apps.ToDictionary(a => a.Name, _ => new List<Sample>());
var csv = new StringBuilder("round,app,window_ms,content_ms,cpu_ms,ws_mb,private_mb\n");
var random = new Random(1);
nint screen = GetDC(0);

// Round 0 warms the disk cache up; it is in the file but not in the summary.
for (int round = 0; round <= rounds; round++) {
    foreach (var app in apps.OrderBy(_ => random.Next())) {
        Thread.Sleep(1200);
        if (Measure(app.Exe) is not { } sample) {
            Console.WriteLine($"{app.Name}: the process ended by itself");
            continue;
        }
        csv.AppendLine(FormattableString.Invariant($"{round},{app.Name},{sample.Window:0.0},{sample.Content:0.0},{sample.Cpu:0},{sample.WorkingSet:0.0},{sample.Private:0.0}"));
        File.WriteAllText(output, csv.ToString()); // after every start, so that an aborted run keeps its values
        if (round > 0 && sample.Content > 0)
            results[app.Name].Add(sample);
    }
}

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
foreach (var app in apps) {
    var s = results[app.Name];
    var content = s.Select(x => x.Content);
    Console.WriteLine($"{app.Name,-14} n={s.Count} content median {Quantile(content, .5):0} ms (p10 {Quantile(content, .1):0}, p90 {Quantile(content, .9):0}, min {Quantile(content, 0):0})"
        + $" window {Quantile(s.Select(x => x.Window), .5):0} cpu {Quantile(s.Select(x => x.Cpu), .5):0}"
        + $" ws {Quantile(s.Select(x => x.WorkingSet), .5):0} MB private {Quantile(s.Select(x => x.Private), .5):0} MB");
}

Sample? Measure(string exe)
{
    var start = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) };
    long started = Stopwatch.GetTimestamp();
    using var process = Process.Start(start)!;
    double Elapsed() => Stopwatch.GetElapsedTime(started).TotalMilliseconds;
    double windowTime = -1, contentTime = -1;
    nint window = 0;
    while (Elapsed() < 30000 && !process.HasExited) {
        if (window == 0) {
            window = FindWindow(process.Id);
            if (window == 0) {
                Thread.Sleep(1);
                continue;
            }
            windowTime = Elapsed();
            SetWindowPos(window, -1, 0, 0, 0, 0, 0x13); // topmost, not moved, not activated: nothing may cover the marker
        }
        if (MarkerIsVisible(window)) {
            contentTime = Elapsed();
            break;
        }
        Thread.Sleep(1);
    }
    if (process.HasExited)
        return null;
    double cpu = process.TotalProcessorTime.TotalMilliseconds;
    Thread.Sleep(1500);
    process.Refresh();
    var sample = new Sample(windowTime, contentTime, cpu, process.WorkingSet64 / 1048576.0, process.PrivateMemorySize64 / 1048576.0);
    process.Kill();
    process.WaitForExit();
    return sample;
}

static nint FindWindow(int processId)
{
    nint found = 0;
    EnumWindows((window, _) => {
        GetWindowThreadProcessId(window, out uint owner);
        if (owner == processId && IsWindowVisible(window) && GetClientRect(window, out Rect client) && client.Right > 400 && client.Bottom > 300)
            found = window;
        return found == 0;
    }, 0);
    return found;
}

// The magenta square in the top left corner of the content, read from the screen: what a person would see.
bool MarkerIsVisible(nint window)
{
    var point = new Point { X = 25, Y = 25 };
    ClientToScreen(window, ref point);
    uint color = GetPixel(screen, point.X, point.Y);
    return (color & 255) > 200 && (color >> 8 & 255) < 90 && (color >> 16 & 255) > 200;
}

static double Quantile(IEnumerable<double> values, double q)
{
    var sorted = values.Order().ToArray();
    return sorted.Length == 0 ? -1 : sorted[(int)Math.Round((sorted.Length - 1) * q)];
}

[DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsCallback callback, nint parameter);
[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint window, out uint processId);
[DllImport("user32.dll")] static extern bool IsWindowVisible(nint window);
[DllImport("user32.dll")] static extern bool GetClientRect(nint window, out Rect rect);
[DllImport("user32.dll")] static extern bool ClientToScreen(nint window, ref Point point);
[DllImport("user32.dll")] static extern bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);
[DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(nint context);
[DllImport("user32.dll")] static extern nint GetDC(nint window);
[DllImport("gdi32.dll")] static extern uint GetPixel(nint dc, int x, int y);

delegate bool EnumWindowsCallback(nint window, nint parameter);
record Sample(double Window, double Content, double Cpu, double WorkingSet, double Private);
struct Point { public int X, Y; }
struct Rect { public int Left, Top, Right, Bottom; }
