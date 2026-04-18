#!/usr/bin/env python3
import re
import time
import sys
import requests

BASE = "http://localhost:5145"
PASS = "Pass@1234"
proposal_title = f"E2E Proposal {int(time.time())}"


def token(html: str):
    m = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html)
    return m.group(1) if m else None


def login(email: str, password: str):
    s = requests.Session()
    p = s.get(f"{BASE}/Identity/Account/Login")
    p.raise_for_status()
    t = token(p.text)
    r = s.post(
        f"{BASE}/Identity/Account/Login?ReturnUrl=%2F",
        data={
            "__RequestVerificationToken": t,
            "Input.Email": email,
            "Input.Password": password,
            "Input.RememberMe": "false",
        },
        allow_redirects=True,
    )
    r.raise_for_status()
    if "Logout" not in r.text:
        raise RuntimeError(f"login failed for {email}")
    return s


def logout(s):
    p = s.get(f"{BASE}/")
    p.raise_for_status()
    t = token(p.text)
    if t:
        s.post(
            f"{BASE}/Identity/Account/Logout?returnUrl=%2F",
            data={"__RequestVerificationToken": t},
            allow_redirects=True,
        )


def assert_contains(html: str, text: str, error: str):
    if text not in html:
        raise RuntimeError(error)


try:
    student = login("student1@pas.local", PASS)
    create = student.get(f"{BASE}/Proposals/Create")
    create.raise_for_status()

    area_ids = re.findall(r'<option value="(\d+)">', create.text)
    if not area_ids:
        raise RuntimeError("no research area options found")

    r = student.post(
        f"{BASE}/Proposals/Create",
        data={
            "__RequestVerificationToken": token(create.text),
            "Title": proposal_title,
            "Abstract": "Runtime smoke test proposal.",
            "TechnicalStack": "ASP.NET Core, EF Core, SQL",
            "ResearchAreaId": area_ids[0],
        },
        allow_redirects=True,
    )
    r.raise_for_status()
    assert_contains(r.text, proposal_title, "student proposal not visible after create")

    logout(student)
    sup = login("supervisor1@pas.local", PASS)
    dash = sup.get(f"{BASE}/Supervisor/Dashboard")
    dash.raise_for_status()

    assert_contains(dash.text, proposal_title, "supervisor dashboard missing new proposal")
    if "Student One" in dash.text or "student1@pas.local" in dash.text:
        raise RuntimeError("blind dashboard leaked student identity")

    m = re.search(r"/Supervisor/ConfirmMatch/(\d+)", dash.text)
    if not m:
        raise RuntimeError("unable to find proposal id in supervisor dashboard")
    pid = m.group(1)

    t = token(dash.text)
    sup.post(f"{BASE}/Supervisor/ExpressInterest/{pid}", data={"__RequestVerificationToken": t}, allow_redirects=True).raise_for_status()
    sup.post(f"{BASE}/Supervisor/ConfirmMatch/{pid}", data={"__RequestVerificationToken": t}, allow_redirects=True).raise_for_status()

    matched = sup.get(f"{BASE}/Supervisor/MatchedProjects")
    matched.raise_for_status()
    assert_contains(matched.text, "Student One", "identity reveal failed for supervisor")

    logout(sup)
    student = login("student1@pas.local", PASS)
    sp = student.get(f"{BASE}/Proposals")
    sp.raise_for_status()
    assert_contains(sp.text, "Supervisor One", "identity reveal failed for student")

    logout(student)
    admin = login("admin@pas.local", PASS)
    ad = admin.get(f"{BASE}/Admin/Dashboard")
    ad.raise_for_status()
    assert_contains(ad.text, proposal_title, "admin dashboard missing matched proposal")

    print("E2E smoke test passed")
except Exception as ex:
    print(f"E2E smoke test failed: {ex}")
    sys.exit(1)
