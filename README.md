# Student Distribution Environment

SDE puts class announcements, events and deadlines in one place. Students join a classroom with a code, check their tasks and send questions to a class representative.

We built SDE for COMP 019 using ASP.NET Core MVC, Razor, Bootstrap 5, Entity Framework Core and SQL Server.

[Local setup](#local-setup) · [Try the app](#try-the-app) · [NUnit tests](#nunit-tests) · [Team workflow](#team-workflow)

## Local setup

Use Visual Studio 2026 on Windows with **ASP.NET and web development**, the .NET 10 SDK and SQL Server Express LocalDB. Install SQL Server Management Studio (SSMS) to check the records. Each laptop has its own database.

### 1. Open the solution

1. In Visual Studio, choose **Clone a repository** and paste `https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-.git`. If you already have a copy, save your work on your branch, switch to `main` and choose **Git → Pull**.
2. Open **Student Distribution Environment → Student Distribution Environment.slnx**.
3. In Solution Explorer, right-click the **Student Distribution Environment** web project and choose **Set as Startup Project**. Visual Studio may select `SDE.Tests` first.
4. Right-click the solution and choose **Restore NuGet Packages**. Then select **Build → Build Solution**. The project already includes the EF Core tools.

### 2. Check appsettings

Expand `appsettings.json` in the web project and open [appsettings.Development.json](Student%20Distribution%20Environment/Student%20Distribution%20Environment/appsettings.Development.json). Under `ConnectionStrings`, find `DefaultConnection`.

For a separate practice database, change only `Database=SDE_DataBase` to `Database=SDE_Test_Rehearsal` and save. Check the existing entry against this example. Keep the other settings in the file.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SDE_Test_Rehearsal;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
  }
}
```

Keep the two backslashes in JSON. Leave this edit out of your commits. If you used the old database setup, choose a fresh name starting with `SDE_Test_` and keep your old data.

### 3. Create the tables

Open **Tools → NuGet Package Manager → Package Manager Console**. Set **Default project** to **Student Distribution Environment**. At the `PM>` prompt, run this check first.

```powershell
Get-DbContext -Context ApplicationDbContext
```

Check that `dataSource` is `(localdb)\MSSQLLocalDB` and `databaseName` matches your chosen database. If you see a different target or `Keyword not supported: 'host'`, stop. See [Connection problems](#connection-problems).

Run the following command and wait for **Done.** It applies the migration already in the project.

```powershell
Update-Database
```

### 4. Verify in SSMS and start the app

1. In SSMS, connect to `(localdb)\MSSQLLocalDB` with **Windows Authentication**. Use one backslash here.
2. Right-click **Databases** and select **Refresh**. Select your database, choose **New Query** and check the database dropdown. Press **F5** to run both queries.

```sql
SELECT DB_NAME() AS [Database], MigrationId
FROM dbo.__EFMigrationsHistory;

SELECT ClassName FROM dbo.Classrooms WHERE DeletedAt IS NULL;
```

The first result should show `20261218111750_InitialSqlServer`. The second is empty on a new database.

In Visual Studio, select **http** beside the green arrow and press **Ctrl+F5**. Open [localhost:5268](http://localhost:5268), register and sign in. Create a classroom and rerun the queries to see its name. Next time, keep the same database and start the app directly.

### Connection problems

- **Old PostgreSQL connection.** Right-click the web project and select **Manage User Secrets**. If an old `ConnectionStrings:DefaultConnection` points to PostgreSQL, rename only that key to an unused backup name such as `ConnectionStrings:PostgreSQL_Backup`. Keep its value private. Save and repeat the connection check. A `ConnectionStrings__DefaultConnection` environment variable can also override the file.
- **Wrong project or missing command.** Check both the startup project and the console’s **Default project**. Restore packages, rebuild and reopen the console.
- **LocalDB is missing.** In Visual Studio Installer, choose **Modify → Individual components**, search for **LocalDB** and install it. SSMS is the management tool. LocalDB runs the database.

For local password recovery, set `LocalDemo:ResetInbox` in **Manage User Secrets** to a private folder outside the repository. In Development, reset links go there.

## Try the app

1. Open **My Classes**, select **Create classroom** and copy the join code.
2. In a private browser window, register a second account. Open **My Classes** and select **Join classroom**. Enter the code.
3. In the first window, check **Manage members**. Add a subject, then use **New post** to create a task due tomorrow.
4. In the second window, open **My Tasks** and choose **Upcoming**. Open the task and select **Archive for me**. The owner still sees it. Open **Archive** and select **Restore**.
5. In the classroom, select **Ask a representative**. Open **Messages** to read the reply. Anonymous questions hide the sender’s name from the recipient. The app keeps the account ID to deliver replies.

![A student’s upcoming task with its classroom and deadline](docs/my-tasks.png)

The dashboard shows deadlines in each classroom’s time zone. While the local app runs, it checks for due and overdue tasks every five minutes. Open **Notifications** to see reminders. Archiving a task stops reminders for that account.

## NUnit tests

In Visual Studio, choose **Test → Test Explorer → Run All**. This version has 24 tests covering permissions, deadlines, filters and personal archives. Use the two accounts above to check the screens and saved data.

## Team workflow

We worked on separate branches. When a feature was ready, we asked a teammate to check it and test it before merging it into `main`.

| Work | Branch | Changes |
| --- | --- | --- |
| Accounts and dashboard views | `feature/account-views` | [PR #2](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/2) |
| Classrooms and messages | `feature/classroom-management`, `feature/classes-and-messages` | [Combined views and classroom rules](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/commit/478c16d) |
| Dashboard and SQL Server | `feature/dashboard-ui`, `feature/sql-server` | [PR #3](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/3) |

We tested the dashboard and database together on `integration/sql-server-ui`. The branch names above reflect the names we use today.
