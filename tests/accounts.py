"""Run the SDE acceptance flow against a disposable loopback demo, using Python's standard library."""

import argparse
import html
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from pathlib import Path
import re
import secrets
from urllib.error import HTTPError
from urllib.parse import urlencode, urlsplit
from urllib.request import HTTPCookieProcessor, HTTPRedirectHandler, Request, build_opener


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):
        return None


class FormValues(HTMLParser):
    def __init__(self, markup):
        super().__init__()
        self.values = {}
        self.feed(markup)

    def handle_starttag(self, tag, attrs):
        data = dict(attrs)
        if tag == "input" and data.get("name") and "value" in data:
            self.values[data["name"]] = data["value"]


class Browser:
    def __init__(self, origin):
        self.origin = origin
        self.opener = build_opener(NoRedirect(), HTTPCookieProcessor(CookieJar()))

    def request(self, path, status=200, values=None):
        request = Request(
            self.origin + path,
            data=urlencode(values).encode("utf-8") if values is not None else None,
        )
        try:
            response = self.opener.open(request, timeout=15)
        except HTTPError as error:
            response = error
        with response:
            body = response.read().decode("utf-8")
            if response.status != status:
                title = re.search(r"<title>(.*?)</title>", body, re.S)
                heading = html.unescape(title.group(1)) if title else ""
                raise AssertionError(f"{path.split('?')[0]} returned {response.status}, expected {status} ({heading})")
            return body, response.headers.get("Location", "")

    def get(self, path, status=200):
        return self.request(path, status)[0]

    def post(self, path, fields, status=302, form_page=None, token=True):
        values = dict(fields)
        if token:
            page = self.get(form_page or path)
            values["__RequestVerificationToken"] = FormValues(page).values["__RequestVerificationToken"]
        return self.request(path, status, values)

    def register(self, account, status=302, **extra):
        data = {
            "Input.FirstName": account["name"],
            "Input.LastName": "Example",
            "Input.StudentNumber": account["student"],
            "Input.Email": account["email"],
            "Input.Password": account["password"],
            "Input.ConfirmPassword": account["password"],
        }
        return self.post("/Identity/Account/Register", data | extra, status)

    def login(self, account, status=302, password=None):
        fields = {"Input.Email": account["email"], "Input.Password": password or account["password"]}
        return self.post("/Identity/Account/Login", fields, status)


def contains(page, value):
    assert value in html.unescape(page), f"Expected text missing: {value}"


def excludes(page, value):
    assert value not in html.unescape(page), f"Unexpected text: {value}"


def account(tag, role):
    return {
        "name": f"{role}{tag}",
        "student": f"T-{role}-{tag}",
        "email": f"{role.lower()}.{tag}@example.test",
        "password": f"Sde!7{secrets.token_hex(9)}",
    }


def identity_checks(origin, tag, inbox):
    browser = Browser(origin)
    browser.get("/")
    browser.get("/Home/Error")
    for page in ("/Identity/Account/Login", "/Identity/Account/Register"):
        browser.get(page)
    profile = "/Identity/Account/Manage"
    browser.get(profile, 302)
    subject = account(tag, "Profile")
    other = account(tag, "Comparison")

    bad_page, _ = browser.register(subject, 200, **{"Input.FirstName": "", "Input.ConfirmPassword": "different"})
    contains(bad_page, "First name")
    contains(bad_page, "Confirm password")
    for key, value in (("StudentNumber", "   "), ("StudentNumber", "x" * 65),
                       ("LastName", " "), ("Email", "bad-address")):
        page, _ = browser.register(subject, 200, **{f"Input.{key}": value})
        contains(page, "validation-summary-errors")
    assert browser.register(subject)[1].startswith("/Identity/Account/Login")
    browser.register(subject, 200)
    contains(browser.login(subject, 200, "invalid-password")[0], "The email or password is incorrect.")
    browser.login(subject)
    contains(browser.get(profile), subject["student"])
    browser.post(profile, {
        "Input.FirstName": subject["name"], "Input.MiddleName": "Middle", "Input.LastName": "Revised",
        "Input.Course": "BS Computer Science",
    })
    contains(browser.get("/"), f"{subject['name']} Middle Revised")
    browser.post(profile, {
        "Input.FirstName": subject["name"], "Input.MiddleName": "", "Input.LastName": "Revised",
        "Input.Course": "BS Computer Science",
    })
    browser.get("/Identity/Account/Logout", 302)
    contains(browser.get(profile), "BS Computer Science")
    browser.post("/Identity/Account/Logout", {}, form_page="/")
    browser.get(profile, 302)
    browser = Browser(origin)
    browser.login(subject)
    contains(browser.get("/"), f"{subject['name']} Revised")
    contains(browser.get(profile), "BS Computer Science")
    other_browser = Browser(origin)
    other_browser.register(other)
    other_browser.login(other)
    excludes(other_browser.get(profile), "BS Computer Science")
    excludes(other_browser.get(profile), subject["student"])

    if inbox is not None:
        before = set(inbox.glob("*.txt"))
        unknown, _ = browser.post("/Identity/Account/ForgotPassword", {"Input.Email": other["email"].replace("@", "x@")}, 200)
        assert set(inbox.glob("*.txt")) == before
        known, _ = browser.post("/Identity/Account/ForgotPassword", {"Input.Email": subject["email"]}, 200)
        neutral = "If a matching account exists, a reset link has been sent"
        contains(known, neutral)
        contains(unknown, neutral)
        message, = set(inbox.glob("*.txt")) - before
        link = message.read_text(encoding="utf-8").split("Open on the local SDE site: ")[1].strip()
        assert urlsplit(link).path == "/Identity/Account/ResetPassword"
        code = FormValues(browser.get(link)).values["Code"]
        reset = {
            "Input.Email": subject["email"],
            "Input.Password": other["password"],
            "Input.ConfirmPassword": other["password"],
        }
        invalid, _ = browser.post("/Identity/Account/ResetPassword", reset | {"Code": "invalid"}, 200, form_page=link)
        contains(invalid, "invalid or has expired")
        browser.post("/Identity/Account/ResetPassword", reset | {"Code": code}, form_page=link)
        reused, _ = browser.post("/Identity/Account/ResetPassword", reset | {"Code": code}, 200, form_page=link)
        contains(reused, "invalid or has expired")
        browser = Browser(origin)
        browser.login(subject, 200)
        browser.login(subject, password=other["password"])
        contains(browser.get(profile), "BS Computer Science")

    print("PASS A: registration, sign-in, POST sign-out, private profile, editing and persistence"
          + (", local reset and token reuse denial" if inbox is not None else ""), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("origin")
    parser.add_argument("--inbox", type=Path)
    args = parser.parse_args()
    origin = args.origin.rstrip("/")
    url = urlsplit(origin)
    if url.scheme != "http" or url.hostname not in {"localhost", "127.0.0.1", "::1"}:
        parser.error("Use an HTTP loopback instance with a disposable verification database.")
    tag = secrets.token_hex(4)
    identity_checks(origin, tag, args.inbox)
if __name__ == "__main__":
    main()
