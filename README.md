# TradingView Indicators

A collection of custom Pine Script indicators for TradingView. Each indicator lives in its own folder under [`indicators/`](./indicators) with its source `.pine` file and a community-ready README.

## Indicators

| Name | Description |
|---|---|
| [Multi-Anchored VWAP](./indicators/anchored-vwap/) | Daily High/Low VWAP pair anchored to a configurable time-of-day, a 09:30 ET RTH open line, plus 5 configurable extra anchored VWAPs (recurring or one-shot), each with optional std-dev bands. [ATAS port](./atas/anchored-vwap/) available. |

## How to use any indicator in this repo

1. Open the indicator's folder under [`indicators/`](./indicators).
2. Open the `.pine` file and copy its contents.
3. In TradingView, open **Pine Editor**, paste, **Save**, **Add to chart**.
4. Open the indicator's settings dialog to configure inputs. See the indicator's README for parameter details.

## Repo layout

```
tradingview-indicators/
├── README.md                          # this file
├── indicators/
│   └── <indicator-name>/
│       ├── <indicator-name>.pine      # Pine Script source
│       └── README.md                  # community-ready docs
└── atas/
    └── <indicator-name>/
        ├── <ClassName>.cs             # ATAS / ATAS X C# port (compile to DLL)
        └── README.md                  # install + config for ATAS
```

## Conventions

- Pine Script version: `//@version=6`.
- Each indicator folder is self-contained: source + README.
- READMEs include a "Publishing to the TradingView community" section with a copy-paste-ready description for the script publication form.
