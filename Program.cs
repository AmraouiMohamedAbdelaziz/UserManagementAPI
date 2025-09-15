using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<TokenAuthenticationMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();


// 🧠 In-memory user list
var users = new List<User>();
var nextId = 1;

// 🛡️ Validation helper
bool IsValid(UserDto input, out string error)
{
    if (string.IsNullOrWhiteSpace(input.Name))
    {
        error = "Name is required.";
        return false;
    }

    if (string.IsNullOrWhiteSpace(input.Email) || !input.Email.Contains("@"))
    {
        error = "Valid email is required.";
        return false;
    }

    if (string.IsNullOrWhiteSpace(input.Department))
    {
        error = "Department is required.";
        return false;
    }

    error = string.Empty;
    return true;
}

// 🚀 POST: Create new user
app.MapPost("/users", (UserDto input) =>
{
    try
    {
        if (!IsValid(input, out var error))
            return Results.BadRequest(error);

        if (users.Any(u => u.Email.Equals(input.Email, StringComparison.OrdinalIgnoreCase)))
            return Results.BadRequest("Email already exists.");

        var user = new User(nextId++, input.Name, input.Email, input.Department);
        users.Add(user);
        return Results.Created($"/users/{user.Id}", user);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error creating user: {ex.Message}");
    }
});

// 📥 GET: All users (with optional pagination)
app.MapGet("/users", (int? skip, int? take) =>
{
    try
    {
        var result = users
            .Skip(skip.GetValueOrDefault(0))
            .Take(take.GetValueOrDefault(users.Count))
            .ToList(); // Optimization: materialize once

        return Results.Ok(result);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error retrieving users: {ex.Message}");
    }
});

// 🔍 GET: User by ID
app.MapGet("/users/{id}", (int id) =>
{
    try
    {
        var user = users.FirstOrDefault(u => u.Id == id);
        return user is not null
            ? Results.Ok(user)
            : Results.NotFound($"User with ID {id} not found.");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error retrieving user: {ex.Message}");
    }
});

// ✏️ PUT: Update user
app.MapPut("/users/{id}", (int id, UserDto input) =>
{
    try
    {
        if (!IsValid(input, out var error))
            return Results.BadRequest(error);

        var index = users.FindIndex(u => u.Id == id);
        if (index == -1)
            return Results.NotFound($"User with ID {id} not found.");

        users[index] = new User(id, input.Name, input.Email, input.Department);
        return Results.Ok(users[index]);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error updating user: {ex.Message}");
    }
});

// 🗑️ DELETE: Remove user
app.MapDelete("/users/{id}", (int id) =>
{
    try
    {
        var user = users.FirstOrDefault(u => u.Id == id);
        if (user is null)
            return Results.NotFound($"User with ID {id} not found.");

        users.Remove(user);
        return Results.NoContent();
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error deleting user: {ex.Message}");
    }
});

app.Run();

// 📦 Models
record User(int Id, string Name, string Email, string Department);
record UserDto(string Name, string Email, string Department);