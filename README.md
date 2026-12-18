# Student Distribution Environment

Students use SDE to find deadlines across classes, read announcements and ask a class representative a question. Representatives publish tasks, announcements and events under a subject.

We built SDE for COMP 019 with ASP.NET Core MVC, Razor, Bootstrap 5, Entity Framework Core and SQL Server.

[Run locally](#local-setup) · [Try the interface](#try-the-interface) · [Team workflow](#team-workflow) · [Run tests](#nunit-tests)

## Team workflow

We use `main` for reviewed work. Each collaborator develops on a separate branch. When a feature is ready, the author asks a teammate to test it. We merge approved changes into `main` through a pull request.

| Branch | Work | Review |
| --- | --- | --- |
| `frontend-razor` | Sign-in, registration and the first dashboard views | [Pull request #2][pr2] |
| `Gilbert` and `irvin` | Classroom and message views, account access and classroom rules | [Combined changes][classrooms] |
| `frontend-update` and `Raphael` | Responsive navigation, task filters and the SQL Server migration | [Integration on `integrate-sql-frontend`][pr3] |

[pr2]: https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/2
[classrooms]: https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/commit/478c16d
[pr3]: https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/3

## Local setup

Install the .NET 10 SDK and SQL Server Express LocalDB on Windows. Each computer has its own database. The Development configuration uses Windows authentication on `(localdb)\MSSQLLocalDB` and the database `SDE_DataBase`. SQL Server Management Studio (SSMS) is optional for inspecting the tables.

To review [pull request #3][pr3] before it is merged, open PowerShell in a new project folder and run these commands. If you already have the right branch checked out, skip this step.

```powershell
git clone --branch integrate-sql-frontend https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-.git SDE
Set-Location SDE
```

From the repository root, run the following in one PowerShell window against a fresh database. If you used the earlier SQL Server version, [check the database name first](#if-you-ran-the-earlier-sql-server-version).

```powershell
Set-Location "Student Distribution Environment/Student Distribution Environment"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=SDE_DataBase;Trusted_Connection=True;TrustServerCertificate=True"
dotnet run --no-launch-profile -- --sde-action=migrate
dotnet run --launch-profile http
```

Open [localhost:5268](http://localhost:5268), create an account and sign in with your email.

### If you ran the earlier SQL Server version

The new schema starts with one migration, `20261218111750_InitialSqlServer`. An existing database with the earlier `20261218083032_InitialSqlServer` history cannot run that initial migration again. The migrate command stops before changing that database.

Keep your existing database. For a fresh practice database, change `Database=SDE_DataBase` in the connection string above to an unused name such as `Database=SDE_Test_Rehearsal`. Run the migration and launch commands in the same window. Reapply the same environment variables when you return to practice. The new database starts empty and does not copy earlier accounts or classrooms.

For a different local SQL Server instance, replace the server name in the environment variable, for example with `.\SQLEXPRESS`. The migration command and reminder worker require Development, a local instance and a database named `SDE_DataBase` or starting with `SDE_Test_`. To use a shared server, supply a private connection string through configuration and provision its schema separately. Never commit credentials.

For local password resets, set `LocalDemo__ResetInbox` to the full path of a private folder outside the project before starting the app. Reset links go to that folder.

## Try the interface

Use one running app for both accounts. On a wide screen, use the sidebar. On a phone, open the menu next to **SDE**. The [shared layout][layout] uses Bootstrap’s collapsible navigation and the [dashboard styles][css] arrange the shortcuts in two columns on small phones.

### Classrooms

1. Open **My Classes**, select **Create classroom** and copy the join code.
2. Sign in with a second account in a private window. Go to **My Classes** and select **Join classroom**. Paste the code exactly as shown.
3. In the first window, open **Manage members**. The second account should appear as a student.

### Class posts

Open a classroom, choose **Add subject**, then select **New post** under the subject. Owners and admins can post in any subject. Beadles can post in subjects they created.

Create a **Task** with a deadline tomorrow. In the student window, open **My Tasks** and choose **Upcoming**. Select the task title to read the instructions.

![A student’s Upcoming filter shows one task, its class, the deadline in Manila time and an Archive button.](docs/my-tasks.png)

On the task details page, select **Archive for me**. The task disappears from that student’s list and remains visible to the owner. In the student window, open **Archive** and select **Restore** to bring it back.

[layout]: Student%20Distribution%20Environment/Student%20Distribution%20Environment/Views/Shared/_Layout.cshtml
[css]: Student%20Distribution%20Environment/Student%20Distribution%20Environment/wwwroot/css/site.css

### Messages

Open a classroom and choose **Ask a representative**. If you send an anonymous question, the representative won’t see your name. The app keeps your account ID so you can read replies in **Messages**.

In **Notifications**, you can open announcements, questions and replies or mark them as read.

### Task reminders

While the local app is running, it checks for tasks due today or overdue every five minutes. Open **Notifications** to see them. Archiving a task stops your reminders for it.

To check right away, stop the app and run this in the same PowerShell window.

```powershell
dotnet run --no-launch-profile -- --sde-action=reminders
```

Restart the app to see the results. Each task can send one **Due today** and one **Overdue** reminder per day in the classroom’s time zone. To turn off automatic checks, set `$env:LocalDemo__AutomaticReminders = "false"` before starting the app.

## NUnit tests

Open the solution in Visual Studio and use Test Explorer, or run `dotnet test "Student Distribution Environment/Student Distribution Environment.slnx"` from the repository root. The NUnit cases cover roles, deadlines, filters and personal archiving.
