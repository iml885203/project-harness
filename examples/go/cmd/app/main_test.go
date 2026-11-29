package main

import (
	"bytes"
	"errors"
	"testing"

	"example.com/app/internal/greet"
)

func TestRunWritesTheGreetingForTheArguments(t *testing.T) {
	t.Parallel()
	var out bytes.Buffer
	if err := run([]string{"ada", "lovelace"}, &out); err != nil {
		t.Fatalf("run: %v", err)
	}
	if got, want := out.String(), "hello, ada lovelace\n"; got != want {
		t.Errorf("output = %q, want %q", got, want)
	}
}

func TestRunWithNoNameFailsAndWritesNothing(t *testing.T) {
	t.Parallel()
	var out bytes.Buffer
	err := run(nil, &out)
	if !errors.Is(err, greet.ErrNoName) {
		t.Errorf("run error = %v, want ErrNoName", err)
	}
	if out.Len() != 0 {
		t.Errorf("output = %q, want nothing", out.String())
	}
}
