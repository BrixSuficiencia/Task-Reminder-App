# Task Reminder App

A web application for managing tasks with a calendar view. Users can create, edit, delete, and track tasks by due date. Built with ASP.NET Core 8, Entity Framework Core, and ASP.NET Core Identity.

## Features

- **User authentication** – Register and login
- **Calendar view** – See tasks on a monthly calendar
- **Task management** – Add, edit, delete, and mark tasks as complete
- **Date filtering** – Click a date to view tasks for that day
- **Task Sorting** – Can sort by Status, Priority, and Due Date

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [SQL Server](https://www.microsoft.com/sql-server) (LocalDB, Express, or full edition)
- A code editor (e.g., Visual Studio, VS Code, or Rider)

## How to Run

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/TaskReminderApp.git
cd TaskReminderApp
```

### 2. Configure the database connection

Edit `appsettings.json` and set your SQL Server connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TaskReminderDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
  }
}
```

- **LocalDB** (default on Windows with Visual Studio):  
  `Server=(localdb)\\mssqllocaldb;Database=TaskReminderDB;Trusted_Connection=True;TrustServerCertificate=True;`

- **SQL Server Express**:  
  `Server=localhost\\SQLEXPRESS;Database=TaskReminderDB;Trusted_Connection=True;TrustServerCertificate=True;`

- **Custom server**:  
  `Server=YOUR_SERVER;Database=TaskReminderDB;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;`

### 3. Apply database migrations

```bash
dotnet ef database update
```

If you need to install the EF Core tools first:

```bash
dotnet tool install --global dotnet-ef
```

### 4. Run the application

```bash
dotnet run
```

The app will start (typically at `https://localhost:5001` or `http://localhost:5000`). Check the console output for the exact URL.

### 5. Open in a browser

1. Go to the URL shown in the terminal.
2. Click **Register** to create an account.
3. Log in and use **My Tasks** to manage your tasks.
4. Go to **All Tasks** to view and sort all tasks.
