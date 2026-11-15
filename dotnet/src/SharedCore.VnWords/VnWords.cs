using System;

namespace SharedCore;

/// <summary>Regional word forms. The default is the northern standard: "linh", "nghìn", "bốn", "tỷ".</summary>
/// <param name="Le">"lẻ" instead of "linh" (một trăm lẻ năm).</param>
/// <param name="Ngan">"ngàn" instead of "nghìn".</param>
/// <param name="Tu">"tư" instead of "bốn" after "mươi" (hai mươi tư); "mười bốn" is unchanged.</param>
/// <param name="Ti">"tỉ" instead of "tỷ".</param>
public readonly record struct VnWordsOptions(bool Le = false, bool Ngan = false, bool Tu = false, bool Ti = false);

/// <summary>
/// Reads numbers and amounts in Vietnamese for the amount-in-words line of an invoice
/// ("Số tiền bằng chữ"). A port of DevLibrary dl-vn <c>words</c>, checked against the shared
/// vectors in <c>vectors/vnwords.tsv</c>.
/// </summary>
/// <remarks>
/// Every group after the first non-empty one reads its hundreds, even when zero
/// (1 050 000 is "một triệu không trăm năm mươi nghìn"); groups that are entirely zero are
/// skipped (1 000 000 005 is "một tỷ không trăm linh năm"). Every <see cref="long"/> and
/// <see cref="ulong"/> value is accepted; nothing throws. One allocation per call.
/// </remarks>
public static class VnWords
{
    private static readonly string[] Digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];
    private const ulong Billion = 1_000_000_000;
    // The longest reading (ulong.MaxValue, "Âm" and a unit) is well below this.
    private const int Capacity = 512;

    /// <summary>Reads <paramref name="n"/> in lower case: 1050000 is "một triệu không trăm năm mươi nghìn".</summary>
    public static string Number(ulong n, VnWordsOptions options = default)
    {
        Span<char> buf = stackalloc char[Capacity];
        var w = new Writer(buf, options, upper: false);
        w.Number(n);
        return new string(buf[..w.Length]);
    }

    /// <summary>Reads an amount in đồng, capitalised: "Một triệu không trăm năm mươi nghìn đồng".
    /// A negative amount starts with "Âm" (adjustment invoices); 0 is "Không đồng".</summary>
    public static string Vnd(long amount, VnWordsOptions options = default) => Amount(amount, "đồng", options);

    /// <summary>Reads a whole amount followed by <paramref name="unit"/> (for example "đô la Mỹ"),
    /// capitalised, with "Âm" in front of a negative amount. An empty unit is omitted.</summary>
    public static string Amount(long amount, string unit, VnWordsOptions options = default)
    {
        unit ??= "";
        Span<char> buf = stackalloc char[Capacity + Math.Min(unit.Length, 1024)];
        var w = new Writer(buf, options, upper: amount >= 0);
        // Magnitude without overflow, also for long.MinValue.
        ulong mag = amount < 0 ? (ulong)(-(amount + 1)) + 1 : (ulong)amount;
        if (amount < 0) w.Raw("Âm");
        w.Number(mag);
        if (unit.Length > 0)
        {
            w.Raw(" ");
            w.Raw(unit.AsSpan(0, Math.Min(unit.Length, 1024)));
        }
        return new string(buf[..w.Length]);
    }

    /// <summary>Like <see cref="Amount"/> for a magnitude: never writes "Âm". Use it where the document
    /// states the sign elsewhere, for example a decrease adjustment.</summary>
    public static string AmountUnsigned(ulong magnitude, string unit, VnWordsOptions options = default)
    {
        unit ??= "";
        Span<char> buf = stackalloc char[Capacity + Math.Min(unit.Length, 1024)];
        var w = new Writer(buf, options, upper: true);
        w.Number(magnitude);
        if (unit.Length > 0)
        {
            w.Raw(" ");
            w.Raw(unit.AsSpan(0, Math.Min(unit.Length, 1024)));
        }
        return new string(buf[..w.Length]);
    }

    private ref struct Writer
    {
        private readonly Span<char> _buf;
        private readonly VnWordsOptions _o;
        private bool _upper;
        public int Length;

        public Writer(Span<char> buf, VnWordsOptions o, bool upper)
        {
            _buf = buf;
            _o = o;
            _upper = upper;
            Length = 0;
        }

        public void Raw(ReadOnlySpan<char> s)
        {
            s.CopyTo(_buf[Length..]);
            Length += s.Length;
        }

        private void Word(string s)
        {
            if (Length > 0) _buf[Length++] = ' ';
            if (_upper)
            {
                // Every first word starts with an ASCII lower-case letter.
                _upper = false;
                _buf[Length++] = (char)(s[0] - 'a' + 'A');
                Raw(s.AsSpan(1));
                return;
            }
            Raw(s);
        }

        public void Number(ulong n)
        {
            if (n == 0) Word(Digits[0]);
            else Positive(n);
        }

        private void Positive(ulong n)
        {
            if (n >= Billion)
            {
                Positive(n / Billion);
                Word(_o.Ti ? "tỉ" : "tỷ");
                ulong rest = n % Billion;
                if (rest > 0) BelowBillion(rest, inner: true);
                return;
            }
            BelowBillion(n, inner: false);
        }

        private void BelowBillion(ulong n, bool inner)
        {
            int millions = (int)(n / 1_000_000 % 1000), thousands = (int)(n / 1000 % 1000), units = (int)(n % 1000);
            if (millions > 0) { Group(millions, inner); Word("triệu"); inner = true; }
            if (thousands > 0) { Group(thousands, inner); Word(_o.Ngan ? "ngàn" : "nghìn"); inner = true; }
            if (units > 0) Group(units, inner);
        }

        private void Group(int g, bool inner)
        {
            int h = g / 100, t = g / 10 % 10, u = g % 10;
            bool hundreds = inner || h > 0;
            if (hundreds) { Word(Digits[h]); Word("trăm"); }
            switch (t)
            {
                case 0 when u == 0:
                    break;
                case 0:
                    if (hundreds) Word(_o.Le ? "lẻ" : "linh");
                    Word(Digits[u]);
                    break;
                case 1:
                    Word("mười");
                    if (u == 5) Word("lăm");
                    else if (u > 0) Word(Digits[u]);
                    break;
                default:
                    Word(Digits[t]);
                    Word("mươi");
                    if (u == 1) Word("mốt");
                    else if (u == 4 && _o.Tu) Word("tư");
                    else if (u == 5) Word("lăm");
                    else if (u > 0) Word(Digits[u]);
                    break;
            }
        }
    }
}
