"""Project a pinned, anonymous F1DB release into the offline Archive index and detail assets."""

import argparse
import gzip
import hashlib
import io
import json
import tarfile
from datetime import date
from pathlib import Path

TABLES = ("races", "races-race-results", "grands-prix", "circuits", "countries", "drivers", "constructors")
DETAIL_TABLES = (
    "races",
    "races-race-results",
    "races-qualifying-results",
    "races-pit-stops",
    "grands-prix",
    "circuits",
    "drivers",
    "constructors",
)
MAX_ARCHIVE_BYTES = 12 * 1024 * 1024
MAX_MEMBER_BYTES = 32 * 1024 * 1024


def load_tables(archive, release, required):
    with archive.open("rb") as source:
        if archive.stat().st_size > MAX_ARCHIVE_BYTES or hashlib.file_digest(source, "sha256").hexdigest() != release["sha256"]:
            raise ValueError("F1DB archive failed size or SHA-256 verification")
        source.seek(0)
        with tarfile.open(fileobj=source, mode="r:gz") as tar:
            tables = {}
            for table in required:
                member = tar.getmember(f"package/data/f1db-{table}.json")
                if not member.isfile() or not 0 < member.size <= MAX_MEMBER_BYTES:
                    raise ValueError(f"Invalid F1DB table: {table}")
                content = tar.extractfile(member)
                if content is None:
                    raise ValueError(f"Unreadable F1DB table: {table}")
                with content:
                    try:
                        tables[table] = json.load(content)
                    except (ValueError, OSError) as error:
                        raise ValueError(f"Invalid JSON in F1DB table: {table}") from error
    return tables


def project(archive, release):
    tables = load_tables(archive, release, TABLES)

    def index(table):
        return {row["id"]: row for row in tables[table]}

    grands_prix = index("grands-prix")
    circuits = index("circuits")
    countries = index("countries")
    drivers = index("drivers")
    constructors = index("constructors")
    winners = {}
    for result in tables["races-race-results"]:
        if result["positionNumber"] == 1:
            winners.setdefault(result["raceId"], []).append(result)

    rows = []
    rounds = set()
    dates = set()
    try:
        for race in tables["races"]:
            year, round_number = race["year"], race["round"]
            if 1950 <= year <= 1960 and race["circuitId"] == "indianapolis":
                continue
            day = date.fromisoformat(race["date"])
            if day.year != year or year < 1950 or round_number < 1:
                raise ValueError("Invalid F1DB race identity")
            key = (year, round_number)
            if key in rounds or day in dates:
                raise ValueError(f"Duplicate F1DB race identity: {key}, {day}")
            rounds.add(key)
            dates.add(day)
            results = winners[race["id"]]
            if any((w["year"], w["round"]) != key for w in results):
                raise ValueError(f"F1DB winner has a different race identity: {key}")
            people = [{"driver": drivers[w["driverId"]]["name"],
                       "constructor": constructors[w["constructorId"]]["name"]} for w in results]
            if len({w["driver"] for w in people}) != len(people) or any(
                not all(isinstance(value, str) and value.strip() for value in w.values()) for w in people
            ):
                raise ValueError(f"Invalid F1DB winners: {key}")
            circuit = circuits[race["circuitId"]]
            rows.append({"season": year, "round": round_number, "date": day.isoformat(),
                         "raceName": grands_prix[race["grandPrixId"]]["fullName"],
                         "circuitId": race["circuitId"], "circuitName": circuit["fullName"],
                         "country": countries[circuit["countryId"]]["name"],
                         "laps": race["laps"], "winningTime": results[0]["time"], "winners": people})
    except KeyError as error:
        raise ValueError(f"Missing F1DB race field or reference: {error}") from error

    rows.sort(key=lambda row: row["date"])
    observed = (len(rows), len({row["season"] for row in rows}),
                sum(len(row["winners"]) > 1 for row in rows), rows[-1]["date"] if rows else None)
    expected = (release["races"], release["seasons"], release["sharedWins"], release["through"])
    if observed != expected:
        raise ValueError(f"Unexpected F1DB coverage: {observed}; expected {expected}")
    return {"version": release["version"], "races": rows}


def project_details(archive, release):
    """Project classification, qualifying and pit-stop rows for every retained race."""
    tables = load_tables(archive, release, DETAIL_TABLES)

    def index(table):
        return {row["id"]: row for row in tables[table]}

    grands_prix = index("grands-prix")
    circuits = index("circuits")
    drivers = index("drivers")
    constructors = index("constructors")
    results = {}
    for row in tables["races-race-results"]:
        results.setdefault(row["raceId"], []).append(row)
    qualifying = {}
    for row in tables["races-qualifying-results"]:
        qualifying.setdefault(row["raceId"], []).append(row)
    stops = {}
    for row in tables["races-pit-stops"]:
        stops.setdefault(row["raceId"], []).append(row)

    rows = []
    rounds = set()
    dates = set()
    try:
        for race in tables["races"]:
            year, round_number = race["year"], race["round"]
            if 1950 <= year <= 1960 and race["circuitId"] == "indianapolis":
                continue
            day = date.fromisoformat(race["date"])
            if day.year != year or year < 1950 or round_number < 1:
                raise ValueError("Invalid F1DB race identity")
            key = (year, round_number)
            if key in rounds or day in dates:
                raise ValueError(f"Duplicate F1DB race identity: {key}, {day}")
            rounds.add(key)
            dates.add(day)
            circuit = circuits[race["circuitId"]]
            race_name = grands_prix[race["grandPrixId"]]["fullName"]
            circuit_name = circuit["fullName"]

            classification = []
            for row in sorted(results.get(race["id"], []), key=lambda r: r["positionDisplayOrder"]):
                position = str(row.get("positionText") or row.get("positionNumber") or "?")
                status = row.get("reasonRetired") or ("Finished" if position.isdigit() else position)
                classification.append({
                    "position": position,
                    "driver": drivers[row["driverId"]]["name"],
                    "constructor": constructors[row["constructorId"]]["name"],
                    "grid": row.get("gridPositionNumber"),
                    "laps": row.get("laps"),
                    "points": row.get("points") or 0,
                    "status": status,
                })
            if not classification:
                raise ValueError(f"Missing F1DB race results: {key}")

            qualifiers = []
            for row in sorted(qualifying.get(race["id"], []), key=lambda r: r["positionDisplayOrder"]):
                qualifiers.append({
                    "position": str(row.get("positionText") or row.get("positionNumber") or "?"),
                    "driver": drivers[row["driverId"]]["name"],
                    "q1": row.get("q1") or row.get("time") or "",
                    "q2": row.get("q2") or "",
                    "q3": row.get("q3") or "",
                })

            pit_stops = []
            for row in sorted(stops.get(race["id"], []), key=lambda r: r["positionDisplayOrder"]):
                millis = row.get("timeMillis")
                pit_stops.append({
                    "driver": drivers[row["driverId"]]["name"],
                    "lap": row.get("lap"),
                    "stop": row.get("stop"),
                    "seconds": millis / 1000.0 if millis is not None else None,
                })

            rows.append({
                "season": year,
                "round": round_number,
                "date": day.isoformat(),
                "raceName": race_name,
                "circuitName": circuit_name,
                "classification": classification,
                "qualifying": qualifiers,
                "pitStops": pit_stops,
            })
    except KeyError as error:
        raise ValueError(f"Missing F1DB detail field or reference: {error}") from error

    rows.sort(key=lambda row: (row["date"], row["season"], row["round"]))
    observed = (len(rows), len({row["season"] for row in rows}), rows[-1]["date"] if rows else None)
    expected = (release["races"], release["seasons"], release["through"])
    if observed != expected:
        raise ValueError(f"Unexpected F1DB detail coverage: {observed}; expected {expected}")
    return {"version": release["version"], "races": rows}


def write_gzip(payload, output):
    buffer = io.BytesIO()
    with gzip.GzipFile(fileobj=buffer, mode="wb", mtime=0) as compressed:
        compressed.write(json.dumps(payload, ensure_ascii=False, separators=(",", ":")).encode())
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_bytes(buffer.getvalue())
    return buffer.tell()


def generate(archive, release, output, detail_output=None):
    payload = project(archive, release)
    written = write_gzip(payload, output)
    print(f"F1DB {release['version']}: {len(payload['races'])} races, {written} bytes")
    if detail_output is not None:
        details = project_details(archive, release)
        detail_written = write_gzip(details, detail_output)
        print(f"F1DB {release['version']} detail: {len(details['races'])} races, {detail_written} bytes")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archive", required=True, type=Path)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--detail-output", type=Path)
    args = parser.parse_args()
    try:
        release = json.loads(Path(__file__).with_name("f1db-release.json").read_text(encoding="utf-8"))
        generate(args.archive, release, args.output, args.detail_output)
    except (ValueError, KeyError, OSError, tarfile.TarError) as error:
        parser.exit(1, f"Archive seed was not generated: {error}\n")


if __name__ == "__main__":
    main()
