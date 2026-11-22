#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
PROJECT="$SCRIPT_DIR/TimeForPill.Tests.csproj"
RESULTS="$SCRIPT_DIR/TestResults"
REPORT="$SCRIPT_DIR/coverage-report"

rm -rf "$RESULTS" "$REPORT"
dotnet test "$PROJECT" \
  --settings "$SCRIPT_DIR/coverage.runsettings" \
  --collect:"XPlat Code Coverage" \
  --results-directory "$RESULTS"

shopt -s nullglob
COVERAGE_FILES=("$RESULTS"/*/coverage.cobertura.xml)
if ((${#COVERAGE_FILES[@]} == 0)); then
  echo "Nije pronađen coverage.cobertura.xml; izvještaj nije generisan." >&2
  exit 1
fi

REPORTS=$(IFS=';'; echo "${COVERAGE_FILES[*]}")
reportgenerator \
  "-reports:$REPORTS" \
  "-targetdir:$REPORT" \
  "-reporttypes:Html;TextSummary"

echo "HTML izvještaj: $REPORT/index.html"
echo "Tekstualni sažetak: $REPORT/Summary.txt"
