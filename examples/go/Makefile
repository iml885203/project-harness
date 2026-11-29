# `make verify` is the definition of done.
#
# Every quality property is enforced here or in the pipeline, never by asking
# for care: if a rule matters and no target checks it, it is not enforced.

# The language-neutral scripts and hooks (project/common). In a project of its
# own they sit at the root: COMMON := .
COMMON ?= ../../common

# Runs per test. CI sets 2 so a test that depends on order or on timestamp
# resolution fails there, not later on someone else's change.
TEST_COUNT ?= 1

GOLANGCI_VERSION := v2.14.0
GOLANGCI_BIN     := $(CURDIR)/.tools/golangci-lint

.PHONY: help
help:
	@echo "make hooks          point git at the version-controlled hooks"
	@echo "make build          build bin/app"
	@echo "make verify-fast    static checks + tests, no time limit"
	@echo "make verify         definition of done"

# Version-controlled hooks: .git/hooks is per clone, so a hook kept there would
# exist only on whichever machine installed it. Go has no dependency install to
# hang this on, so it stays the one manual step.
.PHONY: hooks
hooks:
	@git config core.hooksPath "$(COMMON)/.githooks"
	@echo "hooks installed: pre-commit runs verify-precommit, pre-push runs verify-prepush"

.PHONY: build
build:
	go build -o bin/app ./cmd/app

# golangci-lint is not a module dependency, so the first step that needs it
# fetches the pinned, checksum-verified release; later runs find it in .tools/.
.PHONY: verify-tools
verify-tools:
	@if ! { [ -x "$(GOLANGCI_BIN)" ] && \
	    "$(GOLANGCI_BIN)" --version 2>/dev/null | grep -q "$(patsubst v%,%,$(GOLANGCI_VERSION))"; }; then \
		scripts/install-golangci.sh $(GOLANGCI_VERSION) "$(CURDIR)/.tools"; \
	fi

.PHONY: verify-fmt
verify-fmt: verify-tools
	@status=0; \
	out="$$("$(GOLANGCI_BIN)" fmt --diff)" || status=$$?; \
	if [ -n "$$out" ]; then \
		printf '%s\n' "$$out" "verify-fmt: run .tools/golangci-lint fmt"; \
		[ "$$status" -ne 0 ] || status=1; \
	fi; \
	exit "$$status"

.PHONY: verify-lint
verify-lint: verify-tools
	go vet ./...
	"$(GOLANGCI_BIN)" run

.PHONY: verify-mod
verify-mod:
	@go mod tidy -diff || { echo "verify-mod: run 'go mod tidy'"; exit 1; }

.PHONY: verify-docs
verify-docs:
	@"$(COMMON)/scripts/verify-docs.sh"

.PHONY: verify-size
verify-size:
	@"$(COMMON)/scripts/verify-size.sh" '*.go' ':!*_test.go'

.PHONY: verify-tracked
verify-tracked:
	@"$(COMMON)/scripts/verify-tracked.sh" bin

.PHONY: verify-agents-md
verify-agents-md:
	@"$(COMMON)/scripts/verify-agents-md.sh"

# The race detector sleeps a second when each test binary exits; there is
# nothing to flush here, so skip it (it would be 1s on every package).
# -v prints each test's own time, which verify-slowest reads.
.PHONY: test-unit
test-unit:
	GORACE=atexit_sleep_ms=0 go test -v -race -shuffle=on -count=$(TEST_COUNT) ./...

# What the hooks run. A hook is a convenience, not a gate: `git commit -n`
# skips it, so the pipeline runs every one of these again.
.PHONY: verify-precommit
verify-precommit: verify-fmt verify-lint verify-mod verify-docs verify-size verify-tracked verify-agents-md

.PHONY: verify-prepush
verify-prepush: build test-unit

.PHONY: verify-fast
verify-fast: verify-precommit verify-prepush

# The definition of done: the same steps as verify-fast, held to the time
# budgets of harness principle 4.
.PHONY: verify
verify:
	@"$(COMMON)/scripts/verify-budget.sh"

# Called by verify-budget.sh after every run: the slowest single tests in the
# captured output LOG, read from the "--- PASS: TestX (1.23s)" lines. A test's
# time excludes waiting for a parallel slot and its subtests report their own,
# so a package of many parallel tests is never one slow unit.
.PHONY: verify-slowest
verify-slowest:
	@awk '$$1 == "---" && $$NF ~ /^\([0-9.]+s\)$$/ { t = $$NF; gsub(/[()s]/, "", t); print t, $$3 }' "$(LOG)" | sort -rn | head -5
