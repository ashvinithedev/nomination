# Nomination API (C#)

This API receives nomination details and saves them into a SQLite database.

## Endpoint

- `POST /api/nominations`
- `POST /api/nominations/upload` (multipart upload for `.xlsx`)
- Request body:

```json
{
  "name": "John Doe",
  "empNo": "EMP123",
  "email": "john@example.com",
  "phone": "9876543210",
  "eventLocation": "Chennai",
  "eventName": "Annual Meet",
  "address": "123 Main Street",
  "referredBy": "Manager Name"
}
```

Saved records are stored in:

- `NominationApi/bin/<Configuration>/net10.0/Data/nominations.db`

Table created automatically:

- `Nominations`

## Excel Upload format

Use `.xlsx` file with columns in this order:

1. Name
2. EmpNo
3. Email
4. Phone
5. EventLocation
6. EventName
7. Address
8. ReferredBy

## Run

1. Install .NET 10 SDK from [https://dotnet.microsoft.com/download](https://dotnet.microsoft.com/download)
2. From `NominationApi` folder run:
   - `dotnet restore`
   - `dotnet run --urls "http://localhost:5000"`

Your frontend (`index.html`) is configured to call:

- `http://localhost:5000/api/nominations`
