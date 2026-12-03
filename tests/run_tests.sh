#!/bin/sh
set -e
ROOT="$(cd "$(dirname "$0")/.." && pwd)"

echo "1) Compiling and running tests/suite.ys..."
"$ROOT/ysc" "$ROOT/tests/suite.ys" -o "$ROOT/tests/suite"
OUT_SUITE="$("$ROOT/tests/suite")"
EXPECTED_SUITE="arith:16,26,3,1,2
magic:42
fact5:120
7:9
while:6
for_exit:10
sel:2
logic:ok"

if [ "$OUT_SUITE" != "$EXPECTED_SUITE" ]; then
  echo "FAIL suite.ys!"
  echo "Expected:"
  echo "$EXPECTED_SUITE"
  echo "Got:"
  echo "$OUT_SUITE"
  exit 1
fi
echo "PASS suite.ys"

echo "2) Compiling and running examples/demo.ys..."
"$ROOT/ysc" "$ROOT/examples/demo.ys" -o "$ROOT/examples/demo"
OUT_DEMO="$(printf "Y#\n" | "$ROOT/examples/demo")"
echo "$OUT_DEMO" | grep -q "Awesome language!"
echo "$OUT_DEMO" | grep -q "Sum 1..5 = 15"
echo "$OUT_DEMO" | grep -q "1234 is valid!"
echo "PASS demo.ys"

echo "3) Compiling and running examples/portal.ys..."
"$ROOT/ysc" "$ROOT/examples/portal.ys" -o "$ROOT/examples/portal"
OUT_PORTAL="$(printf "1\n1234\n1\n9999\n2\n1\n9\n3\n" | "$ROOT/examples/portal")"
echo "$OUT_PORTAL" | grep -q "Welcome, Admin (1234)!"
echo "$OUT_PORTAL" | grep -q "Access denied. Invalid user ID."
echo "$OUT_PORTAL" | grep -q "Morning Standup at 9:00 AM"
echo "$OUT_PORTAL" | grep -q "Invalid option: 9"
echo "$OUT_PORTAL" | grep -q "Goodbye!"
echo "PASS portal.ys"

echo "All Y# tests passed!"
