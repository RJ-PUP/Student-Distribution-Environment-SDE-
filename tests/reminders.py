"""Check task reminders with two accounts and a disposable local database."""

import argparse
import os
from pathlib import Path
import secrets
import subprocess
from urllib.parse import parse_qs, urlsplit

from accounts import Browser, account, contains, excludes
from classrooms import join_code
from messages import read_action


PROJECT = Path(__file__).resolve().parents[1] / "Student Distribution Environment" / "Student Distribution Environment"
APP = PROJECT / "bin" / "Debug" / "net10.0" / "Student Distribution Environment.dll"
INBOX = "/Notifications"


def check_at(instant):
    result = subprocess.run(
        ["dotnet", str(APP), "--sde-action=reminders", f"--sde-at={instant}"],
        cwd=PROJECT, capture_output=True, text=True, timeout=60,
    )
    assert result.returncode == 0, "Check the local Development settings and database."
    contains(result.stdout, "reminder(s) created.")


def check_reminders(origin):
    tag = secrets.token_hex(4)

    def sign_in(name):
        person = account(tag, name)
        browser = Browser(origin)
        browser.register(person)
        browser.login(person)
        return browser

    owner, student = sign_in("Lee"), sign_in("Jo")
    _, room = owner.post("/Classrooms/Create", {"Name": f"Lab {tag}", "TimeZoneId": "Asia/Manila"})
    student.post("/Classrooms/Join", {"Code": join_code(owner.get(room))})
    room_id = room.split("/")[-1]
    _, subject = owner.post(f"/Subjects/Create/{room_id}", {"Name": "Databases", "Code": "DB"})
    subject_id = parse_qs(urlsplit(subject).query)["subjectId"][0]
    task = {"Kind": "1", "Title": "Review joins", "Content": "Read the notes.", "Due": "2031-01-11T03:30"}
    _, link = owner.post(f"/Posts/Create/{subject_id}", task)
    archive = link.replace("/Details/", "/SetArchive/")
    student.post(archive, {"archive": "true"}, form_page=link)

    # Manila reaches midnight at 16:00 UTC on the previous day.
    check_at("2031-01-10T15:59:59Z")
    excludes(owner.get(INBOX), "Due today")
    check_at("2031-01-10T16:00:00Z")
    contains(owner.get(INBOX), "Due today")
    excludes(student.get(INBOX), "Due today")
    check_at("2031-01-10T16:00:00Z")
    assert owner.get(INBOX).count("<strong>Due today</strong>") == 1

    student.post(archive, {"archive": "false"}, form_page=link)
    check_at("2031-01-10T19:29:59Z")
    restored = student.get(INBOX)
    contains(restored, "Due today")
    excludes(restored, "Overdue")
    check_at("2031-01-10T19:30:00Z")
    action = read_action(student.get(INBOX), "Overdue")
    assert student.post(action, {"open": "true"}, form_page=INBOX)[1] == link
    check_at("2031-01-10T19:30:00Z")
    for browser in (owner, student):
        assert browser.get(INBOX).count("<strong>Overdue</strong>") == 1

    owner.post(link.replace("/Details/", "/Edit/"), task | {"Due": "2031-01-12T03:30"})
    check_at("2031-01-11T15:59:59Z")
    assert student.get(INBOX).count("<strong>Due today</strong>") == 1
    check_at("2031-01-11T16:00:00Z")
    assert student.get(INBOX).count("<strong>Due today</strong>") == 2
    print("Task reminder tests passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    args = parser.parse_args()
    url = urlsplit(args.origin)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Use a local test server.")
    if not APP.is_file():
        parser.error("Build the app in Debug first.")
    if not os.getenv("ConnectionStrings__DefaultConnection") or os.getenv("ASPNETCORE_ENVIRONMENT") != "Development":
        parser.error("Set the same Development environment and disposable database as the local server.")
    check_reminders(args.origin.rstrip("/"))
