// Package vnwords reads numbers and amounts in Vietnamese ("đọc số thành chữ") for the
// legally required amount-in-words line of an invoice ("Số tiền bằng chữ").
//
// It is a port of DevLibrary dl-vn `words` and is checked against vectors generated from
// it (../../vectors/vnwords.tsv). The rules:
//
//   - Digits are grouped by thousands: nghìn (ngàn), triệu, tỷ. Above a billion the
//     reading recurses on tỷ: 10^12 is "một nghìn tỷ", 10^18 "một tỷ tỷ".
//   - 10 is "mười"; tens from 20 use "mươi" ("hai mươi").
//   - 1 after "mươi" is "mốt" ("hai mươi mốt"), but "mười một".
//   - 5 after "mười"/"mươi" is "lăm" ("mười lăm"), "năm" elsewhere.
//   - A zero tens digit before a non-zero unit is "linh" (or "lẻ"): "một trăm linh năm".
//   - Every group after the first non-empty one reads its hundreds, even when zero:
//     "một nghìn không trăm linh năm", "một triệu không trăm năm mươi nghìn".
//     Groups that are entirely zero are skipped: "một tỷ không trăm linh năm".
//
// Every function accepts every int64/uint64 value and never panics. It uses only the
// standard library and allocates once per call.
package vnwords

import "strings"

// Options selects regional word forms. The zero value is the northern standard:
// "linh", "nghìn", "bốn", "tỷ".
type Options struct {
	Le   bool // "lẻ" instead of "linh" (một trăm lẻ năm)
	Ngan bool // "ngàn" instead of "nghìn"
	Tu   bool // "tư" instead of "bốn" after "mươi" (hai mươi tư); "mười bốn" is unchanged
	Ti   bool // "tỉ" instead of "tỷ"
}

// Every number reading starts with a digit word or "mười", and all of them start with
// an ASCII lower-case letter, so capitalising is a one-byte change.
var digits = [10]string{"không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"}

const billion = 1_000_000_000

// Number reads n in lower case with the default options: 1050000 is
// "một triệu không trăm năm mươi nghìn".
func Number(n uint64) string { return NumberWith(n, Options{}) }

// NumberWith reads n in lower case with the given options.
func NumberWith(n uint64, o Options) string {
	w := writer{o: o}
	w.b.Grow(96)
	w.number(n)
	return w.b.String()
}

// VND reads an amount in đồng with the default options, capitalised:
// VND(1050000) is "Một triệu không trăm năm mươi nghìn đồng", VND(-500000) is
// "Âm năm trăm nghìn đồng" (adjustment invoices), VND(0) is "Không đồng".
func VND(amount int64) string { return Amount(amount, "đồng", Options{}) }

// Amount reads a whole amount followed by unit (for example "đồng" or "đô la Mỹ"),
// capitalised, with "Âm" in front of a negative amount. An empty unit is omitted.
func Amount(amount int64, unit string, o Options) string {
	// Magnitude without overflow, also for math.MinInt64.
	mag := uint64(amount)
	if amount < 0 {
		mag = -mag
	}
	return amountWords(mag, amount < 0, unit, o)
}

// AmountUnsigned is Amount for a magnitude: it never writes "Âm". Use it where a
// document states the sign elsewhere, for example a decrease adjustment.
func AmountUnsigned(magnitude uint64, unit string, o Options) string {
	return amountWords(magnitude, false, unit, o)
}

func amountWords(mag uint64, neg bool, unit string, o Options) string {
	w := writer{o: o}
	w.b.Grow(96 + len(unit))
	if neg {
		w.b.WriteString("Âm")
	} else {
		w.upper = true
	}
	w.number(mag)
	if unit != "" {
		w.b.WriteByte(' ')
		w.b.WriteString(unit)
	}
	return w.b.String()
}

type writer struct {
	b     strings.Builder
	o     Options
	upper bool // capitalise the next word
}

func (w *writer) word(s string) {
	if w.b.Len() > 0 {
		w.b.WriteByte(' ')
	}
	if w.upper {
		w.upper = false
		w.b.WriteByte(s[0] - 'a' + 'A')
		s = s[1:]
	}
	w.b.WriteString(s)
}

func (w *writer) number(n uint64) {
	if n == 0 {
		w.word(digits[0])
		return
	}
	w.positive(n)
}

func (w *writer) positive(n uint64) {
	if n >= billion {
		w.positive(n / billion)
		if w.o.Ti {
			w.word("tỉ")
		} else {
			w.word("tỷ")
		}
		if rest := n % billion; rest > 0 {
			w.belowBillion(rest, true)
		}
		return
	}
	w.belowBillion(n, false)
}

// belowBillion writes 0 < n < 10^9. inner reports that a higher part was written.
func (w *writer) belowBillion(n uint64, inner bool) {
	thousand := "nghìn"
	if w.o.Ngan {
		thousand = "ngàn"
	}
	groups := [3]uint64{n / 1_000_000 % 1000, n / 1000 % 1000, n % 1000}
	names := [3]string{"triệu", thousand, ""}
	for i, g := range groups {
		if g == 0 {
			continue
		}
		w.group(int(g), inner)
		if names[i] != "" {
			w.word(names[i])
		}
		inner = true
	}
}

// group writes 0 < g < 1000.
func (w *writer) group(g int, inner bool) {
	h, t, u := g/100, g/10%10, g%10
	hundreds := inner || h > 0
	if hundreds {
		w.word(digits[h])
		w.word("trăm")
	}
	switch {
	case t == 0 && u == 0:
	case t == 0:
		if hundreds {
			if w.o.Le {
				w.word("lẻ")
			} else {
				w.word("linh")
			}
		}
		w.word(digits[u])
	case t == 1:
		w.word("mười")
		switch u {
		case 0:
		case 5:
			w.word("lăm")
		default:
			w.word(digits[u])
		}
	default:
		w.word(digits[t])
		w.word("mươi")
		switch {
		case u == 0:
		case u == 1:
			w.word("mốt")
		case u == 4 && w.o.Tu:
			w.word("tư")
		case u == 5:
			w.word("lăm")
		default:
			w.word(digits[u])
		}
	}
}
