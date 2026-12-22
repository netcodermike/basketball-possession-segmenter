# Basketball Possession Segmenter

Reconstruct possession spans and points from an explicit synthetic event log, with turnover and period-break handling.

![Sample run from Basketball Possession Segmenter](docs/demo.webp)

## Run

Install .NET 8 SDK and runtime. Run these commands from the repository root.

```sh
dotnet build --nologo
dotnet bin/Debug/net8.0/App.dll sample.json
```

Replace `sample.json` with a JSON file following the same structure. The app prints a JSON report to standard output.

List exactly two team labels. Each period supplies its length, starting team, and ordered events with time remaining in whole seconds. Equal timestamps follow their order in the log. The current team can register a turnover or score one to three points. A score changes possession unless `retain_possession` is true. Possessions end at a turnover, a possession-changing score, or the end of a period. An empty new possession at the buzzer is omitted. This deliberately simplified model expects a preclassified log and uses synthetic data.

## Verify

Run `python check.py` with Python 3.11 or newer after the build step when applicable. The check verifies the bundled scenario and confirms that an invalid input returns an error.

## Report field `longest_possession_seconds`

Longest possession in seconds across all periods, including possessions ending at the buzzer.

Every JSON object must have unique field names, including nested records.
