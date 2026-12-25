"""Ailoha checks shared by the Windows and Android Facts fixture builds.

Point at a fresh, self-started Debug app built with -p:FactsLoadingUiTest=true.
On Windows use a separate --artifacts-path. On Android select an isolated emulator
and forward its agent port. No existing app is launched, reset, or stopped here.
"""

import argparse
import json
import os
import re
import subprocess
import time
from pathlib import Path
from urllib.request import urlopen

PACKAGE = "org.f1telemetry.factsuitest"
FORBIDDEN = "champions unavailable: provider blocked the request (HTTP 403)"
DRIVER = "Simulated Facts UI fixture"
SUCCESS = json.dumps({"MRData": {"StandingsTable": {"StandingsLists": [{
    "DriverStandings": [{"Driver": {"givenName": DRIVER}, "Constructors": [{"name": "Test team"}],
                         "points": "42", "wins": "2"}]
}]}}})


def wait_for(probe, reason):
    deadline = time.monotonic() + 20
    while time.monotonic() < deadline:
        if result := probe():
            return result
        time.sleep(0.25)
    raise AssertionError(reason)


def descendants(nodes, *, displayed_only=False):
    for node in nodes:
        if displayed_only and not node["state"]["displayed"]:
            continue
        yield node
        yield from descendants(node.get("children") or [], displayed_only=displayed_only)


class FactsChecks:
    def __init__(self, port, output, serial):
        self.port = port
        self.output = output
        self.serial = serial
        self.fixture = None
        self.output.mkdir(parents=True, exist_ok=True)
        assert self.ailoha("device", "app")["packageName"] == PACKAGE, "not the isolated fixture app"

    def ailoha(self, *args):
        platform = "android" if self.serial else "maui"
        result = json.loads(subprocess.check_output(
            ["ailoha", "--platform", platform, "--agent-port", str(self.port), *args], timeout=20))
        assert result.get("success", True) and "error" not in result, result
        return result

    def app_file(self, name, data=None):
        if self.serial:
            prefix = "files/facts-loading-fixture/"
            command = f"cat {prefix}{name}" if data is None else (
                f"cat > {prefix}{name}.tmp && mv {prefix}{name}.tmp {prefix}{name}")
            result = subprocess.run(["adb", "-s", self.serial, "shell", "run-as", PACKAGE, "sh", "-c", f"'{command}'"],
                                    check=data is not None, input=data, text=True, capture_output=True, timeout=5)
            return result.stdout.strip() if result.returncode == 0 else None

        path = Path(os.environ["LOCALAPPDATA"]) / "User Name" / PACKAGE / "Data/facts-loading-fixture" / name
        if data is None:
            return path.read_text().strip() if path.exists() else None
        temporary = path.with_suffix(".tmp")
        temporary.write_text(data)
        temporary.replace(path)

    def hold(self, round_number):
        self.fixture = self.fixture or wait_for(lambda: self.app_file("active"), "fixture not activated")
        assert re.fullmatch(r"[a-f0-9]{32}", self.fixture), "invalid fixture id"
        wait_for(lambda: self.app_file(f"{self.fixture}/{round_number}.request") is not None,
                 f"Facts did not reach the held HTTP request for round {round_number}")
        assert self.app_file(f"{self.fixture}/{round_number}.reply") is None, "start with a fresh fixture process"
        print(f"HTTP round {round_number} held", flush=True)

    def release(self, round_number, reply):
        self.app_file(f"{self.fixture}/{round_number}.reply", reply)

    def visible(self):
        with urlopen(f"http://127.0.0.1:{self.port}/api/v1/ui/tree?depth=30", timeout=6) as response:
            facts = next((node for node in descendants(json.load(response)) if node["type"] == "FactsPage"), None)
        return list(descendants([facts], displayed_only=True)) if facts else []

    def text(self, value):
        return next((node for node in self.visible() if node.get("text") == value), None)

    def containing_text(self, value):
        return next((node["text"] for node in self.visible() if value in (node.get("text") or "")), None)

    def skeleton(self):
        return any(node.get("automationId") == "facts.loading" for node in self.visible())

    def latest_seasons(self):
        # Ailoha can expose duplicate or extra realized rows outside the viewport. Compare the leading rows.
        seasons = {node["text"] for node in self.visible() if re.fullmatch(r"[0-9]{4}", node.get("text") or "")}
        return sorted(seasons, reverse=True)[:3]

    def realized_rows(self):
        # Ailoha can expose extra realized rows outside the viewport; compare the leading complete rows.
        texts = [node["text"] for node in self.visible() if (node.get("text") or "").strip()]
        rows = []
        for index, text in enumerate(texts):
            if not re.fullmatch(r"[0-9]{4}", text):
                continue
            values = texts[index + 1:index + 4]
            if len(values) == 3 and not any(re.fullmatch(r"[0-9]{4}", value) for value in values):
                rows.append((text, *values))
            if len(rows) == 3:
                break
        return rows

    def spinners(self):
        return [node for node in self.visible() if node["type"] == "ActivityIndicator"]

    def spinner(self):
        return bool(self.spinners())

    def capture(self, name):
        (self.output / f"{name}.json").write_text(json.dumps(self.visible(), indent=2))
        self.ailoha("ui", "screenshot", "--output", str(self.output / f"{name}.png"))

    def refresh(self):
        action = self.text("Refresh")
        assert action and action["type"] == "ToolbarItem" and action["state"]["enabled"], "Refresh is not reachable"
        self.ailoha("ui", "tap", action["id"])

    def FactsColdLoadReplacesSkeletonWithProviderFailure(self):
        self.ailoha("ui", "navigate", "facts" if self.serial else "//facts")
        self.hold(1)
        self.capture("cold-held")
        assert not self.latest_seasons(), "champions appeared before the cold request settled"
        assert self.skeleton(), "facts.loading is missing while the cold HTTP request is held"
        assert self.text("World champions by season from Jolpica. More records are in the toolbar menu."), "Facts intro is hidden"
        assert not self.spinners(), "duplicate cold spinner"
        self.release(1, "403")
        wait_for(lambda: self.text(FORBIDDEN) and not self.skeleton(), "cold load did not settle to the HTTP 403")
        assert not self.latest_seasons(), "champions appeared after the cold HTTP 403"
        assert self.text("Refresh"), "Refresh disappeared after the HTTP 403"
        self.capture("cold-refused")
        print("PASS FactsColdLoadReplacesSkeletonWithProviderFailure", flush=True)

    def FactsRefreshKeepsCachedChampionsVisible(self):
        self.refresh()
        self.hold(2)
        self.release(2, SUCCESS)
        rows = wait_for(lambda: self.realized_rows() if self.text(DRIVER) else [], "successful retry did not populate champions")
        assert len(rows) == 3 and len({row[0] for row in rows}) == 3, f"expected three leading champions, found {rows}"
        source_prefix = "source Jolpica · cached "
        source = wait_for(lambda: self.containing_text(source_prefix), "successful snapshot has no source or age")
        original_source = source[source.index(source_prefix):]
        self.capture("success")
        # The app formats cache time to the minute. Cross a minute boundary before the failed attempt.
        time.sleep(61 - time.time() % 60)
        self.refresh()
        self.hold(3)
        assert not self.skeleton() and self.realized_rows() == rows and self.text(DRIVER), "held refresh hid cached rows"
        wait_for(lambda: len(self.spinners()) == 1,
                 "expected one compact refresh indicator while the refresh is held")
        held_source = self.containing_text(original_source)
        self.capture("cached-held")
        self.release(3, "403")
        wait_for(lambda: self.containing_text(f"showing cached champions · {FORBIDDEN}"), "cached HTTP 403 status is missing")
        assert not self.skeleton() and self.realized_rows() == rows and self.text(DRIVER), "refused refresh changed cached rows"
        assert not self.spinners(), "compact refresh indicator did not stop"
        refused_source = self.containing_text(original_source)
        self.capture("cached-refused")
        assert held_source and refused_source, (
            f"original source and timestamp {original_source!r} missing: held={held_source!r}, refused={refused_source!r}")
        print(f"PASS FactsRefreshKeepsCachedChampionsVisible ({original_source})", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--serial", help="ADB serial for an isolated Android emulator")
    options = parser.parse_args()
    checks = FactsChecks(options.port, options.output.resolve(), options.serial)
    checks.FactsColdLoadReplacesSkeletonWithProviderFailure()
    checks.FactsRefreshKeepsCachedChampionsVisible()
