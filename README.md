# SocialNet.Api — Backend Service

A RESTful API and real-time backend built with **ASP.NET Core / C#**, designed to power the [SignalR React Frontend](https://github.com/foreveryoung12323/SignalR). Implements real-time messaging via SignalR, user authentication, premium membership logic, and administrative controls.

## Key Features

- **Real-Time Communication:** WebSocket / SignalR hubs for instant messaging and live notifications.
- **Role-Based Access Control:** Separation of regular users, premium members, and administrators.
- **Admin Endpoints:** API routes for managing users, moderation, and platform settings.
- **Database & Cloud Ready:** Configured for relational database storage (MySQL) and deployment on Microsoft Azure.

## Tech Stack

- **Framework:** C#, ASP.NET Core Web API
- **Real-Time:** SignalR
- **Database:** MySQL
- **Cloud & Tools:** Microsoft Azure, Git, Visual Studio / IntelliJ Rider

## Getting Started

### Prerequisites
- .NET SDK (8.0 or higher)
- MySQL Server

### Installation

1. Clone the repository:
   `git clone https://github.com/foreveryoung12323/SocialNet.Api.git && cd SocialNet.Api`

2. Configure database connection and application settings in `appsettings.json` (or `appsettings.Development.json`).

3. Restore dependencies and build the project:
   `dotnet restore && dotnet build`

4. Run the API server:
   `dotnet run --project SocialNet.Api`
