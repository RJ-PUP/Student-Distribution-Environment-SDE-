"""Check private classroom conversations and notification read state."""

import argparse
import re
import secrets
from urllib.parse import parse_qs, urlsplit

from accounts import Browser, account, contains, excludes
from classrooms import join_code, member_id


def read_action(page, summary):
    for row in page.split("</li>"):
        if f"<strong>{summary}</strong>" in row:
            return re.search(r'action="(/Notifications/Read/\d+)"', row)[1]
    raise AssertionError(f"Missing notification for {summary}")


def check_messages(origin):
    tag = secrets.token_hex(4)
    inbox = "/Notifications"
    for path in ("/Messages", inbox):
        Browser(origin).get(path, 302)

    def sign_in(name):
        person = account(tag, name)
        browser = Browser(origin)
        browser.register(person)
        browser.login(person)
        return browser

    owner, rep, student, peer = [sign_in(name) for name in ("Lee", "Jo", "Pat", "Sam")]
    _, room = owner.post("/Classrooms/Create", {"Name": f"Lab {tag}", "TimeZoneId": "Asia/Manila"})
    code = join_code(owner.get(room))
    room_id = room.split("/")[-1]
    start = f"/Messages/Start/{room_id}"
    members = f"/Classrooms/Members/{room_id}"
    change = f"/Classrooms/ChangeRole/{room_id}"
    peer.get(start, 404)
    old_link = f"/MyClasses/Messages/{room_id}"
    assert peer.request(old_link, 302)[1] == start
    for person in (rep, student, peer):
        person.post("/Classrooms/Join", {"Code": code})
    roster = owner.get(members)
    rep_id = member_id(roster, "Jo" + tag)
    sender = member_id(roster, "Pat" + tag)
    owner.post(change, {"memberId": rep_id, "role": "Beadle"}, form_page=members)

    question = {"Recipient": rep_id, "Body": "Can we use the lab after class?"}
    student.post(start, question, 200)
    question["Anonymous"] = "true"
    student.post(start, question, 400, token=False)
    for invalid in ({"Body": " "}, {"Body": "X" * 4001}, {"Recipient": member_id(roster, "Sam" + tag)}):
        student.post(start, question | invalid, 200)
    excludes(rep.get(inbox), "New anonymous question")
    _, thread = student.post(start, question)
    reply = thread.replace("/Thread/", "/Reply/")
    conversation = rep.get(thread)
    notices = rep.get(inbox)
    listing = rep.get("/Messages")
    contains(conversation, "Anonymous student")
    contains(conversation, question["Body"])
    person = account(tag, "Pat")
    for value in (person["name"], person["email"], person["student"], sender):
        for text in (thread, conversation, listing, notices):
            excludes(text, value)
    for text in (listing, notices):
        excludes(text, question["Body"])
    for other in (peer, owner):
        other.get(thread, 404)
        other.post(reply, {"Body": "Hello"}, 404, form_page=room)
        excludes(other.get(inbox), "New anonymous question")

    action = read_action(notices, "New anonymous question")
    student.post(action, {"open": "false"}, 404, form_page=inbox)
    assert rep.post(action, {"open": "true"}, form_page=inbox)[1] == thread
    excludes(rep.get(inbox), "Unread")
    rep.post(reply, {"Body": " "}, 200, form_page=thread)
    rep.post(reply, {"Body": "Yes, until 5 pm."}, form_page=thread)
    contains(student.get(thread), "Yes, until 5 pm.")
    excludes(student.get(inbox), "Yes, until 5 pm.")
    action = read_action(student.get(inbox), "New classroom reply")
    student.post(action, {"open": "false"}, form_page=inbox)
    excludes(student.get(inbox), "Unread")
    student.post(reply, {"Body": "Thank you."}, form_page=thread)
    excludes(rep.get(thread), person["name"])
    _, named = student.post(start, question | {"Anonymous": "false"})
    contains(rep.get(named), person["name"])

    owner.post(change, {"memberId": rep_id, "role": "Student"}, form_page=members)
    for person in (rep, student):
        person.get(thread, 404)
        person.post(reply, {"Body": "Hello"}, 404, form_page=room)
    rep.post(action, {"open": "true"}, 404, form_page=inbox)
    rep.post(read_action(rep.get(inbox), "New classroom message"), {"open": "true"}, form_page=inbox)
    contains(rep.get(inbox), "This item is no longer available.")

    _, subject = owner.post(f"/Subjects/Create/{room_id}", {"Name": "Databases", "Code": "DB"})
    subject_id = parse_qs(urlsplit(subject).query)["subjectId"][0]
    post = {"Kind": "0", "Title": "Lab schedule", "Content": "Room 305"}
    _, link = owner.post(f"/Posts/Create/{subject_id}", post)
    contains(student.get(inbox), "New announcement")
    edit = link.replace("/Details/", "/Edit/")
    owner.post(edit, {"Title": post["Title"], "Content": "Room 306"})
    update = read_action(student.get(inbox), "Announcement updated")
    peer.post(update, {"open": "false"}, 404, form_page=inbox)
    assert student.post(update, {"open": "true"}, form_page=inbox)[1] == link
    assert read_action(peer.get(inbox), "Announcement updated") != update
    contains(peer.get(inbox), "Unread")
    print("Message and notification tests passed.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    args = parser.parse_args()
    url = urlsplit(args.origin)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Run against a local test database.")
    check_messages(args.origin.rstrip("/"))
