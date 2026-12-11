"""Writes a job summary: one line on success, some detail on failure.

Usage: report.py secrets|dependencies|sast|unit|api|overview
OUTCOME holds the outcome of the step being reported on.
The summary and the raw tool output are also collected in $RUNNER_TEMP/reports,
which the workflow uploads as an artifact.
"""
import json
import os
import re
import shutil
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

TEMP = Path(os.environ.get("RUNNER_TEMP", "."))
OUTCOME = os.environ.get("OUTCOME", "")
MAX_ITEMS = 10
RAW_FILES = {
    "secrets": ["gitleaks.json"],
    "dependencies": ["audit.log"],
    "sast": ["sast-alerts.tsv", "sarif/*.sarif"],
    "unit": ["build.log", "unit.trx"],
    "api": ["build.log", "api.log", "newman.json"],
    "overview": [],
}


def read(name):
    path = TEMP / name
    return path.read_text(errors="replace") if path.exists() else ""


def block(text, limit=600):
    text = text.strip().replace("```", "'''")
    if len(text) > limit:
        text = text[:limit] + " ..."
    return f"```\n{text}\n```"


def listing(items):
    lines = [f"- {item}" for item in items[:MAX_ITEMS]]
    if len(items) > MAX_ITEMS:
        lines.append(f"- ...and {len(items) - MAX_ITEMS} more (see the step log)")
    return "\n".join(lines)


def failed(title, *details):
    return "\n\n".join([f"### ❌ {title}", *[d for d in details if d]])


def passed(text):
    return f"✅ {text}"


def not_run(title, log_name=""):
    errors = sorted(set(re.findall(r"error [A-Z]+\d+: [^\[\n]+", read(log_name)))) if log_name else []
    return failed(
        f"{title} did not run",
        "An earlier step failed. See the step log.",
        listing([f"`{e.strip()}`" for e in errors]) if errors else "",
    )


def secrets():
    report = read("gitleaks.json")
    findings = json.loads(report) if report else []
    if OUTCOME == "success":
        return passed("**Secret scan:** no secrets found in the git history.")
    if not findings:
        return failed("Secret scan failed", "Gitleaks produced no findings list. See the step log.")
    items = [f"`{f['RuleID']}` in `{f['File']}` line {f['StartLine']} (commit `{f['Commit'][:7]}`)" for f in findings]
    return failed(
        f"Secret scan: {len(findings)} finding(s)",
        listing(items),
        "**Next:** change the exposed secret. Removing it from the code does not remove it from history.",
    )


def dependencies():
    if OUTCOME == "success":
        return passed("**Dependency scan:** no known vulnerable NuGet packages.")
    found = sorted(set(re.findall(r"error (NU\d+): ([^\[\n]+)", read("audit.log"))))
    return failed(
        "Dependency scan failed",
        listing([f"`{code}` {text.strip()}" for code, text in found]) or "See the step log.",
        "**Next:** update the package to a fixed version. NU1900 and NU1905 mean the check itself could not run.",
    )


def sast():
    if OUTCOME == "success":
        return passed("**SAST (CodeQL):** no open alerts.")
    if OUTCOME == "skipped":
        return not_run("SAST gate")
    rows = [line.split("\t") for line in read("sast-alerts.tsv").splitlines() if line]
    if not rows:
        return failed("SAST gate failed", "Could not read the alerts. See the step log.")
    items = [f"**{sev}** `{rule}` at `{where}`: {text} ([alert]({url}))" for sev, rule, where, text, url in rows]
    return failed(
        f"SAST: {len(rows)} open alert(s)",
        listing(items),
        "**Next:** fix the code, or dismiss a false positive under Security > Code scanning and rerun.",
    )


def unit():
    if OUTCOME == "skipped":
        return not_run("Unit tests", "build.log")
    path = TEMP / "unit.trx"
    if not path.exists():
        return failed("Unit tests failed", "No test results were written. See the step log.")
    ns = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    root = ET.parse(path).getroot()
    count = root.find(".//t:Counters", ns).attrib
    total, ok = int(count["total"]), int(count["passed"])
    if OUTCOME == "success":
        return passed(f"**Unit tests:** {ok} of {total} passed.")
    if total == 0:
        return failed("Unit tests failed", "No tests were found.")
    details = []
    results = [r for r in root.findall(".//t:UnitTestResult", ns) if r.get("outcome") == "Failed"]
    for result in results[:MAX_ITEMS]:
        message = result.findtext(".//t:Message", "", ns)
        trace = result.findtext(".//t:StackTrace", "", ns).strip().splitlines()
        details.append(f"**{result.get('testName')}**\n\n" + block("\n".join([message, *trace[:3]])))
    return failed(f"Unit tests: {len(results)} of {total} failed", *details)


def api():
    log = "\n".join(read("api.log").splitlines()[-25:])
    log_part = "**Last lines of the API log**\n\n" + block(log, 3000) if log else ""
    report = read("newman.json")
    if re.search(r"error [A-Z]+\d+:", read("build.log")):
        return not_run("API tests", "build.log")
    if OUTCOME == "skipped" or not report:
        return failed("API tests did not complete", "See the step log.", log_part)
    run = json.loads(report)["run"]
    checks = run["stats"]["assertions"]
    if OUTCOME == "success":
        return passed(f"**API tests:** {checks['total']} assertions passed in {run['stats']['requests']['total']} requests.")
    items = []
    for failure in run["failures"]:
        error = failure.get("error", {})
        name = (failure.get("source") or {}).get("name", "unknown request")
        items.append(f"**{name}**: {error.get('test') or error.get('name', 'error')}\n  `{error.get('message', '')[:300]}`")
    return failed(f"API tests: {len(items)} failure(s), {checks['total']} assertions run", listing(items), log_part)


def overview():
    icons = {"success": "✅ passed", "failure": "❌ failed", "skipped": "⏭️ skipped", "cancelled": "⚪ cancelled"}
    names = {
        "secret-scan": "Secret scan",
        "dependency-scan": "Dependency scan",
        "sast": "SAST (CodeQL)",
        "unit-tests": "Unit tests",
        "api-tests": "API tests",
    }
    needs = json.loads(os.environ["NEEDS"])
    rows = [f"| {label} | {icons[needs[job]['result']]} |" for job, label in names.items()]
    return "\n".join(["## Pipeline overview", "", "| Job | Result |", "|---|---|", *rows])


if __name__ == "__main__":
    kind = sys.argv[1]
    reports = TEMP / "reports"
    reports.mkdir(parents=True, exist_ok=True)
    # Copy first, so the raw output is kept even if building the summary fails.
    for pattern in RAW_FILES[kind]:
        for source in TEMP.glob(pattern):
            shutil.copy(source, reports / source.name)

    text = {f.__name__: f for f in (secrets, dependencies, sast, unit, api, overview)}[kind]()
    (reports / f"{kind}.md").write_text(text + "\n", encoding="utf-8")
    with open(os.environ.get("GITHUB_STEP_SUMMARY", "/dev/stdout"), "a", encoding="utf-8") as summary:
        summary.write(text + "\n")