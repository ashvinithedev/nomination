using ClosedXML.Excel;
using Microsoft.Data.Sqlite;
using NominationApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("AllowFrontend");

var dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
Directory.CreateDirectory(dataDirectory);
var dbPath = Path.Combine(dataDirectory, "nominations.db");

InitializeDatabase(dbPath);

app.MapPost("/api/nominations", async (NominationRequest nomination) =>
{
    if (!IsValidNomination(nomination))
    {
        return Results.BadRequest(new { message = "All fields are required." });
    }

    await InsertNominationAsync(dbPath, nomination);

    return Results.Ok(new { message = "Nomination saved successfully." });
});

app.MapPost("/api/nominations/upload", async (HttpRequest request) =>
{
    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new { message = "Request must be multipart/form-data." });
    }

    var form = await request.ReadFormAsync();
    var file = form.Files["excelFile"];
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { message = "Please upload an Excel file." });
    }

    if (!Path.GetExtension(file.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { message = "Only .xlsx files are supported." });
    }

    using var stream = file.OpenReadStream();
    using var workbook = new XLWorkbook(stream);
    var worksheet = workbook.Worksheets.FirstOrDefault();
    if (worksheet is null)
    {
        return Results.BadRequest(new { message = "Excel file does not contain any worksheet." });
    }

    var usedRange = worksheet.RangeUsed();
    if (usedRange is null || usedRange.RowCount() < 2)
    {
        return Results.BadRequest(new { message = "Excel must contain a header row and at least one data row." });
    }

    var importedCount = 0;
    foreach (var row in usedRange.RowsUsed().Skip(1))
    {
        var nomination = new NominationRequest
        {
            Name = row.Cell(1).GetString().Trim(),
            EmpNo = row.Cell(2).GetString().Trim(),
            Email = row.Cell(3).GetString().Trim(),
            Phone = row.Cell(4).GetString().Trim(),
            EventLocation = row.Cell(5).GetString().Trim(),
            EventName = row.Cell(6).GetString().Trim(),
            Address = row.Cell(7).GetString().Trim(),
            ReferredBy = row.Cell(8).GetString().Trim()
        };

        var isCompletelyEmpty = string.IsNullOrWhiteSpace(nomination.Name) &&
                                string.IsNullOrWhiteSpace(nomination.EmpNo) &&
                                string.IsNullOrWhiteSpace(nomination.Email) &&
                                string.IsNullOrWhiteSpace(nomination.Phone) &&
                                string.IsNullOrWhiteSpace(nomination.EventLocation) &&
                                string.IsNullOrWhiteSpace(nomination.EventName) &&
                                string.IsNullOrWhiteSpace(nomination.Address) &&
                                string.IsNullOrWhiteSpace(nomination.ReferredBy);
        if (isCompletelyEmpty)
        {
            continue;
        }

        if (!IsValidNomination(nomination))
        {
            return Results.BadRequest(new { message = $"Invalid data found at Excel row {row.RowNumber()}." });
        }

        await InsertNominationAsync(dbPath, nomination);
        importedCount++;
    }

    return Results.Ok(new { message = "Excel imported successfully.", importedCount });
});

app.MapGet("/", () => Results.Ok(new { service = "Nomination API", status = "Running" }));

app.Run();

static void InitializeDatabase(string dbPath)
{
    using var connection = new SqliteConnection($"Data Source={dbPath}");
    connection.Open();

    using var command = connection.CreateCommand();
    command.CommandText = """
        CREATE TABLE IF NOT EXISTS Nominations (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            EmpNo TEXT NOT NULL,
            Email TEXT NOT NULL,
            Phone TEXT NOT NULL,
            EventLocation TEXT NOT NULL DEFAULT '',
            EventName TEXT NOT NULL DEFAULT '',
            Address TEXT NOT NULL DEFAULT '',
            ReferredBy TEXT NOT NULL DEFAULT '',
            SavedAtUtc TEXT NOT NULL
        );
        """;
    command.ExecuteNonQuery();

    EnsureColumnExists(connection, "EventLocation");
    EnsureColumnExists(connection, "EventName");
    EnsureColumnExists(connection, "Address");
    EnsureColumnExists(connection, "ReferredBy");
}

static void EnsureColumnExists(SqliteConnection connection, string columnName)
{
    using var pragmaCommand = connection.CreateCommand();
    pragmaCommand.CommandText = "PRAGMA table_info(Nominations);";
    using var reader = pragmaCommand.ExecuteReader();

    while (reader.Read())
    {
        var existingColumnName = reader.GetString(1);
        if (string.Equals(existingColumnName, columnName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
    }

    using var alterCommand = connection.CreateCommand();
    alterCommand.CommandText = $"ALTER TABLE Nominations ADD COLUMN {columnName} TEXT NOT NULL DEFAULT '';";
    alterCommand.ExecuteNonQuery();
}

static bool IsValidNomination(NominationRequest nomination)
{
    return !string.IsNullOrWhiteSpace(nomination.Name) &&
           !string.IsNullOrWhiteSpace(nomination.EmpNo) &&
           !string.IsNullOrWhiteSpace(nomination.Email) &&
           !string.IsNullOrWhiteSpace(nomination.Phone) &&
           !string.IsNullOrWhiteSpace(nomination.EventLocation) &&
           !string.IsNullOrWhiteSpace(nomination.EventName) &&
           !string.IsNullOrWhiteSpace(nomination.Address) &&
           !string.IsNullOrWhiteSpace(nomination.ReferredBy);
}

static async Task InsertNominationAsync(string dbPath, NominationRequest nomination)
{
    await using var connection = new SqliteConnection($"Data Source={dbPath}");
    await connection.OpenAsync();

    await using var command = connection.CreateCommand();
    command.CommandText = """
        INSERT INTO Nominations (Name, EmpNo, Email, Phone, EventLocation, EventName, Address, ReferredBy, SavedAtUtc)
        VALUES ($name, $empNo, $email, $phone, $eventLocation, $eventName, $address, $referredBy, $savedAtUtc);
        """;
    command.Parameters.AddWithValue("$name", nomination.Name);
    command.Parameters.AddWithValue("$empNo", nomination.EmpNo);
    command.Parameters.AddWithValue("$email", nomination.Email);
    command.Parameters.AddWithValue("$phone", nomination.Phone);
    command.Parameters.AddWithValue("$eventLocation", nomination.EventLocation);
    command.Parameters.AddWithValue("$eventName", nomination.EventName);
    command.Parameters.AddWithValue("$address", nomination.Address);
    command.Parameters.AddWithValue("$referredBy", nomination.ReferredBy);
    command.Parameters.AddWithValue("$savedAtUtc", DateTime.UtcNow.ToString("O"));

    await command.ExecuteNonQueryAsync();
}
