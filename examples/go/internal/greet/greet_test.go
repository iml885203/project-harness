package greet_test

import (
	"errors"
	"testing"

	"example.com/app/internal/greet"
)

func TestAGreetingNamesTheTrimmedName(t *testing.T) {
	t.Parallel()
	cases := map[string]string{
		"ada":     "hello, ada",
		"  ada  ": "hello, ada",
		"\tada\n": "hello, ada",
	}
	for in, want := range cases {
		got, err := greet.Greeting(in)
		if err != nil {
			t.Fatalf("Greeting(%q): %v", in, err)
		}
		if got != want {
			t.Errorf("Greeting(%q) = %q, want %q", in, got, want)
		}
	}
}

func TestABlankNameIsRefusedNotGreeted(t *testing.T) {
	t.Parallel()
	for _, in := range []string{"", " ", "\t\n"} {
		got, err := greet.Greeting(in)
		if !errors.Is(err, greet.ErrNoName) {
			t.Errorf("Greeting(%q) error = %v, want ErrNoName", in, err)
		}
		if got != "" {
			t.Errorf("Greeting(%q) = %q, want no greeting", in, got)
		}
	}
}
