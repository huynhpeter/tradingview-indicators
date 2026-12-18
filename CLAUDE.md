# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this repo is

A collection of custom Pine Script indicators for TradingView, for personal use and community publishing. There is no build system, linter, or test suite — Pine Script only compiles inside TradingView's Pine Editor, so verification is manual: the user pastes the `.pine` file into the Pine Editor and adds it to a chart.

## Structure and conventions

- Each indicator is self-contained in `indicators/<indicator-name>/` with exactly two files:
  - `<indicator-name>.pine` — the source
  - `README.md` — community-ready docs
- ATAS / ATAS X ports live separately in `atas/<indicator-name>/` (`<ClassName>.cs`, `<ClassName>.csproj`, `README.md`). Build with `dotnet build -c Release -p:Deploy=true` (.NET 10; references the DLLs in `/Applications/ATAS X.app/Contents/MonoBundle`). When changing a Pine indicator's features or inputs, mirror the change in its ATAS port if one exists.
- Pine Script version is `//@version=6` for all indicators.
- The root `README.md` has an indicators table; add a row when adding a new indicator.
- Each indicator README includes: features, installation, a configuration table mirroring the input groups, example configurations, notes/caveats, and a "Publishing to the TradingView community" section with a copy-paste-ready description, suggested title, and tags for the TradingView publication form. Keep the README's configuration table in sync when changing inputs in the `.pine` file.

## Pine Script patterns used here

- Pine has no loops over inputs or arrays of plots — repeated features (e.g. the 5 extra VWAP slots in `anchored-vwap.pine`) are written as duplicated blocks with numbered variable prefixes (`e1_`, `e2_`, …). When editing one slot, apply the same change to all slots.
- `plot()` calls must be at global scope with a `series` argument; conditional display is done via `condition ? value : na`, not by conditionally calling `plot()`.
- Recurring time-of-day anchors use `input.session` strings (`HHMM-HHMM`) plus a timezone dropdown, detected via the na→non-na transition of `time(timeframe.period, session, tz)`. One-shot anchors use `input.time` timestamps.
- Inputs are organized with `group =` so the settings dialog groups by anchor/slot.
