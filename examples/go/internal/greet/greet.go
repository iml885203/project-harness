// Package greet decides what greeting a name gets. It is a rule with no I/O,
// so it is tested exhaustively beside the code.
package greet

import (
	"errors"
	"strings"
)

// ErrNoName is returned for a name that is empty once trimmed.
var ErrNoName = errors.New("greet: no name")

// Greeting returns the greeting for name.
func Greeting(name string) (string, error) {
	name = strings.TrimSpace(name)
	if name == "" {
		return "", ErrNoName
	}
	return "hello, " + name, nil
}
