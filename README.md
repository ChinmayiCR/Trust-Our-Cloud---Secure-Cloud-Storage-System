# Secure Cloud Storage Demo

This is a simple end-to-end demo of a secure cloud-style file storage system built with C# and ASP.NET Core.

## Features

- User registration and login
- In-memory users, sessions, shares, and file metadata
- PBKDF2 password hashing
- AES-256-GCM file encryption
- Wrapped per-file encryption keys protected by a server master key
- Local encrypted blob storage that simulates cloud object storage
- Static frontend for register, login, upload, replace, list, share, and download

## Project Layout

- `Program.cs`: API routes and app startup
- `Models/`: request, response, and storage models
- `Services/`: auth, hashing, encryption, storage, and file workflows
- `wwwroot/`: static frontend assets
- `Storage/Cloud/`: encrypted file blobs written by the app at runtime

## Run

```bash
dotnet run --launch-profile http
dotnet bin/Debug/net7.0/SecureCloudStorage.dll
```

Then open `http://localhost:5142`.

If you want HTTPS instead:

```bash
dotnet run --launch-profile https
```

Then open `https://localhost:7142`.

If the HTTPS profile shows a certificate warning, use the HTTP profile for this demo.

## Notes

- This is a demo project, not production-ready cloud storage.
- The in-memory database resets every time the app restarts.
- The server master key is generated at startup, so encrypted files from a previous run cannot be decrypted after a restart.
- HTTPS certificate trust is not configured automatically in this repository.
