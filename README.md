# Student Distribution Environment

SDE puts class announcements, events and deadlines in one place. Students join a classroom with a code, check their tasks and send questions to a class representative.

We built SDE for COMP 019 using ASP.NET Core MVC, Razor, Bootstrap 5, Entity Framework Core and SQL Server.

[Local setup](#local-setup) · [Try the app](#try-the-app) · [NUnit tests](#nunit-tests) · [Team workflow](#team-workflow)

## Local setup

On Windows, install Git, the .NET 10 SDK and SQL Server Express LocalDB. Each laptop has its own database. You can use SQL Server Management Studio (SSMS) to inspect the records.

Open PowerShell and clone `main`. If you already have a copy, start in the repository folder and skip this step.

```powershell
git clone https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-.git SDE
Set-Location SDE
```

Run these commands in the same window. The first run sets up a local practice database. If you used an older version, choose a fresh name beginning with `SDE_Test_` to keep your existing data.

```powershell
Set-Location "Student Distribution Environment/Student Distribution Environment"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;" +
    "Database=SDE_Test_Rehearsal;Trusted_Connection=True;TrustServerCertificate=True"
dotnet run --no-launch-profile -- --sde-action=migrate
dotnet run --launch-profile http
```

Open [localhost:5268](http://localhost:5268) and register an account. To use the same database later, set the same environment variables before starting the app. Without the override, the app uses `SDE_DataBase`.

The current schema uses one SQL Server migration. If the app detects the earlier migration, it stops. Keep the old database and change the practice database name above.

For password recovery in development, set `LocalDemo__ResetInbox` to a private folder outside the repository before starting the app. Reset links go there.

## Try the app

1. Open **My Classes**, select **Create classroom** and copy the join code.
2. In a private browser window, register a second account. Open **My Classes** and select **Join classroom**. Enter the code.
3. In the first window, check **Manage members**. Add a subject, then use **New post** to create a task due tomorrow.
4. In the second window, open **My Tasks** and choose **Upcoming**. Open the task and select **Archive for me**. The owner still sees it. Open **Archive** and select **Restore**.
5. In the classroom, select **Ask a representative**. Open **Messages** to read the reply. Anonymous questions hide the sender’s name from the recipient. The app keeps the account ID to deliver replies.

![A student’s upcoming task with its classroom and deadline](docs/my-tasks.png)

The dashboard shows deadlines in each classroom’s time zone. While the local app runs, it checks for due and overdue tasks every five minutes. Open **Notifications** to see reminders. Archiving a task stops reminders for that account.

## NUnit tests

Open the solution in Visual Studio and select **Test → Test Explorer → Run All**. To run the tests from PowerShell, open a new window in the repository folder.

```powershell
dotnet test "Student Distribution Environment/Student Distribution Environment.slnx"
```

The tests cover permissions, deadlines, filters and personal archives. Use the two accounts above to check the screens and saved data.

## Team workflow

We worked on separate branches. When a feature was ready, we asked a teammate to check it and test it before merging it into `main`.

| Work | Branch | Changes |
| --- | --- | --- |
| Accounts and dashboard views | `feature/account-views` | [PR #2](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/2) |
| Classrooms and messages | `feature/classroom-management`, `feature/classes-and-messages` | [Combined views and classroom rules](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/commit/478c16d) |
| Dashboard and SQL Server | `feature/dashboard-ui`, `feature/sql-server` | [PR #3](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/3) |

We tested the dashboard and database together on `integration/sql-server-ui`. The branch names above reflect the names we use today.
