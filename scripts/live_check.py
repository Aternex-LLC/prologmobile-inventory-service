import calendar
import decimal
import re
import json
import os
import pathlib
import subprocess
import sys
import threading
import time
import urllib.parse
import urllib.request

APP = pathlib.Path(__file__).resolve().parent.parent
OUT = pathlib.Path(os.environ.get("LIVE_CHECK_OUT", APP / "live-check"))
API_URL = "http://127.0.0.1:5192"
SERVICE = APP / "src/Inventory.Api/bin/Release/net10.0/Inventory.Api.dll"


class NoRedirects(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


OPENER = urllib.request.build_opener(NoRedirects)
PROBLEMS = {"BadBody", "ConflictingRecord", "CountMismatch", "InvalidRecord", "PageMismatch", "RateLimited", "Saturated", "SnapshotTimeout", "TooManyPages", "UpstreamStatus", "UpstreamTimeout", "UpstreamUnreachable", "ValueOverflow"}


def upstream_pages(base: str, key: str, header: str) -> list[dict]:
    pages, page = [], 1
    while True:
        body = None
        for _ in range(6):
            request = urllib.request.Request(f"{base}api/records?page={page}&pageSize=25", headers={header: key})
            try:
                with OPENER.open(request, timeout=30) as response:
                    body = json.loads(response.read(), parse_float=decimal.Decimal)
                break
            except urllib.error.HTTPError as error:
                if error.code != 429:
                    raise
                time.sleep(float(error.headers.get("Retry-After") or 10))
        if body is None:
            raise RuntimeError(f"page {page}: still rate limited after 6 attempts")
        if not all(isinstance(body.get(name), int) and not isinstance(body.get(name), bool) and 0 <= body[name] <= 10_000_000 for name in ("page", "pageSize", "totalPages", "totalRecords")) or not isinstance(body.get("records"), list):
            raise RuntimeError(f"page {page}: page metadata is not a set of bounded integers with a record list")
        if body.get("page") != page:
            raise RuntimeError(f"page {page}: the upstream answered a different page number")
        if pages and (body["totalPages"], body["totalRecords"]) != (pages[0]["totalPages"], pages[0]["totalRecords"]):
            raise RuntimeError(f"page {page} changed the totals")
        pages.append(body)
        if page >= body["totalPages"]:
            return pages
        page += 1


TIMESTAMP = re.compile(r"(\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d)(?:\.(\d{1,7}))?(Z|\+00:00)")


def instant(text: str) -> int:
    match = TIMESTAMP.fullmatch(text.strip())
    if match is None:
        raise ValueError(f"not a UTC timestamp: {text!r}")
    seconds = calendar.timegm(time.strptime(match.group(1), "%Y-%m-%dT%H:%M:%S"))
    return seconds * 10_000_000 + int((match.group(2) or "").ljust(7, "0"))


def expected(pages: list[dict]) -> dict:
    records = {}
    for page in pages:
        for record in page["records"]:
            if record["id"] in records and records[record["id"]] != record:
                raise RuntimeError("a record arrives twice with different contents")
            records[record["id"]] = record
    if len(records) != pages[0]["totalRecords"]:
        raise RuntimeError("the distinct record count differs from the reported total")
    global PLACES
    PLACES = money_places(record["price"] for record in records.values())
    groups: dict[str, list[dict]] = {}
    excluded = []
    for record in records.values():
        reason = reason_for(record)
        if reason:
            excluded.append((record["id"], record["name"].strip().upper(), record["category"].strip().upper(), cents(record["price"]), usd(record["price"]), record["quantity"], instant(record["lastUpdated"]), reason))
        else:
            groups.setdefault(record["category"].strip().upper(), []).append(record)
    result = {}
    for category, items in sorted(groups.items()):
        newest = sorted(items, key=lambda r: (-instant(r["lastUpdated"]), r["id"]))[0]
        total = cents(sum(decimal.Decimal(str(r["price"])) * r["quantity"] for r in items))
        result[category] = {"total": total, "count": len(items), "newest": (newest["id"], newest["name"].strip().upper(), instant(newest["lastUpdated"])),
                            "display": usd(total), "items": [(r["id"], r["name"].strip().upper(), cents(r["price"]), usd(r["price"]), r["quantity"], instant(r["lastUpdated"])) for r in sorted(items, key=lambda r: r["id"])]}
    result["(excluded)"] = sorted(excluded, key=lambda entry: entry[0])
    return result


PLACES = 2


def money_places(prices) -> int:
    return min(6, max([2, *(max(0, -decimal.Decimal(str(price)).as_tuple().exponent) for price in prices)]))


def cents(value) -> decimal.Decimal:
    return decimal.Decimal(str(value)).quantize(decimal.Decimal(1).scaleb(-PLACES), rounding=decimal.ROUND_HALF_UP)


def usd(value) -> str:
    amount = cents(value)
    return ("-" if amount < 0 else "") + f"${abs(amount):,.{PLACES}f}"


def reason_for(record: dict) -> str | None:
    if record["category"].strip().upper() == "DISCONTINUED":
        return "Category is discontinued"
    if record["quantity"] <= 0:
        return "Quantity is zero" if record["quantity"] == 0 else "Quantity is negative"
    if decimal.Decimal(str(record["price"])) <= 0:
        return "Price is zero" if decimal.Decimal(str(record["price"])) == 0 else "Price is negative"
    return None


def usable_base(base: str) -> bool:
    parts = urllib.parse.urlsplit(base)
    local = parts.hostname in ("127.0.0.1", "localhost", "::1")
    return (parts.scheme == "https" or (parts.scheme == "http" and local)) and bool(parts.hostname) and "@" not in parts.netloc and not (parts.query or parts.fragment) and base.endswith("/")


def main() -> int:
    try:
        return check()
    except RuntimeError as error:
        print("LIVE CHECK FAILED:", error)
    except Exception as error:
        print("LIVE CHECK FAILED:", type(error).__name__)
    return 1


def load_env(path: pathlib.Path) -> None:
    if not path.is_file():
        return
    for line in path.read_text().splitlines():
        name, separator, value = line.partition("=")
        name = name.strip()
        if separator and name and not name.startswith("#") and name not in os.environ:
            os.environ[name] = value.strip()


def ensure_built() -> bool:
    if SERVICE.is_file():
        return True
    for command in (["bash", "scripts/generate.sh"], ["dotnet", "build", "src/Inventory.Api/Inventory.Api.csproj", "-c", "Release", "--nologo", "-v", "q"]):
        result = subprocess.run(command, cwd=APP, capture_output=True, text=True)
        if result.returncode != 0:
            print(f"service build failed: {' '.join(command)}\n{(result.stdout + result.stderr)[-2000:]}")
            return False
    return SERVICE.is_file()


def check() -> int:
    load_env(APP / ".env")
    base, key, header = os.environ.get("Upstream__BaseUrl", "").strip(), os.environ.get("Upstream__ApiKey", ""), os.environ.get("Upstream__ApiKeyHeader", "X-Api-Key")
    if not base or not key:
        print("LIVE CHECK BLOCKED: set Upstream__BaseUrl and Upstream__ApiKey to the real upstream; ask the owner for them rather than skipping")
        return 2
    if not usable_base(base) or not re.fullmatch(r"[A-Za-z0-9-]+", header):
        print("LIVE CHECK BLOCKED: Upstream__BaseUrl must be an https URL ending in / (plain http only for this machine) with no user, query or fragment, and the header a plain header name")
        return 2
    OUT.mkdir(parents=True, exist_ok=True)
    if not ensure_built():
        return 1
    pages = upstream_pages(base, key, header)
    want = expected(pages)
    process = subprocess.Popen(["dotnet", str(SERVICE), "--urls", API_URL], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
                               env={**os.environ, "DOTNET_ENVIRONMENT": "Production", "Upstream__BaseUrl": base})
    ready = threading.Event()
    log = (OUT / "api.log").open("w")
    def drain() -> None:
        for line in process.stdout:
            log.write(line); log.flush()
            if "Now listening on" in line:
                ready.set()
    threading.Thread(target=drain, daemon=True).start()
    try:
        if not ready.wait(5):
            print("service did not start"); return 1
        started = time.time()
        try:
            with urllib.request.urlopen(API_URL + "/inventory/categories", timeout=120) as response:
                status, body = response.status, response.read()
        except urllib.error.HTTPError as error:
            status, body = error.code, error.read()
        seconds = round(time.time() - started, 2)
    finally:
        process.terminate()
        process.wait(timeout=5)
    (OUT / "response.json").write_bytes(body)
    if status != 200:
        problem = json.loads(body).get("problem", "") if body[:1] == b"{" else ""
        problem = problem if problem in PROBLEMS else "unrecognised"
        print("LIVE CHECK FAILED: status", status, problem); return 1
    categories = json.loads(body, parse_float=decimal.Decimal)["categories"]
    names = [c["category"] for c in categories]
    if len(names) != len(set(names)):
        print("LIVE CHECK FAILED: a category appears twice"); return 1
    got = {c["category"]: {"total": decimal.Decimal(str(c["totalInventoryValue"])), "count": c["availableRecordCount"], "newest": (c["mostRecentlyUpdated"]["id"], c["mostRecentlyUpdated"]["name"], instant(c["mostRecentlyUpdated"]["lastUpdated"])),
                           "display": c["totalInventoryValueDisplay"], "items": [(i["id"], i["name"], decimal.Decimal(str(i["price"])), i["priceDisplay"], i["quantity"], instant(i["lastUpdated"])) for i in c["items"]]} for c in categories}
    got["(excluded)"] = [(e["id"], e["name"], e["category"], decimal.Decimal(str(e["price"])), e["priceDisplay"], e["quantity"], instant(e["lastUpdated"]), e["reason"])
                         for e in json.loads(body, parse_float=decimal.Decimal)["excludedItems"]]
    differences = [name for name in sorted(set(want) | set(got)) if want.get(name) != got.get(name)]
    raw = [r for p in pages for r in p["records"]]
    seen, repeats = set(), 0
    for record in raw:
        repeats += record["id"] in seen
        seen.add(record["id"])
    result = {"status": status, "upstream_pages": len(pages), "records_per_page": [len(p["records"]) for p in pages], "records_returned": len(raw), "distinct_records": len(seen), "repeated_records": repeats,
              "category_spellings": len({r["category"] for r in raw}), "categories": len(got) - 1, "excluded": len(got["(excluded)"]),
              "total": str(sum((c["total"] for name, c in got.items() if name != "(excluded)"), decimal.Decimal(0))), "seconds": seconds, "differences": len(differences)}
    (OUT / "upstream-pages.json").write_text(json.dumps([{"page": p["page"], "pageSize": p["pageSize"], "totalPages": p["totalPages"], "totalRecords": p["totalRecords"], "records": len(p["records"])} for p in pages], indent=1))
    (OUT / "summary.json").write_text(json.dumps(result, indent=1))
    print(json.dumps(result))
    return 0 if not differences else 1


if __name__ == "__main__":
    sys.exit(main())
