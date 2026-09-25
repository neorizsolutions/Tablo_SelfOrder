# Tablu Local Development Setup Guide

Follow this guide to set up and run the Tablu project on your local machine.

## Prerequisites

1. **.NET 8 SDK**: Download and install from [Microsoft Dotnet Portal](https://dotnet.microsoft.com/download/dotnet/8.0).
2. **Node.js**: Recommended version is 18 or higher (with NPM v9+).
3. **PostgreSQL**: Install PostgreSQL 17 locally or have a database instance accessible.

---

## Database Configuration

1. Create a PostgreSQL database named `tablu_dev`.
2. Configure the database connection string in `src/Tablu.Api/appsettings.Development.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Host=localhost;Database=tablu_dev;Username=postgres;Password=yourpassword"
   }
   ```
3. Run migrations or start the API project. The app is configured to auto-run database migrations and apply seed/initial connection tests during development startup.

---

## Running the Backend

Open a terminal at the project root folder.

### 1. Build the Solution
```bash
dotnet build
```

### 2. Run Tests
```bash
dotnet test
```

### 3. Start the API Server
```bash
dotnet run --project src/Tablu.Api
```

- Swagger UI will be available at: `http://localhost:5000/swagger/index.html` (or port specified in output)
- Health check endpoint: `http://localhost:5000/api/v1/health`

---

## Running the Frontend

Navigate to the frontend folder:

```bash
cd frontend/tablu-web
```

### 1. Install Dependencies
```bash
npm install
```

### 2. Start the Vite Development Server
```bash
npm run dev
```

- Access the web interface at `http://localhost:5173`.
