# Student Distribution Environment

SDE is our classroom app for COMP 019. Students join a class with a code. The class owner can assign roles, remove members or transfer ownership to an admin.

## Local setup

Install the .NET 10 SDK and PostgreSQL. Create a database named `sde_unofficial` on `localhost`. Your PostgreSQL account needs permission to create tables in it.

Open PowerShell 7 in the repository root and run these commands. Paste your PostgreSQL connection string when prompted.

```powershell
Set-Location "Student Distribution Environment/Student Distribution Environment"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = Read-Host "Connection string" -MaskInput
dotnet run --no-launch-profile -- --sde-action=migrate
dotnet run --launch-profile http
```

Open [localhost:5268](http://localhost:5268), create an account and sign in with your email.

For local password resets, set `LocalDemo__ResetInbox` to the full path of a private folder outside the project before starting the app. Reset links go to that folder.

## Classrooms

1. Open **Classrooms**, select **Create classroom** and copy the join code.
2. Sign in with a second account in a private window. Go to **Classrooms** and select **Join classroom**. Paste the code exactly as shown.
3. In the first window, open **Manage members**. The second account should appear as a student.

## Tests

With the app running, open a second terminal at the repository root. Use a test database since these scripts create accounts and classrooms.

```powershell
python tests/accounts.py http://localhost:5268
python tests/classrooms.py http://localhost:5268
```
