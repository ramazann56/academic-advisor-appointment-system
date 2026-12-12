# Academic Advisor Appointment System

An ASP.NET Core MVC web application for managing academic advisor appointments in a university environment.

## Features

- Student, Advisor, and Admin roles.
- Secure login and role-based authorization.
- Advisor availability management.
- Student appointment booking and cancellation.
- Appointment approval and rejection.
- Appointment status tracking.
- Academic structure management.
- Prevention of conflicting appointment bookings.

## Technologies

- C#
- .NET 10
- ASP.NET Core MVC
- ASP.NET Core Identity
- Entity Framework Core
- Microsoft SQL Server LocalDB
- Razor Views and Bootstrap
- xUnit

## Requirements

- .NET 10 SDK
- Visual Studio 2022 or a compatible IDE
- SQL Server LocalDB
- Git

## Installation and Setup

### 1. Clone the repository

```bash
git clone https://github.com/ramazann56/academic-advisor-appointment-system.git
```

### 2. Open the project directory

```bash
cd academic-advisor-appointment-system
```

### 3. Restore dependencies

```bash
dotnet restore
```

### 4. Configure the administrator password

```bash
dotnet user-secrets set "SeedAdmin:Password" "YOUR_STRONG_PASSWORD" --project AcademicAdvisorAppointmentSystem/AcademicAdvisorAppointmentSystem.csproj
```

Replace `YOUR_STRONG_PASSWORD` with a strong password of your choice. Do not share or commit this password.

Initial administrator email:

`admin@akademik.test`

### 5. Apply database migrations

```bash
dotnet ef database update --project AcademicAdvisorAppointmentSystem/AcademicAdvisorAppointmentSystem.csproj
```

If the Entity Framework tool is not installed:

```bash
dotnet tool install --global dotnet-ef --version 10.0.13
```

### 6. Run the application

```bash
dotnet run --project AcademicAdvisorAppointmentSystem/AcademicAdvisorAppointmentSystem.csproj
```

Open the local URL displayed in the terminal.

## Running Tests

Run the automated tests from the repository root:

```bash
dotnet test
```


## Project Structure

```text
academic-advisor-appointment-system/
├── AcademicAdvisorAppointmentSystem/
│   ├── Areas/
│   ├── Controllers/
│   ├── Data/
│   ├── Models/
│   ├── Views/
│   ├── wwwroot/
│   ├── AcademicAdvisorAppointmentSystem.Tests/
│   │   └── AcademicAdvisorAppointmentSystem.Tests.csproj
│   └── AcademicAdvisorAppointmentSystem.csproj
├── AcademicAdvisorAppointmentSystem.slnx
├── .gitignore
├── README.md
└── PROPOSAL.md
```

## Security

- Administrator passwords are configured using User Secrets.
- Sensitive credentials should not be committed to GitHub.
- Role-based authorization protects restricted application areas.

## Project Proposal

See [PROPOSAL.md](PROPOSAL.md) for the original software project proposal.
