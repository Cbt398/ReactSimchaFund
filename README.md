# React Simcha Fund

React Simcha Fund is a demo neighborhood gift-fund application built with ASP.NET Core, EF Core, SQL Server, and a React/Vite front end.

The app helps track money that community members leave on account for future simcha gifts. When a family makes a simcha, the organizer can choose which contributors are participating, record their gift amounts, and have those amounts deducted from each person's balance.

## What It Does

- Tracks contributors, phone numbers, notes, and current balances.
- Records deposits when contributors add money to their account.
- Tracks simchas, gift descriptions, dates, gift costs, and contribution totals.
- Lets the organizer choose contributors for a simcha and enter contribution amounts.
- Shows each contributor's account history by combining deposits and simcha contributions.

## Project Structure

- `ReactSimchaFund.Web` contains the ASP.NET Core web API and React front end.
- `ReactSimchaFund.Web/ClientApp` contains the React/Vite application.
- `ReactSimchaFund.Data` contains the EF Core data context, entities, migrations, and repository classes.

All database code is intentionally kept in the data project. The web project calls repository classes from `ReactSimchaFund.Data`.

## Running Locally

1. Make sure SQL Server Express is running.
2. Apply migrations from the data project:

```powershell
cd ReactSimchaFund.Data
dotnet ef database update
```

3. Run the web project:

```powershell
cd ..\ReactSimchaFund.Web
dotnet watch run
```

In development, the backend starts the Vite front end automatically. The React app runs at `http://localhost:3000`, and the API runs at `http://localhost:5190`.

## Notes For Students

This project intentionally keeps the C# code straightforward:

- Controllers directly create repositories.
- The data project owns EF Core code.
- C# code avoids `async`/`await`.
- The React UI uses custom CSS rather than Bootstrap.
