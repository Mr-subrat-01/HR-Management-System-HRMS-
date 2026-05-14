# HR Management System (HRMS)

A full-featured HR management web application built with ASP.NET Core and SQL Server.

## Features
- **User Roles & Access:** Admin, HR Manager, Team Manager, and Employee
- **Employee Management:** Employee onboarding, profile management, departments, and designations
- **Attendance Tracking:** Check-in/check-out attendance tracking and attendance settings
- **Leave Management:** Multi-level leave request approval workflows, leave balances, and leave types
- **Holiday Calendar:** Company-wide holiday management
- **Payroll & Compensation:** Salary structure management and payroll processing
- **Notifications:** In-app notifications for important updates and approvals
- **Dashboards:** Real-time reporting dashboards for HR visibility

## Tech Stack
- Backend: ASP.NET Core, C#, Web API
- Database: SQL Server
- Frontend: HTML, CSS, JavaScript (MVC Views)

## Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server
- Visual Studio 2022

### Setup
1. Clone the repository
   ```bash
   git clone https://github.com/Mr-subrat-01/HR-Management-System-HRMS-.git
   ```
2. Update the connection string in `appsettings.json`
3. Run database migrations
   ```bash
   dotnet ef database update
   ```
4. Run the project
   ```bash
   dotnet run
   ```

## Screenshots

### Login
![Login](screenshots/login.png)

### Dashboard
![Dashboard](screenshots/dashboard.png)

### Employees
![Employees](screenshots/employees.png)

### Holiday Calendar
![Holiday Calendar](screenshots/holiday-calender.png)