# Student Distribution Environment

SDE is our classroom app for COMP 019. Students join with a code and see tasks, announcements and events from their classes on Home.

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

## Class posts

Open a classroom, choose **Add subject**, then select **New post** under the subject. Owners and admins can post in any subject. Beadles can post in subjects they created.

Home lists tasks by deadline. **Archive** hides a post for you. Your classmates can still see it. To bring it back, open **Archive** and select **Restore**.

## Messages

Open a classroom and choose **Ask a representative**. If you send an anonymous question, the representative won’t see your name. The app keeps your account ID so you can read replies in **Messages**.

In **Notifications**, you can open announcements, questions and replies or mark them as read.

## Task reminders

Stop the app and run this in the same PowerShell window to check for tasks due today or overdue.

```powershell
dotnet run --no-launch-profile -- --sde-action=reminders
```

Start the app again and open **Notifications**. Archived tasks are skipped. Running the check twice on the same day won’t repeat the same reminder.

## Tests

With the app running, open a second terminal at the repository root. Use a test database since these scripts create accounts and classrooms.

```powershell
python tests/accounts.py http://localhost:5268
python tests/classrooms.py http://localhost:5268
python tests/posts.py http://localhost:5268
python tests/messages.py http://localhost:5268
```
