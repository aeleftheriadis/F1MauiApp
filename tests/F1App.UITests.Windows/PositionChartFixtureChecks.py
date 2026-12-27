"""Checks for the Debug DeviceUiFixture build (OpenF1 HTTP fixture).

Point at a fresh, self-started Debug app built with -p:DeviceUiFixture=true. The fixture directory is written
through `adb shell run-as`; requests whose URL contains a rule line in rules.txt are held until a reply is written.
Taps and text assertions use `uiautomator dump`, which gives real screen bounds.
"""

import argparse
import json
import re
import subprocess
import time
import xml.etree.ElementTree as ET
from pathlib import Path

PACKAGE = "org.f1telemetry.devicefixture"
DIR = "files/device-fixture"


def wait_for(probe, reason, timeout=30, interval=0.3):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        if result := probe():
            return result
        time.sleep(interval)
    raise AssertionError(reason)


class Checks:
    def __init__(self, serial, output):
        self.serial = serial
        self.output = output
        self.output.mkdir(parents=True, exist_ok=True)

    def adb(self, *args, timeout=30, data=None):
        return subprocess.run(["adb", "-s", self.serial, *args], input=data, text=True,
                              capture_output=True, timeout=timeout)

    def adb_bytes(self, *args):
        return subprocess.run(["adb", "-s", self.serial, *args], capture_output=True, timeout=30).stdout

    def device_sh(self, command, data=None):
        return subprocess.run(["adb", "-s", self.serial, "shell", "run-as", PACKAGE, "sh", "-c", f"'{command}'"],
                              input=data, text=True, capture_output=True, timeout=15)

    # --- fixture directory ---

    def write(self, rel, text):
        self.device_sh(f"mkdir -p {DIR} && cat > {DIR}/{rel}.tmp && mv {DIR}/{rel}.tmp {DIR}/{rel}", data=text)

    def read(self, rel):
        result = self.device_sh(f"cat {DIR}/{rel} 2>/dev/null")
        return result.stdout if result.returncode == 0 else None

    def exists(self, rel):
        return self.device_sh(f"test -f {DIR}/{rel}").returncode == 0

    def clear_hold(self):
        self.device_sh(f"rm -rf {DIR}/hold")

    def set_rules(self, *rules):
        self.write("rules.txt", "\n".join(rules) + ("\n" if rules else ""))

    def pending(self):
        result = self.device_sh(f"ls {DIR}/hold 2>/dev/null")
        names = [name[:-len(".request")] for name in (result.stdout or "").split() if name.endswith(".request")]
        return [name for name in names if not self.exists(f"hold/{name}.reply")]

    def reply(self, name, payload):
        self.write(f"hold/{name}.reply", json.dumps(payload))

    def wait_request(self, timeout=20):
        return wait_for(lambda: (pending := self.pending())[0] if (pending := self.pending()) else None,
                        "no held OpenF1 request reached the fixture", timeout, 0.2)

    # --- UI via uiautomator ---

    def nodes(self):
        for _ in range(12):
            dump = self.adb("shell", "uiautomator", "dump", "/sdcard/ui.xml", timeout=30)
            if "dumped to" in (dump.stdout or "") or "UI hierchary" in (dump.stdout or ""):
                xml = self.adb("exec-out", "cat", "/sdcard/ui.xml").stdout
                try:
                    root = ET.fromstring(xml)  # noqa: S314 - uiautomator dump of this own device
                except ET.ParseError:
                    continue
                out = []
                for node in root.iter("node"):
                    bounds = [int(v) for v in re.findall(r"\d+", node.get("bounds", "")) or [0, 0, 0, 0]]
                    out.append({
                        "t": node.get("text", ""),
                        "d": node.get("content-desc", ""),
                        "cls": node.get("class", ""),
                        "x1": bounds[0], "y1": bounds[1], "x2": bounds[2], "y2": bounds[3],
                        "cx": (bounds[0] + bounds[2]) // 2, "cy": (bounds[1] + bounds[3]) // 2,
                    })
                self.dismiss_anr(out)
                return out
            time.sleep(1)
        raise AssertionError("uiautomator dump failed")

    def dismiss_anr(self, nodes):
        if any("isn't responding" in n["t"] for n in nodes):
            wait = next((n for n in nodes if n["t"] == "Wait"), None)
            if wait:
                self.adb("shell", "input", "tap", str(wait["cx"]), str(wait["cy"]))
                time.sleep(2)
                raise AssertionError("dismissed a system ANR dialog; retry the dump")

    def wait_node(self, predicate, what, timeout=30):
        return wait_for(lambda: next((n for n in self.nodes() if predicate(n)), None), what, timeout, 0.6)

    def has_text(self, substrs):
        nodes = self.nodes()
        return any(s in n["t"] or s in n["d"] for n in nodes for s in substrs)

    def wait_text(self, substrs, what=None, timeout=30):
        return wait_for(lambda: self.has_text(substrs), what or f"no text {substrs}", timeout, 0.6)

    def wait_status(self, expected, timeout=30):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            if self.has_text([expected]):
                return
            self.swipe_up()
            time.sleep(0.3)
        raise AssertionError(f"position status {expected!r} not reached")

    def tap(self, node):
        self.adb("shell", "input", "tap", str(node["cx"]), str(node["cy"]))

    def swipe_up(self):
        self.adb("shell", "input", "swipe", "540", "1900", "540", "500", "300")
        time.sleep(0.6)

    def capture(self, name):
        (self.output / f"{name}.png").write_bytes(self.adb_bytes("exec-out", "screencap", "-p"))
        (self.output / f"{name}.txt").write_text("\n".join(n["t"] or n["d"] for n in self.nodes()
                                                           if n["t"] or n["d"]), encoding="utf-8")

    # --- app navigation ---

    def launch(self):
        self.adb("shell", "am", "force-stop", PACKAGE)
        # A cold app: payload cache and app data must not carry a previous run's answers.
        self.adb("shell", "pm", "clear", PACKAGE)
        self.device_sh(f"rm -rf {DIR}")
        self.set_rules()
        self.adb("shell", "monkey", "-p", PACKAGE, "-c", "android.intent.category.LAUNCHER", "1")
        self.wait_node(lambda n: n["t"] == "Open race details", "Season screen with Open race details", 90)

    def tap_tab(self, name):
        nodes = self.nodes()
        tab = next((n for n in nodes if n["d"] == name and n["y1"] > 2150), None) \
            or next((n for n in nodes if n["t"] == name and n["y1"] > 2150), None)
        assert tab, f"tab {name} not found"
        self.tap(tab)
        time.sleep(1)

    def open_race(self, round_number):
        self.tap_tab("Season")
        label = f"R{round_number:02d}"
        for _ in range(14):
            nodes = self.nodes()
            marker = next((n for n in nodes if n["t"] == label), None)
            if marker:
                buttons = [n for n in nodes if n["t"] == "Open race details"
                           and 0 < n["cy"] - marker["cy"] < 500 and 150 < n["cy"] < 2120]
                if buttons:
                    self.tap(min(buttons, key=lambda n: n["cy"] - marker["cy"]))
                    time.sleep(2)
                    self.reach_positions()
                    return
            self.swipe_up()
        raise AssertionError(f"could not open round {label}")

    def reach_positions(self):
        for _ in range(16):
            nodes = self.nodes()
            button = next((n for n in nodes if n["t"] == "Build position changes"), None)
            if button and 150 < button["cy"] < 2140:
                return button
            self.swipe_up()
        raise AssertionError("Build position changes not reachable")

    def tap_build(self):
        button = self.reach_positions()
        self.tap(button)
        time.sleep(0.5)

    def answer_until(self, payload, expected, timeout):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            for name in self.pending():
                self.reply(name, payload)
            if self.has_text([expected]):
                return
            self.swipe_up()
            time.sleep(0.3)
        raise AssertionError(f"{expected!r} not reached")

    # --- checks ---

    def check_pre_2023(self):
        self.tap_tab("Archive")
        search = self.wait_node(lambda n: n["cls"].endswith("EditText") and "Search" in n["t"], "archive search")
        self.tap(search)
        time.sleep(0.5)
        self.adb("shell", "input", "text", "British")
        self.adb("shell", "input", "keyevent", "4")
        time.sleep(1.5)
        row = self.wait_node(
            lambda n: n["cls"].endswith("ViewGroup") and "2022" in n["d"] and "British Grand Prix" in n["d"],
            "2022 British Grand Prix row", 20)
        self.tap(row)
        self.wait_node(lambda n: n["t"] == "CLASSIFICATION", "race detail page", 20)
        self.tap_build()
        self.wait_status("position changes unavailable: OpenF1 position data begins in 2023", 20)
        assert not self.pending(), "pre-2023 build contacted the provider through the fixture"
        self.capture("01-pre2023")
        print("PASS Pre2023ExplainsCoverageWithoutRequests", flush=True)

    def check_401(self):
        self.set_rules("api.openf1.org/v1/position")
        self.clear_hold()
        self.open_race(1)
        self.tap_build()
        name = self.wait_request()
        request = self.read(f"hold/{name}.request")
        self.reply(name, {"status": 401, "body": "{}"})
        self.wait_status("OpenF1 restricts anonymous access while a session is live", 20)
        self.capture("02-restricted")
        print(f"PASS RestrictedPositionsExplainLiveSession ({request.split()[-1] if request else name})", flush=True)
        return request or ""

    def check_500(self):
        self.tap_build()
        self.answer_until({"status": 500, "body": "{}"},
                          "position changes unavailable: Internal Server Error", 60)
        self.capture("03-failed")
        print("PASS FailedPositionsReportProviderReason", flush=True)

    def check_empty(self):
        self.tap_build()
        self.answer_until({"status": 200, "body": "[]"},
                          "position changes unavailable: no position samples", 30)
        self.capture("04-empty")
        print("PASS EmptyPositionsExplainMissingSamples", flush=True)

    def check_mid_load_switch(self):
        self.set_rules("api.openf1.org/v1/position")
        self.clear_hold()
        self.adb("shell", "input", "keyevent", "4")
        time.sleep(1.5)
        self.open_race(2)
        self.tap_build()
        old = self.wait_request()
        request = self.read(f"hold/{old}.request") or ""
        match = re.search(r"session_key=(\d+)", request)
        assert match, f"no session_key in {request!r}"
        key = match.group(1)
        # Only the held race's session stays intercepted; the second race goes to the real provider.
        self.set_rules(f"position?session_key={key}")
        self.adb("shell", "input", "keyevent", "4")
        time.sleep(1.5)
        self.open_race(3)
        self.tap_build()
        self.wait_status("samples", 60)
        self.reply(old, {"status": 401, "body": "{}"})
        time.sleep(2)
        self.swipe_up()
        nodes = self.nodes()
        status = [n["t"] for n in nodes if "position changes" in n["t"]]
        assert any("samples" in s for s in status) and not any("unavailable" in s or "restricts" in s for s in status), \
            f"late first-race reply disturbed the second race: {status}"
        self.capture("05-late-reply-ignored")
        print(f"PASS SwitchingRaceCancelsPositionsAndIgnoresLateResponse ({status})", flush=True)

    def check_429(self):
        self.set_rules("api.openf1.org/v1/position")
        self.clear_hold()
        self.adb("shell", "input", "keyevent", "4")
        time.sleep(1.5)
        self.open_race(4)
        self.tap_build()
        self.answer_until({"status": 429, "body": "{}", "retryAfterSeconds": 60},
                          "position changes unavailable: rate limited; retry in 60s", 30)
        self.capture("06-throttled")
        print("PASS ThrottledPositionsShowRetryDelay", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serial", required=True)
    parser.add_argument("--output", type=Path, required=True)
    options = parser.parse_args()
    checks = Checks(options.serial, options.output.resolve())
    checks.launch()
    checks.check_pre_2023()
    checks.check_401()
    checks.check_500()
    checks.check_empty()
    checks.check_mid_load_switch()
    checks.check_429()
