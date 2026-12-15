"""Run against a local SDE test database with the app running."""

import argparse
import re
import secrets
from urllib.parse import parse_qs, urlsplit

from accounts import Browser, account, contains, excludes
from classrooms import join_code, member_id


def check_archive(student, classmate, room, link, title):
    archive = "/Posts/Archive"
    change = link.replace("/Details/", "/SetArchive/")
    student.post(change, {"archive": "true"}, form_page=link)
    first = student.get(archive)
    contains(first, title)
    excludes(student.get("/"), title)
    excludes(student.get(room), title)
    contains(classmate.get("/"), title)
    excludes(classmate.get(archive), title)

    student.post(change, {"archive": "true"}, form_page=link)
    again = student.get(archive)
    timestamp = r'Archived <time datetime="([^"]+)"'
    assert re.search(timestamp, first)[1] == re.search(timestamp, again)[1]

    student.post(change, {"archive": "false"}, form_page=archive)
    excludes(student.get(archive), title)
    contains(student.get("/"), title)


def check_posts(origin):
    tag = secrets.token_hex(4)

    def sign_in(name):
        user = account(tag, name)
        browser = Browser(origin)
        browser.register(user)
        browser.login(user)
        return browser

    owner, author, other, student, reader, outsider = [
        sign_in(name) for name in ("Ana", "Jo", "Kim", "Pat", "Lee", "Jay")
    ]
    form = {"Name": f"Lab {tag}", "TimeZoneId": "Asia/Manila"}
    _, room = owner.post("/Classrooms/Create", form)
    code = join_code(owner.get(room))
    for person in (author, other, student, reader):
        person.post("/Classrooms/Join", {"Code": code})
    room_id = room.split("/")[-1]
    members = f"/Classrooms/Members/{room_id}"
    roster = owner.get(members)
    change = f"/Classrooms/ChangeRole/{room_id}"
    for name in ("Jo", "Kim"):
        owner.post(change, {"memberId": member_id(roster, name + tag), "role": "Beadle"}, form_page=members)

    add = f"/Subjects/Create/{room_id}"
    student.get(add, 404)
    author.post(add, {"Name": "Algorithms", "Code": " "}, 200)
    _, subject = author.post(add, {"Name": "Algorithms", "Code": "ALG"})
    _, second = other.post(add, {"Name": "Programming", "Code": "PRG"})
    subject_id = parse_qs(urlsplit(subject).query)["subjectId"][0]
    create = f"/Posts/Create/{subject_id}"
    for person in (other, student, outsider):
        person.get(create, 404)

    task = {"Kind": "1", "Title": "Read chapter three", "Content": "Take notes.", "Due": "2031-03-15T14:00"}
    notice = {"Kind": "0", "Title": "Lab schedule", "Content": "Meet in the library."}
    event = {"Kind": "2", "Title": "Study group", "Content": "Bring paper.", "Location": "Library",
             "Starts": "2031-03-17T14:00", "Ends": "2031-03-17T15:00"}
    author.post(create, task, 400, token=False)
    for invalid in ({"Title": "Missing kind", "Content": "Test"}, task | {"Kind": "9"},
                    task | {"Title": " "}, task | {"Content": ""}, task | {"Due": ""},
                    event | {"Location": " "}, event | {"Starts": ""}, event | {"Ends": event["Starts"]}):
        page, _ = author.post(create, invalid, 200)
        contains(page, "validation-summary-errors")
    contains(student.get(room), "No posts yet.")

    _, task_link = author.post(create, task)
    _, announcement = author.post(create, notice)
    _, meeting = owner.post(create, event)
    _, later = owner.post(create, task | {"Title": "Write a summary", "Due": "2031-03-16T14:00"})
    home = student.get("/")
    assert home.index(task["Title"]) < home.index("Write a summary")
    contains(student.get(subject), task["Title"])
    excludes(student.get(second), task["Title"])
    contains(student.get(meeting), "Library")
    outsider.get(task_link, 404)
    excludes(outsider.get("/"), task["Title"])

    for link, post in ((task_link, task), (announcement, notice), (meeting, event)):
        check_archive(student, reader, room, link, post["Title"])
        edit = link.replace("/Details/", "/Edit/")
        other.get(edit, 404)
        owner.post(edit, post | {"Content": "Updated instructions"})
        contains(student.get(link), "Updated instructions")

    owner.post(change, {"memberId": member_id(roster, "Jo" + tag), "role": "Student"}, form_page=members)
    author.get(task_link.replace("/Details/", "/Edit/"), 404)
    contains(reader.get(task_link), f"Jo{tag} Example")
    owner.post(f"/Classrooms/RemoveMember/{room_id}", {"memberId": member_id(roster, "Pat" + tag)}, form_page=members)
    student.get(task_link, 404)
    for link in (task_link, announcement, meeting, later):
        owner.post(link.replace("/Details/", "/Remove/"), {}, form_page=link)
        reader.get(link, 404)
    contains(reader.get(room), "No posts yet.")
    print("Post and archive tests passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    args = parser.parse_args()
    url = urlsplit(args.origin)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Run against a local test database.")
    check_posts(args.origin.rstrip("/"))
