# Student Distribution Environment

SDE is our classroom app for COMP 019. Students join with a code and see tasks, announcements and events from their classes on Home.

## Local setup

Install the .NET 10 SDK and SQL Server Express LocalDB on Windows. Each computer has its own database. The Development configuration uses Windows authentication on `(localdb)\MSSQLLocalDB` and the database `SDE_DataBase`. SQL Server Management Studio (SSMS) is optional for inspecting the tables.

From the repository root, open PowerShell and run the following against a fresh database. Keep the same window open for both commands.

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

## Classrooms

1. Open **My Classes**, select **Create classroom** and copy the join code.
2. Sign in with a second account in a private window. Go to **My Classes** and select **Join classroom**. Paste the code exactly as shown.
3. In the first window, open **Manage members**. The second account should appear as a student.

## Class posts

Open a classroom, choose **Add subject**, then select **New post** under the subject. Owners and admins can post in any subject. Beadles can post in subjects they created.

The dashboard lists tasks by deadline. **Archive** hides a post for you. Your classmates can still see it. To bring it back, open **Archive** and select **Restore**.

## Messages

Open a classroom and choose **Ask a representative**. If you send an anonymous question, the representative won’t see your name. The app keeps your account ID so you can read replies in **Messages**.

In **Notifications**, you can open announcements, questions and replies or mark them as read.

## Task reminders

While the local app is running, it checks for tasks due today or overdue every five minutes. Open **Notifications** to see them. Archiving a task stops your reminders for it.

To check right away, stop the app and run this in the same PowerShell window.

```powershell
dotnet run --no-launch-profile -- --sde-action=reminders
```

Restart the app to see the results. Each task can send one **Due today** and one **Overdue** reminder per day in the classroom’s time zone. To turn off automatic checks, set `$env:LocalDemo__AutomaticReminders = "false"` before starting the app.

## Tests

Open the solution in Visual Studio and use Test Explorer, or run `dotnet test "Student Distribution Environment/Student Distribution Environment.slnx"` from the repository root. The NUnit cases cover roles, deadlines, filters and personal archiving.

For the HTTP tests, repeat setup with a fresh name such as `SDE_Test_Workflows` in place of `SDE_DataBase`. Use the same test connection string for migrations, the app and the reminder command.

With the app running, open a second terminal at the repository root. Use a test database since these scripts create accounts and classrooms.

```powershell
python tests/accounts.py http://localhost:5268
python tests/classrooms.py http://localhost:5268
python tests/posts.py http://localhost:5268
python tests/messages.py http://localhost:5268
```

For the reminder test, use a disposable database. The test changes the time used for each check and can create reminders for every class in that database. In the second terminal, use the same connection string as the running app.

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = Read-Host "Test connection string" -MaskInput
python tests/reminders.py http://localhost:5268
```
