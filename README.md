# Gr8Food Admin Mac Version

This is the Mac-friendly version of the System Admin module.

It uses:

- C#
- Avalonia UI for the desktop GUI
- SQLite for the local database
- VS Code Terminal commands

## Run on Mac

1. Install the .NET SDK for macOS from Microsoft.
2. Open this folder in VS Code.
3. In VS Code Terminal, run:

```bash
dotnet restore
dotnet run
```

The app creates `gr8food.db` automatically the first time it starts.

## Default Login

```text
Login ID: admin
Password: admin123
```

## Admin Features

- Add user
- Update any user profile
- Remove user by making account inactive
- View sales report
- Filter sales report by month/year, category, and chef
- Update own profile
