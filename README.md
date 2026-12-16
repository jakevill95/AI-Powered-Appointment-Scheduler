# AI-Powered Appointment Scheduler

An AI-powered appointment scheduling system designed for clinics and healthcare consultations. The system helps clients book appointments, allows providers to manage their schedules, and enables administrators to manage appointment requests.

The system also uses AI to recommend appointment times based on provider availability and historical no-show statistics, and to generate professional appointment confirmation email drafts.

## Features

### User Management and Authentication
- Client registration and login.
- JWT-based authentication.
- Role-based access for Clients, Providers, and Administrators.
- Secure password hashing.

### Appointment Management
- Book appointments with available providers.
- View personal appointment records.
- Reschedule and cancel appointments.
- Approve or reject appointment requests.
- Mark appointments as completed or no-show.
- Validate provider schedules and prevent conflicting bookings.

### AI Integration
- AI-powered appointment time recommendations.
- Recommendations informed by provider availability and historical no-show statistics.
- AI-generated appointment confirmation email drafts.
- Powered by the Groq API using the `openai/gpt-oss-20b` model.

### Provider and Administrator Features
- Providers can view their assigned appointments.
- Administrators can review and manage appointment requests.
- Provider schedules and appointment types support appointment availability.

## Technology Stack

| Component | Technology |
|---|---|
| Backend | ASP.NET Core Web API (.NET 10) |
| Frontend | Blazor WebAssembly |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | JWT |
| Object Mapping | AutoMapper |
| AI Integration | Groq API |
| Containerization | Docker |
| Version Control | Git and GitHub |

## Project Structure

```text
AppointmentScheduler/
├── AppointmentScheduler.API/
│   ├── Controllers/
│   ├── Data/
│   ├── DTOs/
│   ├── Models/
│   ├── Services/
│   ├── Migrations/
│   └── Dockerfile
│
├── AppointmentScheduler.Client/
│   ├── Pages/
│   ├── Services/
│   └── Components/
│
├── AppointmentScheduler.slnx
├── .gitignore
└── README.md
```

## Requirements

Before running the project, install:

- .NET 10 SDK
- SQL Server Express
- SQL Server Management Studio (SSMS)
- Visual Studio Code or Visual Studio
- Docker Desktop (for containerized API deployment)
- A Groq API key

## Configuration

### 1. Clone the Repository

```bash
git clone https://github.com/jakevill95/AI-Powered-Appointment-Scheduler.git
cd AI-Powered-Appointment-Scheduler
```

### 2. Configure User Secrets

The application uses User Secrets to store sensitive configuration values during development.

Open a terminal in the project root and configure the API secrets:

```bash
dotnet user-secrets set "Jwt:Key" "YOUR_STRONG_JWT_SECRET" --project AppointmentScheduler.API

dotnet user-secrets set "Groq:ApiKey" "YOUR_GROQ_API_KEY" --project AppointmentScheduler.API
```

Configure the administrator and provider seed account details using the following keys:

```text
SeedAccounts:Admin:FullName
SeedAccounts:Admin:Email
SeedAccounts:Admin:Password

SeedAccounts:Provider:FullName
SeedAccounts:Provider:Email
SeedAccounts:Provider:Password
```

Set these values using `dotnet user-secrets set`. Use your own secure passwords and never commit secret values to GitHub.

### 3. Configure the Database

The development configuration uses SQL Server Express with Windows Authentication.

The connection string format is:

```text
Server=localhost\SQLEXPRESS;Database=AppointmentSchedulerDB;Trusted_Connection=True;TrustServerCertificate=True;
```

Make sure SQL Server Express is running.

Apply the Entity Framework Core migrations from the solution root:

```bash
dotnet ef database update --project AppointmentScheduler.API
```

## Running the Application

### 1. Start the API

Open a terminal in the solution root and run:

```bash
dotnet run --project AppointmentScheduler.API --urls http://localhost:5074
```

The API will be available at:

`http://localhost:5074`

### 2. Start the Client

Open another terminal in the solution root and run:

```bash
dotnet run --project AppointmentScheduler.Client --urls http://localhost:5263
```

Open the client in your browser:

`http://localhost:5263`

## Docker Deployment

The API includes a Dockerfile for containerization.

Build the Docker image from the API project directory:

```bash
cd AppointmentScheduler.API
docker build -t appointment-scheduler-api .
```

Run the container with the required environment variables for JWT, Groq, and database configuration. Use your own secure values and do not publish credentials.

The container exposes port `8080`.

## Security Notes

- Sensitive configuration values are stored using User Secrets during development.
- Do not commit API keys, passwords, JWT signing keys, or database credentials.
- Use environment variables or a secure secrets manager for deployment.
- Change sample account passwords before using the application outside development.

## Developer

**GitHub:** [jakevill95](https://github.com/jakevill95)

## License

This project was developed for academic purposes.

JAKE VILLAREAL