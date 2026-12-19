import hashlib
import importlib
import io
import json
import tarfile
import tempfile
import unittest
from pathlib import Path

# unittest discovery adds this script directory to sys.path.
generator = importlib.import_module("generate")


class ArchiveSeedTests(unittest.TestCase):
    def setUp(self):
        self.directory = tempfile.TemporaryDirectory()
        self.addCleanup(self.directory.cleanup)
        self.source = Path(self.directory.name) / "fixture.tgz"
        self.output = Path(self.directory.name) / "seed.gz"
        self.detail_output = Path(self.directory.name) / "detail.gz"
        self.tables = {
            "races": [race(1, 1950, "1950-05-30"), race(2, 2000, "2000-09-24")],
            "races-race-results": [win(2, "one"), win(2, "two")],
            "races-qualifying-results": [
                {"raceId": 2, "year": 2000, "round": 1, "positionDisplayOrder": 1, "positionText": "1",
                 "driverId": "one", "q1": "1:20.000", "q2": "1:19.000", "q3": "1:18.000", "time": None},
            ],
            "races-pit-stops": [
                {"raceId": 2, "year": 2000, "round": 1, "positionDisplayOrder": 1, "driverId": "one",
                 "stop": 1, "lap": 12, "timeMillis": 24500},
            ],
            "grands-prix": [{"id": "us", "fullName": "United States Grand Prix"}],
            "circuits": [{"id": "indianapolis", "fullName": "Indianapolis", "countryId": "usa"}],
            "countries": [{"id": "usa", "name": "United States"}],
            "drivers": [{"id": "one", "name": "Driver One"}, {"id": "two", "name": "Driver Two"}],
            "constructors": [{"id": "team", "name": "Team"}],
        }
        self.release = {"version": "v2000.0.0", "races": 1, "seasons": 1,
                        "sharedWins": 1, "through": "2000-09-24"}

    def write_fixture(self):
        with tarfile.open(self.source, "w:gz") as archive:
            for table, rows in self.tables.items():
                content = json.dumps(rows).encode()
                member = tarfile.TarInfo(f"package/data/f1db-{table}.json")
                member.size = len(content)
                archive.addfile(member, io.BytesIO(content))
        self.release["sha256"] = hashlib.sha256(self.source.read_bytes()).hexdigest()

    def test_shared_win_is_one_race_and_only_early_indianapolis_is_excluded(self):
        self.write_fixture()
        rows = generator.project(self.source, self.release)["races"]
        self.assertEqual(len(rows), 1)
        self.assertEqual((rows[0]["season"], rows[0]["raceName"]), (2000, "United States Grand Prix"))
        self.assertEqual(rows[0]["winners"], [{"driver": "Driver One", "constructor": "Team"},
                                             {"driver": "Driver Two", "constructor": "Team"}])

    def test_missing_winner_duplicate_race_or_missing_driver_preserves_previous_seed(self):
        for fault in ("winner", "duplicate", "driver"):
            with self.subTest(fault=fault):
                cases = {"winner": ("races-race-results", []),
                         "duplicate": ("races", [race(2, 2000, "2000-09-24"), race(3, 2000, "2000-09-25")]),
                         "driver": ("drivers", [])}
                key, changed = cases[fault]
                original = self.tables[key]
                self.tables[key] = changed
                self.write_fixture()
                self.tables[key] = original
                self.output.write_bytes(b"previous seed")
                with self.assertRaises(ValueError):
                    generator.generate(self.source, self.release, self.output)
                self.assertEqual(self.output.read_bytes(), b"previous seed")

    def test_detail_projection_carries_classification_qualifying_and_pit_stops(self):
        self.write_fixture()
        rows = generator.project_details(self.source, self.release)["races"]
        self.assertEqual(len(rows), 1)
        race = rows[0]
        self.assertEqual((race["season"], race["raceName"], race["circuitName"]),
                         (2000, "United States Grand Prix", "Indianapolis"))
        self.assertEqual(race["classification"], [
            {"position": "1", "driver": "Driver One", "constructor": "Team", "grid": 1,
             "laps": 73, "points": 25, "status": "Finished"},
            {"position": "1", "driver": "Driver Two", "constructor": "Team", "grid": 1,
             "laps": 73, "points": 25, "status": "Finished"},
        ])
        self.assertEqual(race["qualifying"][0]["q3"], "1:18.000")
        self.assertEqual(race["pitStops"][0]["seconds"], 24.5)

    def test_detail_rejects_missing_driver_or_race_results_preserving_previous_asset(self):
        for fault in ("driver", "results"):
            with self.subTest(fault=fault):
                original = list(self.tables["races-race-results"])
                if fault == "driver":
                    self.tables["races-race-results"] = [win(2, "missing")]
                else:
                    self.tables["races-race-results"] = []
                self.write_fixture()
                self.tables["races-race-results"] = original
                self.detail_output.write_bytes(b"previous detail")
                with self.assertRaises(ValueError):
                    generator.generate(self.source, self.release, self.output, self.detail_output)
                self.assertEqual(self.detail_output.read_bytes(), b"previous detail")

    def test_digest_mismatch_and_reproducibility(self):
        self.write_fixture()
        generator.generate(self.source, self.release, self.output, self.detail_output)
        expected = self.output.read_bytes()
        expected_detail = self.detail_output.read_bytes()
        generator.generate(self.source, self.release, self.output, self.detail_output)
        self.assertEqual(self.output.read_bytes(), expected)
        self.assertEqual(self.detail_output.read_bytes(), expected_detail)
        with self.assertRaisesRegex(ValueError, "SHA-256"):
            generator.generate(self.source, {**self.release, "sha256": "0" * 64}, self.output, self.detail_output)
        self.assertEqual(self.output.read_bytes(), expected)
        self.assertEqual(self.detail_output.read_bytes(), expected_detail)


def race(race_id, year, date):
    return {"id": race_id, "year": year, "round": 1, "date": date, "grandPrixId": "us",
            "circuitId": "indianapolis", "laps": 73}


def win(race_id, driver):
    return {"raceId": race_id, "year": 2000, "round": 1, "positionNumber": 1,
            "positionDisplayOrder": 1, "positionText": "1", "gridPositionNumber": 1,
            "laps": 73, "points": 25, "driverId": driver, "constructorId": "team",
            "time": "1:30:00.000"}
