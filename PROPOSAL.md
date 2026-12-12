# Academic Advisor Appointment System
## Software Project Proposal

### 1. Problem Statement and Target Users

University students may have difficulty arranging meetings with their academic advisors because they often need to contact them through email or other communication channels to find a suitable time. This process can cause delays, scheduling conflicts, and unnecessary communication.

The Academic Advisor Appointment System will be a web-based application that enables students to view available appointment times and request meetings online. Academic advisors will be able to manage their availability and approve or reject appointment requests.

The target users are university students and academic advisors. The system aims to make appointment scheduling more organized and efficient.

### 2. MVP Features and Stretch Goals

The Minimum Viable Product (MVP) will include the following features:

1. **User Login:** Students and academic advisors can log in to the system.
2. **Role-Based Authorization:** Students and advisors can access functions appropriate to their roles.
3. **Availability Management:** Advisors can define and update available days and time slots.
4. **Appointment Booking:** Students can view available times and request appointments.
5. **Appointment Cancellation:** Students can cancel their appointments.
6. **Appointment Approval:** Advisors can approve or reject appointment requests.
7. **Appointment Overview:** Students and advisors can view their appointments and current statuses.

**Stretch Goals:** Email reminders and Google Calendar integration may be added if time permits.

### 3. Hardest Technical Challenge

The main technical challenge will be preventing appointment conflicts. The system must ensure that two students cannot reserve the same advisor's time slot. It must also validate booking requests, manage cancellations correctly, and keep appointment statuses consistent.

Server-side validation, database constraints, and appropriate transaction handling will be considered to reduce scheduling errors.

### 4. Technology Stack

- **ASP.NET Core MVC:** To develop the web application and organize its controllers, views, and application logic.
- **C#:** The main programming language.
- **Microsoft SQL Server:** To store user information, advisor availability, and appointments.
- **Entity Framework Core:** To manage database operations and relationships between data models.
- **Razor Views and Bootstrap:** To build responsive and accessible web pages.
- **ASP.NET Core Identity:** To support user authentication and role-based authorization.
- **xUnit:** To write automated tests for important application functions.
- **Git and GitHub:** To manage source code and track development progress.

These technologies were selected because they support structured web development, relational data management, security, and testing.

### 5. Required Data, Hardware, Accounts, and API Keys

The project requires a development computer, the .NET SDK, Visual Studio, SQL Server, and a GitHub repository.

Sample student, advisor, availability, and appointment records will be created for development and testing.

No special hardware, external data source, or API key is required for the MVP. Google Calendar credentials or an email service configuration may be needed if the corresponding stretch goals are implemented.

Only fictional test data will be used during development unless permission to use real data is obtained.

### 6. Main Risks and Fallback Plans

**Risk 1: Appointment conflicts.**

Concurrent booking requests may create duplicate reservations.

**Fallback plan:** Use server-side validation, appropriate database safeguards, and tests for conflicting booking requests.

**Risk 2: Authentication and authorization errors.**

Users might gain access to functions intended for another role.

**Fallback plan:** Use a standard authentication framework, restrict access by role, and test student and advisor permissions separately.

**Risk 3: Time limitations or external integration difficulties.**

Calendar synchronization and email notifications may take longer than expected.

**Fallback plan:** Prioritize the core booking workflow and leave external integrations as optional extensions.

### 7. Similar Products and Project Differentiation

Calendly, Microsoft Bookings, and Google Calendar appointment scheduling provide appointment-booking functionality.

The proposed system will focus specifically on academic advising at a university.

Its distinguishing features will be advisor-defined availability, separate student and advisor permissions, appointment approval, and student-specific appointment management.

The MVP will focus on the academic advising workflow rather than general-purpose scheduling.
