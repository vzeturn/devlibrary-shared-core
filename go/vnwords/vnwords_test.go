package vnwords

import (
	"bufio"
	"math"
	"os"
	"path/filepath"
	"strconv"
	"strings"
	"testing"
)

// TestVectors checks every line of the shared vectors generated from DevLibrary dl-vn.
func TestVectors(t *testing.T) {
	f, err := os.Open(filepath.Join("..", "..", "vectors", "vnwords.tsv"))
	if err != nil {
		t.Fatal(err)
	}
	defer f.Close()
	south := Options{Le: true, Ngan: true, Tu: true}
	sc := bufio.NewScanner(f)
	sc.Buffer(make([]byte, 0, 1<<16), 1<<20)
	numbers, money := 0, 0
	for line := 1; sc.Scan(); line++ {
		// Tolerate a CRLF checkout of the vectors file.
		text := strings.TrimSuffix(sc.Text(), "\r")
		if text == "" || strings.HasPrefix(text, "#") {
			continue
		}
		col := strings.Split(text, "\t")
		if col[0] == "money" {
			n, err := strconv.ParseInt(col[1], 10, 64)
			if err != nil {
				t.Fatalf("line %d: %v", line, err)
			}
			if got := Amount(n, col[2], Options{}); got != col[3] {
				t.Errorf("line %d: Amount(%d, %q) = %q, want %q", line, n, col[2], got, col[3])
			}
			money++
			continue
		}
		n, err := strconv.ParseUint(col[0], 10, 64)
		if err != nil || len(col) != 3 {
			t.Fatalf("line %d: malformed %q", line, text)
		}
		if got := Number(n); got != col[1] {
			t.Errorf("line %d: Number(%d) = %q, want %q", line, n, got, col[1])
		}
		if got := NumberWith(n, south); got != col[2] {
			t.Errorf("line %d: NumberWith(%d, south) = %q, want %q", line, n, got, col[2])
		}
		numbers++
	}
	if err := sc.Err(); err != nil {
		t.Fatal(err)
	}
	if numbers < 5000 || money < 10 {
		t.Fatalf("vectors file looks truncated: %d numbers, %d money lines", numbers, money)
	}
}

// The amounts that an earlier reader got wrong on issued invoices.
func TestRegressions(t *testing.T) {
	cases := map[int64]string{
		1_050_000:     "Một triệu không trăm năm mươi nghìn đồng",
		2_010_000:     "Hai triệu không trăm mười nghìn đồng",
		1_015:         "Một nghìn không trăm mười lăm đồng",
		1_021_000:     "Một triệu không trăm hai mươi mốt nghìn đồng",
		3_047_619:     "Ba triệu không trăm bốn mươi bảy nghìn sáu trăm mười chín đồng",
		1_000_000_005: "Một tỷ không trăm linh năm đồng",
		-500_000:      "Âm năm trăm nghìn đồng",
		0:             "Không đồng",
	}
	for n, want := range cases {
		if got := VND(n); got != want {
			t.Errorf("VND(%d) = %q, want %q", n, got, want)
		}
	}
}

func TestExtremesDoNotPanic(t *testing.T) {
	for _, n := range []int64{math.MinInt64, math.MaxInt64, -1, 1} {
		if VND(n) == "" {
			t.Errorf("VND(%d) is empty", n)
		}
	}
	if Number(math.MaxUint64) == "" {
		t.Error("Number(MaxUint64) is empty")
	}
	if got := Amount(5, "", Options{}); got != "Năm" {
		t.Errorf("empty unit: %q", got)
	}
	if got := AmountUnsigned(math.MaxUint64, "đồng", Options{}); !strings.HasPrefix(got, "Mười tám tỷ") || !strings.HasSuffix(got, " đồng") {
		t.Errorf("AmountUnsigned(MaxUint64) = %q", got)
	}
	if got, want := AmountUnsigned(500_000, "đồng", Options{}), "Năm trăm nghìn đồng"; got != want {
		t.Errorf("AmountUnsigned = %q, want %q", got, want)
	}
}

func BenchmarkVND(b *testing.B) {
	for i := 0; i < b.N; i++ {
		_ = VND(3_047_619)
	}
}
