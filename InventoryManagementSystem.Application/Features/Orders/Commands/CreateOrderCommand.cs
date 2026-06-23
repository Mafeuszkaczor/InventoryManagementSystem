using FluentValidation;
using InventoryManagementSystem.Application.Common.Abstractions;
using InventoryManagementSystem.Application.Common.Exceptions;
using InventoryManagementSystem.Application.Dtos.Orders;
using InventoryManagementSystem.Application.Pricing;
using InventoryManagementSystem.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Application.Features.Orders.Commands;

public sealed record CreateOrderCommand(
    Guid CustomerId,
    IReadOnlyList<OrderLineRequest> Products) : IRequest<CreateOrderResponse>;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();

        RuleFor(x => x.Products)
            .NotNull()
            .NotEmpty()
            .WithMessage("Order must contain at least one product.");

        RuleForEach(x => x.Products).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });

        RuleFor(x => x.Products)
            .Must(items => items.GroupBy(i => i.ProductId).All(g => g.Count() == 1))
            .When(x => x.Products is not null && x.Products.Count > 0)
            .WithMessage("Duplicate product entries are not allowed; merge them into a single line.");
    }
}

internal sealed class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, CreateOrderResponse>
{
    private readonly IApplicationDbContext _db;
    private readonly PricingService _pricing;
    private readonly IClock _clock;

    public CreateOrderCommandHandler(IApplicationDbContext db, PricingService pricing, IClock clock)
    {
        _db = db;
        _pricing = pricing;
        _clock = clock;
    }

    public async Task<CreateOrderResponse> Handle(CreateOrderCommand request, CancellationToken ct)
    {
        var customer = await _db.Customers.FirstOrDefaultAsync(c => c.Id == request.CustomerId, ct)
            ?? throw new NotFoundException(nameof(Customer), request.CustomerId);

        var requestedIds = request.Products.Select(p => p.ProductId).ToList();
        var products = await _db.Products
            .Where(p => requestedIds.Contains(p.Id))
            .ToListAsync(ct);

        foreach (var requestedId in requestedIds)
        {
            if (products.All(p => p.Id != requestedId))
                throw new NotFoundException(nameof(Product), requestedId);
        }

        var pricingLines = request.Products
            .Select(line =>
            {
                var product = products.First(p => p.Id == line.ProductId);
                return new PricingLineInput(product.Id, product.Price, line.Quantity);
            })
            .ToList();

        var pricing = _pricing.Calculate(pricingLines, customer.Region, _clock.Today);

        foreach (var line in request.Products)
        {
            var product = products.First(p => p.Id == line.ProductId);
            product.DecreaseStock(line.Quantity);
        }

        var orderItems = pricing.Lines
            .Select(l => new OrderItem(l.ProductId, l.Quantity, l.UnitPriceAfterRegion))
            .ToList();

        var order = new Order(customer.Id, _clock.UtcNow, orderItems, pricing.Total);
        _db.Orders.Add(order);

        await _db.SaveChangesAsync(ct);

        return new CreateOrderResponse(
            OrderId: order.Id,
            CustomerId: customer.Id,
            Subtotal: pricing.Subtotal,
            DiscountAmount: pricing.DiscountAmount,
            Total: pricing.Total,
            AppliedDiscount: pricing.AppliedDiscount.ToString(),
            Lines: pricing.Lines
                .Select(l => new OrderLineResponse(l.ProductId, l.Quantity, l.UnitPriceAfterRegion, l.LineSubtotal))
                .ToList());
    }
}
