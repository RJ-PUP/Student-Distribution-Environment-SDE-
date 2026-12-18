"""Check classroom membership with separate browser sessions."""

import argparse
import html
import re
import secrets
from urllib.parse import urlsplit

from accounts import Browser, FormValues, account, contains, excludes


def join_code(page):
    match = re.search(r'id="join-code"[^>]*>([^<]+)</code>', page)
    assert match, "The classroom owner should see the join code"
    return html.unescape(match[1])


def member_id(roster, name):
    for row in roster.split("</li>"):
        if f"<strong>{name} Example</strong>" in row:
            return FormValues(row).values["memberId"]
    raise AssertionError(f"Missing member {name}")


def check_classrooms(origin):
    tag = secrets.token_hex(4)

    def sign_in(name):
        person = account(tag, name)
        browser = Browser(origin)
        browser.register(person)
        browser.login(person)
        return browser

    Browser(origin).get("/Classrooms", 302)
    owner, admin, student = [sign_in(name) for name in ("Lee", "Joy", "Pat")]
    create = "/Classrooms/Create"
    join = "/Classrooms/Join"
    form = {"Name": f"Lab {tag}", "TimeZoneId": "Asia/Manila"}
    owner.post(create, form, 400, token=False)
    owner.post(create, form | {"Name": " "}, 200)
    owner.post(create, form | {"TimeZoneId": "Unknown/Zone"}, 200)
    _, room = owner.post(create, form)
    room_id = room.split("/")[-1]
    code = join_code(owner.get(room))
    members = f"/Classrooms/Members/{room_id}"
    change = f"/Classrooms/ChangeRole/{room_id}"
    transfer = f"/Classrooms/Transfer/{room_id}"
    leave = f"/Classrooms/Leave/{room_id}"
    delete = f"/Classrooms/Delete/{room_id}"

    student.get(room, 302)
    student.post(join, {"Code": "no-such-code"}, 200)
    if code.swapcase() != code:
        student.post(join, {"Code": code.swapcase()}, 200)
    excludes(student.get("/Classrooms"), form["Name"])
    for person in (admin, student):
        assert person.post(join, {"Code": f" {code} "})[1] == room
        excludes(person.get(room), 'id="join-code"')
        person.get(members, 404)

    roster = owner.get(members)
    joy = {"memberId": member_id(roster, f"Joy{tag}")}
    pat = {"memberId": member_id(roster, f"Pat{tag}")}
    owner.post(change, joy | {"role": "Admin"}, form_page=members)
    owner.post(change, pat | {"role": "Beadle"}, form_page=members)
    contains(student.get(room), "Beadle")
    admin.post(change, pat | {"role": "Admin"}, 400, form_page=members)
    admin.post(change, pat | {"role": "Student"}, form_page=members)
    contains(student.get(room), "Student")
    admin.post(join, {"Code": code})
    contains(admin.get(room), "Admin")
    assert owner.get(members).count(f"<strong>Joy{tag} Example</strong>") == 1
    _, other = student.post(create, form | {"Name": f"Other {tag}"})
    admin.post(join, {"Code": join_code(student.get(other))})
    admin.get(other.replace("/Details/", "/Members/"), 404)

    owner.post(leave, {}, form_page=room)
    contains(owner.get(room), "Transfer ownership before leaving")
    owner.post(transfer, pat, form_page=members)
    contains(owner.get(room), "Owner")
    owner.post(transfer, joy, form_page=members)
    contains(admin.get(room), "Owner")
    contains(owner.get(room), "Admin")
    owner.post(transfer, pat, 404, form_page=members)

    admin.post(f"/Classrooms/RemoveMember/{room_id}", pat, form_page=members)
    student.get(room, 302)
    owner.post(leave, {}, form_page=room)
    owner.get(room, 302)
    admin.post(delete, {}, 200)
    admin.get(room)
    admin.post(delete, {"confirmed": "true"})
    admin.get(room, 302)
    student.post(join, {"Code": code}, 200)
    student.get(other)
    print("Classroom tests passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    args = parser.parse_args()
    url = urlsplit(args.origin)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Run against a local test database.")
    check_classrooms(args.origin.rstrip("/"))
