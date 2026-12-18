# Student Distribution Environment

SDE puts class announcements, events and deadlines in one place. Students join a classroom with a code, check their tasks and send questions to a class representative.

We built SDE for COMP 019 using ASP.NET Core MVC, Razor, Bootstrap 5 CSS, Entity Framework Core and SQL Server. The app runs without JavaScript.

[Local setup](#local-setup) · [Try the app](#try-the-app) · [NUnit tests](#nunit-tests) · [Team workflow](#team-workflow)

## Local setup

Use **SDE_DataBase** for the app. Visual Studio runs the site. SQL Server Express LocalDB stores your accounts, classrooms and posts. SQL Server Management Studio (SSMS) lets you inspect the same database.

### 1. Connect to SQL Server

Install Visual Studio 2026 with **ASP.NET and web development**, the .NET 10 SDK, SQL Server Express LocalDB and SSMS. If LocalDB is missing, open Visual Studio Installer → Modify → Individual components and search for LocalDB.

Open SSMS. Choose **Connect → Database Engine**. Enter the following settings and click **Connect**.

|SSMS field|Value|
|---|---|
|Server type|Database Engine|
|Server name|`(localdb)\MSSQLLocalDB`|
|Authentication|Windows Authentication|
|Database|Leave this at the default. The Visual Studio command in step 4 creates SDE_DataBase.|

The server name comes from the **Server name** box in the SSMS connection window. LocalDB uses the same instance name on each laptop. Sign in to Windows with the same account for Visual Studio and SSMS. Each laptop has separate data. To share a classroom, both users must open the same running site.

### 2. Open the project

In Visual Studio, select **Clone a repository**. Paste this address into **Repository location** and select **Clone**.

```text
https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-.git
```

Use `main` for the merged version. To test a pull request, open **Git → Manage Branches → remotes/origin** and select the source branch shown on the pull request.

Already have a copy? Save your work on your branch first. Choose **Git → Fetch**, select the branch in **Git → Manage Branches**, then choose **Git → Pull**.

Open the **Student Distribution Environment** folder, then open **Student Distribution Environment.slnx**. In Solution Explorer, right-click the **Student Distribution Environment** web project and choose **Set as Startup Project**. Leave SDE.Tests as the test project.

Right-click the solution at the top of Solution Explorer and select **Restore NuGet Packages**. Wait for the restore to finish. The project already includes the SQL Server provider and Entity Framework Core tools.

### 3. Set the connection string

In Solution Explorer, expand the **Student Distribution Environment** web project. Click the arrow beside **appsettings.json** and open [**appsettings.Development.json**](Student%20Distribution%20Environment/Student%20Distribution%20Environment/appsettings.Development.json). The http and https launch profiles use Development. A matching key in this file takes priority over the parent file.

Find **ConnectionStrings**, then **DefaultConnection**. If the line already matches the one below, leave it alone. Otherwise replace just the DefaultConnection line with this line. Keep the surrounding braces and the Logging section. Press **Ctrl+S**.

```json
"DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SDE_DataBase;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

|Part of the line|What to enter|
|---|---|
|Server=|Use the server name that worked in SSMS. Write each backslash twice in JSON. For example, `.\SQLEXPRESS` in SSMS becomes `.\\SQLEXPRESS` in JSON. Use that example only if you connected to that instance.|
|Database=|Keep SDE_DataBase. This is the name you will see under Databases in SSMS.|
|Trusted_Connection=True|Use your Windows account. Leave the remaining LocalDB options as shown. No username or password is needed.|

The line belongs inside the ConnectionStrings object. If that section is missing, add these lines immediately after the opening brace, before "Logging". Use this block only once.

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SDE_DataBase;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
},
```

### 4. Create or update the database

Select **Build → Build Solution**. When the build succeeds, open **Tools → NuGet Package Manager → Package Manager Console**. In the console toolbar, set **Default project** to **Student Distribution Environment**. This setting is separate from the startup project.

At the **PM>** prompt, paste the command below and press Enter. Leave out the prompt itself.

```powershell
Get-DbContext -Context ApplicationDbContext
```

Check the output before continuing. The provider should be **Microsoft.EntityFrameworkCore.SqlServer**, the data source should match the SSMS server and the database name should be **SDE_DataBase**. If anything differs, use the connection checks below.

**Upgrading an existing database?** In SSMS, right-click the database → Tasks → Back Up. Check the migration history in step 5 before updating. The third migration drops the Notifications table and its saved alerts. It keeps your messages, posts and classroom records. A rollback recreates an empty table. Only a backup can restore old alerts.

At the same **PM>** prompt, run the following command. Wait for **Done.**

```powershell
Update-Database -Context ApplicationDbContext
```

Entity Framework creates the database on first use and applies the migrations included in the project. On later runs, it applies only pending migrations. Do not run Add-Migration or create tables by hand.

### 5. Verify the connection in SSMS

In Object Explorer, right-click **Databases → Refresh**. Expand **SDE_DataBase → Tables**. Select **SDE_DataBase**, click **New Query** and check the database dropdown. Paste the SQL below and press **F5**.

```sql
SELECT DB_NAME() AS [Database], MigrationId
FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;
SELECT ClassName FROM dbo.Classrooms WHERE DeletedAt IS NULL;
```

The first result should list four migrations for **SDE_DataBase**, in this order.

1. `20261218111750_InitialSqlServer`
2. `20261218161324_ClassroomSchedulesAndArchives`
3. `20261218163828_RemoveNotifications`
4. `20261218233402_ClassOptions`

The second result will be empty until you create a classroom.

### 6. Run SDE

In Visual Studio, choose **http** beside the green start button and press **Ctrl+F5**. If the browser does not open, go to [http://localhost:5268](http://localhost:5268). Create an account and sign in. Choose **My Classes → Create classroom**, save the class and run the SSMS query again. The new name confirms that the site and SSMS use the same database.

Next time, open the solution and press **Ctrl+F5**. After pulling changes that include new migrations, repeat step 4. To run the unit tests, open **Test → Test Explorer → Run All**.

### Connection checks

|Problem|What to check|
|---|---|
|SSMS cannot connect|Confirm that LocalDB is installed and the SSMS server name uses one backslash. Select Windows Authentication.|
|Wrong server or database, or an error about Host|Right-click the web project → Manage User Secrets. A previous ConnectionStrings:DefaultConnection can override the file. If it holds an old PostgreSQL value, rename that key to an unused backup key, such as ConnectionStrings:PostgreSQL_Backup. Keep the value private. Check for a Windows environment variable named ConnectionStrings__DefaultConnection. Restart Visual Studio after changing an environment variable. Repeat Get-DbContext.|
|Command not recognized|Open Package Manager Console under Tools → NuGet Package Manager. Restore NuGet packages, build the solution and reopen the console. Check the Default project dropdown.|
|Tables already exist|Stop if the history shows 20261218083032_InitialSqlServer, or if existing SDE tables have no migration history. Keep the database and its backup. Have the database owner check the old schema before running Update-Database.|
|My classroom is missing|Compare the server and database in Get-DbContext with SSMS. Confirm that you signed in with the account that created or joined the class.|

For local password recovery, set `LocalDemo:ResetInbox` in **Manage User Secrets** to a private folder outside the repository. In Development, reset links go there.

## Try the app

1. Open **My Classes**, select **Create classroom** and copy the join code.
2. In a private browser window, register a second account. Open **My Classes** and select **Join classroom**. Enter the code.
3. In the first window, check **Manage members**. Add a subject, select it in the subject list, then use **New post** to create a task due tomorrow.
4. In the second window, open **My Tasks** and choose **Upcoming**. Open the task and select **Archive for me**. The owner still sees it. Open **Archive** and select **Restore**.
5. In the classroom, select **Ask a representative**. Open **Messages** to read the reply. Anonymous questions hide the sender’s name from the recipient. The app keeps the account ID to deliver replies.

![A student’s upcoming task with its classroom and deadline](docs/my-tasks.png)

Choose a subject to edit its weekly schedule. Owners, admins and beadles can change or skip this week or next week. A change to one week leaves the regular timetable intact.

Open **Messages** to check for new questions and replies. Refresh the conversation to see new messages. The dashboard shows announcements and events. **My Tasks** lists deadlines. **Archive** hides expired posts for your account by default. You can restore a post or turn off automatic archiving.

## NUnit tests

In Visual Studio, choose **Test → Test Explorer → Run All**. The tests cover permissions, schedules, deadlines, filters and personal archives. Use the two accounts above to check the screens and saved data.

## Team workflow

We worked on separate branches. When a feature was ready, we asked a teammate to check it and test it before merging it into `main`.

| Work | Branch | Changes |
| --- | --- | --- |
| Accounts and dashboard views | `feature/account-views` | [PR #2](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/2) |
| Classrooms and messages | `feature/classroom-management`, `feature/classes-and-messages` | [Combined views and classroom rules](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/commit/478c16d) |
| Dashboard and SQL Server | `feature/dashboard-ui`, `feature/sql-server` | [PR #3](https://github.com/RJ-PUP/Student-Distribution-Environment-SDE-/pull/3) |

We tested the dashboard and database together on `integration/sql-server-ui`. The branch names above reflect the names we use today.

## Class options

Open **My Classes → Class options**. New members start with **All subjects**, including subjects added later. To follow a smaller set, select **Choose subjects**, check at least one and click **Save subjects**. You can change your choices anytime. They affect only your own feed, calendar, tasks and archive.

To leave, expand **Leave classroom** and confirm. Owners must transfer ownership to an admin first. Rejoining with the current code starts you as a student with all subjects.
