using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
namespace SharedCore.Tests;

/// <summary>Minimal test runner: every check is a named action; failures are counted.</summary>
public static class Program
{
    private static int _failures;
    private static int _checks;

    public static int Main()
    {
        string root = FindRepoRoot();
        Run("vnwords vectors", () => VnWordsVectors(Path.Combine(root, "vectors", "vnwords.tsv")));
        Run("vnwords regressions", VnWordsRegressions);
        Run("vnwords extremes", VnWordsExtremes);
        Run("vnwords perf", VnWordsPerf);
        Console.WriteLine($"{_checks} checks, {_failures} failures");
        return _failures == 0 ? 0 : 1;
    }

    private static void Run(string name, Action test)
    {
        try { test(); Console.WriteLine($"ok   {name}"); }
        catch (Exception e) { _failures++; Console.WriteLine($"FAIL {name}: {e.Message}"); }
    }

    private static void Eq(string got, string want, string what)
    {
        _checks++;
        if (got != want)
        {
            _failures++;
            if (_failures <= 20) Console.WriteLine($"  {what}: got \"{got}\", want \"{want}\"");
        }
    }

    private static string FindRepoRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "vectors"))) return d.FullName;
        throw new DirectoryNotFoundException("vectors/ not found above " + AppContext.BaseDirectory);
    }

    private static void VnWordsVectors(string path)
    {
        var south = new VnWordsOptions(Le: true, Ngan: true, Tu: true);
        int numbers = 0, money = 0, line = 0;
        // File.ReadLines strips both LF and CRLF line endings.
        foreach (string text in File.ReadLines(path))
        {
            line++;
            if (text.Length == 0 || text[0] == '#') continue;
            string[] c = text.Split('\t');
            if (c[0] == "money")
            {
                long n = long.Parse(c[1], CultureInfo.InvariantCulture);
                Eq(VnWords.Amount(n, c[2]), c[3], $"line {line} Amount({n}, {c[2]})");
                money++;
                continue;
            }
            ulong v = ulong.Parse(c[0], CultureInfo.InvariantCulture);
            Eq(VnWords.Number(v), c[1], $"line {line} Number({v})");
            Eq(VnWords.Number(v, south), c[2], $"line {line} Number({v}, south)");
            numbers++;
        }
        if (numbers < 5000 || money < 10) throw new InvalidDataException($"vectors truncated: {numbers}/{money}");
        Console.WriteLine($"     {numbers} numbers, {money} money lines");
    }

    private static void VnWordsRegressions()
    {
        var cases = new Dictionary<long, string>
        {
            [1_050_000] = "Một triệu không trăm năm mươi nghìn đồng",
            [2_010_000] = "Hai triệu không trăm mười nghìn đồng",
            [1_015] = "Một nghìn không trăm mười lăm đồng",
            [3_047_619] = "Ba triệu không trăm bốn mươi bảy nghìn sáu trăm mười chín đồng",
            [-500_000] = "Âm năm trăm nghìn đồng",
            [0] = "Không đồng",
        };
        foreach (var (n, want) in cases) Eq(VnWords.Vnd(n), want, $"Vnd({n})");
    }

    private static void VnWordsExtremes()
    {
        foreach (long n in new[] { long.MinValue, long.MaxValue, -1L, 1L })
            if (VnWords.Vnd(n).Length == 0) throw new Exception($"empty for {n}");
        if (VnWords.Number(ulong.MaxValue).Length == 0) throw new Exception("empty for ulong.MaxValue");
        Eq(VnWords.Amount(5, ""), "Năm", "empty unit");
        Eq(VnWords.Amount(5, null!), "Năm", "null unit");
        if (VnWords.Amount(1, new string('x', 5000)).Length != 3 + 1 + 1024) throw new Exception("long unit not capped");
        Eq(VnWords.AmountUnsigned(500_000, "đồng"), "Năm trăm nghìn đồng", "AmountUnsigned");
        if (!VnWords.AmountUnsigned(ulong.MaxValue, "đồng").StartsWith("Mười tám tỷ", StringComparison.Ordinal))
            throw new Exception("AmountUnsigned(ulong.MaxValue)");
    }

    private static void VnWordsPerf()
    {
        for (int i = 0; i < 10_000; i++) VnWords.Vnd(3_047_619);
        long before = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        const int N = 1_000_000;
        for (int i = 0; i < N; i++) VnWords.Vnd(3_047_619);
        sw.Stop();
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / N;
        Console.WriteLine($"     Vnd(3047619): {sw.Elapsed.TotalMilliseconds * 1e6 / N:F0} ns/op, {bytes} B/op");
    }
}
