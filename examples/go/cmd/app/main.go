// Command app prints a greeting. main only wires os.Args and the standard
// streams into run, so run is testable without a process.
package main

import (
	"fmt"
	"io"
	"log/slog"
	"os"
	"strings"

	"example.com/app/internal/greet"
)

func main() {
	if err := run(os.Args[1:], os.Stdout); err != nil {
		slog.Error("app failed", "err", err)
		os.Exit(1)
	}
}

func run(args []string, out io.Writer) error {
	g, err := greet.Greeting(strings.Join(args, " "))
	if err != nil {
		return fmt.Errorf("greeting: %w", err)
	}
	if _, err := fmt.Fprintln(out, g); err != nil {
		return fmt.Errorf("write greeting: %w", err)
	}
	return nil
}
