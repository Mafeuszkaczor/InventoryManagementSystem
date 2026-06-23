using System.Text.Json;
using InventoryManagementSystem.Application.Common.Exceptions;
using InventoryManagementSystem.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using ValidationException = InventoryManagementSystem.Application.Common.Exceptions.ValidationException;

namespace InventoryManagementSystem.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            await WriteValidationProblem(context, ex);
        }
        catch (NotFoundException ex)
        {
            await WriteProblem(context, StatusCodes.Status404NotFound, "Resource not found", ex.Message);
        }
        catch (InsufficientStockException ex)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Insufficient stock",
                Detail = ex.Message,
                Type = "https://httpstatuses.io/409"
            };
            problem.Extensions["productId"] = ex.ProductId;
            problem.Extensions["available"] = ex.Available;
            problem.Extensions["requested"] = ex.Requested;
            await WriteJson(context, StatusCodes.Status409Conflict, problem);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing {Path}", context.Request.Path);
            await WriteProblem(context, StatusCodes.Status500InternalServerError, "Server error", "An unexpected error occurred.");
        }
    }

    private static Task WriteValidationProblem(HttpContext context, ValidationException ex)
    {
        var problem = new ValidationProblemDetails(
            ex.Errors.ToDictionary(kv => kv.Key, kv => kv.Value))
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Type = "https://httpstatuses.io/400"
        };
        return WriteJson(context, StatusCodes.Status400BadRequest, problem);
    }

    private static Task WriteProblem(HttpContext context, int status, string title, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}"
        };
        return WriteJson(context, status, problem);
    }

    private static async Task WriteJson(HttpContext context, int status, object payload)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
