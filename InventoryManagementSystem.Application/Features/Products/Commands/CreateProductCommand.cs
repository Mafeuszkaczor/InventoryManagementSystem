using FluentValidation;
using InventoryManagementSystem.Application.Common.Abstractions;
using InventoryManagementSystem.Application.Dtos.Products;
using InventoryManagementSystem.Domain.Entities;
using MediatR;

namespace InventoryManagementSystem.Application.Features.Products.Commands;

public sealed record CreateProductCommand(
    string Name,
    string Description,
    decimal Price,
    int Stock) : IRequest<CreateProductResponse>;

public sealed class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.Description)
            .NotEmpty()
            .MaximumLength(50);

        RuleFor(x => x.Price)
            .GreaterThan(0m);

        RuleFor(x => x.Stock)
            .GreaterThanOrEqualTo(0);
    }
}

internal sealed class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, CreateProductResponse>
{
    private readonly IApplicationDbContext _db;

    public CreateProductCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<CreateProductResponse> Handle(CreateProductCommand request, CancellationToken ct)
    {
        var product = new Product(request.Name, request.Description, request.Price, request.Stock);
        _db.Products.Add(product);
        await _db.SaveChangesAsync(ct);
        return new CreateProductResponse(product.Id);
    }
}
