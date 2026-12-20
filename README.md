# TechZone - E-Commerce Web Application

## Project Overview
TechZone is an ASP.NET Core MVC e-commerce web application developed using C#, SQL Server and Entity Framework Core. It provides an online platform for customers to browse products, place orders and manage their accounts.

## Main Features

### Customer Features
- Customer Registration and Login
- Customer Profile Management
- Browse Products and Categories
- Search, Filter and Sort Products
- Shopping Cart
- Stock Quantity Validation
- Checkout with Cash on Delivery
- Order History and Order Details
- Product Reviews and Ratings
- Saved Delivery Addresses
- Change Password

### Admin Features
- Admin Dashboard
- Product Management
- Category Management
- Customer and Order Management
- Inventory Management
- Order Status Management
- Sales Reports
- Inventory Reports
- Product and Category Image Uploads

## Technologies Used
- ASP.NET Core MVC 10
- C#
- HTML5
- CSS3
- JavaScript
- Bootstrap
- SQL Server
- Entity Framework Core
- ASP.NET Core Identity
- Git and GitHub

## Requirements
- Visual Studio 2022 or later
- .NET 10 SDK
- SQL Server
- SQL Server Management Studio (optional)

## Installation and Setup

1. Clone the repository:

   `git clone https://github.com/muqadas-oss/TechZone.git`

2. Open the TechZone solution in Visual Studio.

3. Configure your SQL Server connection string securely.

4. Open Package Manager Console and run:

   `Update-Database`

5. Build and run the project.

## Security
Do not upload passwords, private keys, or real database credentials to GitHub. Use User Secrets or environment variables for sensitive configuration.

## GitHub Repository
https://github.com/muqadas-oss/TechZone

Docker Setup

TechZone can be run using Docker and Docker Compose.

Requirements

- Docker Desktop
- .NET 10
- SQL Server 2022

Configuration

Create a ".env" file in the project root folder:

DB_CONNECTION=Server=host.docker.internal,1433;Database=TechZoneDb;User Id=sa;Password=YOUR_SA_PASSWORD;TrustServerCertificate=True;Encrypt=False

Replace "YOUR_SA_PASSWORD" with your local SQL Server password.

Run the Application

Build and start the application:

docker compose up -d --build

Check running containers:

docker compose ps

Open the application in your browser:

http://localhost:8080

Stop the application:

docker compose down

Security

- The ".env" file is excluded from Git using ".gitignore".
- Never upload database passwords or private credentials to GitHub.
- Use your own database configuration when running the project.
