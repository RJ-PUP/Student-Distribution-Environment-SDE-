# Student Distribution Environment

## Account update · 2026-12-14

This irvin checkpoint adds sign-up, sign-in, sign-out, profile editing and local password recovery to the existing .NET 10 solution. It includes the earlier classroom and membership migrations. Classroom screens, posts, messages and reminders are separate updates.

The home page uses MVC. The account forms use ASP.NET Core Identity Razor Pages. Both render .cshtml on the server and use the same ApplicationUser and PostgreSQL database. Sign in with your email. The student number stays on the profile. First and last name are required. Middle name and course can be blank.

## Try the checkpoint

1. Open the existing solution in Visual Studio with .NET 10. Build the web project. Use a fresh local PostgreSQL database whose name starts with `sde_unofficial`. Do not use a shared database for this demo.
2. In PowerShell 7, start from the repository root. Use a private connection value for this terminal only. The migration command accepts a loopback host in Development. Give the account permission to initialize the selected database.
3. Set an optional, private reset inbox outside the repository and web root. It holds local test links. Unset it to disable reset delivery. This checkpoint does not send email.

```powershell
Set-Location -LiteralPath '.\Student Distribution Environment\Student Distribution Environment'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__DefaultConnection = Read-Host 'Local PostgreSQL connection' -MaskInput
$env:LocalDemo__ResetInbox = Read-Host 'Absolute private demo inbox path, or leave blank'
dotnet run --no-launch-profile -- --sde-action=migrate
dotnet run --launch-profile http
```

Open http://localhost:5268, create a fictional account, sign in and open Profile. Save an edit and check that it survives signing out and back in. To test reset, request a link and open its relative path on the same local site. Discard test links after use.

From a second terminal at the repository root, run `python tests/accounts.py http://127.0.0.1:5268` with a disposable local database. To include reset and single-use link checks, pass `--inbox` followed by the same absolute private folder path. The test creates fictional accounts and leaves them in that test database.
